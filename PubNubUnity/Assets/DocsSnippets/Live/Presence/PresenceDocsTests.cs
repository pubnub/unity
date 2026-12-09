// snippet.using
using PubnubApi;
using PubnubApi.Unity;

// snippet.end

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace PubnubApi.Unity.DocsSnippets.Live.Presence {
    /// <summary>
    /// Live tests of the presence docs samples (Assets/Snippets/Presence/PresenceSample.cs). The text between a start marker
    /// and its end marker is the published sample. The arrangement is above it and the assertions below it. The static
    /// pubnub field is the recording client of the open keyset, assigned in SetUp.
    /// </summary>
    public class PresenceDocsTests : DocsSnippetTest {
        private static Pubnub pubnub;

        [SetUp]
        public void SetUp() {
            pubnub = DocsClients.Recording(Role.Open);
        }

        [UnityTest]
        public IEnumerator PubnubInit() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // snippet.pubnub_init
                // Configuration
                PNConfiguration pnConfiguration = new PNConfiguration(new UserId("myUniqueUserId"))
                {
                    SubscribeKey = "demo",
                    PublishKey = "demo",
                    Secure = true
                };

                // Initialize PubNub
                Pubnub pubnub = PubnubUnityUtils.NewUnityPubnub(pnConfiguration);

                // If you're using Unity Editor setup you can get the Pubnub instance from PNManagerBehaviour
                // For more details, see https://www.pubnub.com/docs/sdks/unity#configure-pubnub
                /*
                [SerializeField] private PNManagerBehaviour pubnubManager;
                Pubnub pubnub = pubnubManager.pubnub;
                */

                // snippet.end

                Assert.That(pnConfiguration.SubscribeKey, Is.EqualTo("demo"), "the documented subscribe key is not demo");
                Assert.That(pnConfiguration.PublishKey, Is.EqualTo("demo"), "the documented publish key is not demo");
                Assert.That(pnConfiguration.UserId.ToString(), Is.EqualTo(Resources.SampleUser),
                    "the documented user id is not the sample user id");
                DocsClients.Track(pubnub);

                // The same user id on the live open keyset. Only the keys differ from the documented client.
                var live = DocsClients.Recording(Role.Open, pnConfiguration.UserId.ToString());
                var time = await live.Time().ExecuteAsync();
                Assertions.NoError(time.Status, "time with the live open keys");
                Assertions.Timetoken(time.Result.Timetoken, "time with the live open keys");
            }
        }

        [UnityTest]
        public IEnumerator HereNowSynchronous() {
            LogAssert.ignoreFailingMessages = true;
            try {
                yield return RunAsync().AsCoroutine();
            } finally {
                LogAssert.ignoreFailingMessages = false;
            }

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var reader = DocsClients.Observer(Role.Open);
                var occupantClient = DocsClients.Observer(Role.Open, Resources.PresenceOccupant);
                var presence = await MessagingSupport.JoinAsync(occupantClient, Resources.CoolChannel);
                await MessagingSupport.WaitForOccupantAsync(reader, Resources.CoolChannel, Resources.PresenceOccupant);
                var mark = recorder.Mark();

                // snippet.here_now_synchronous
                pubnub.HereNow()
                    // tailor the next two lines to example
                    .Channels(new string[] {
                        "coolChannel",
                        "coolChannel2"
                        })
                    .IncludeUUIDs(true)
                    .Execute(new PNHereNowResultEx(
                        (result, status) => {
                            if (status.Error) {
                                // handle error
                                return;
                            }

                            if (result.Channels != null && result.Channels.Count > 0) {
                                foreach (KeyValuePair<string, PNHereNowChannelData> kvp in result.Channels) {
                                    PNHereNowChannelData channelData = kvp.Value;
                                    Debug.Log("---");
                                    Debug.Log("channel:" + channelData.ChannelName);
                                    Debug.Log("occupancy:" + channelData.Occupancy);
                                    Debug.Log("Occupants:");
                                    if (channelData.Occupants != null && channelData.Occupants.Count > 0) {
                                        for (int index = 0; index < channelData.Occupants.Count; index++) {
                                            PNHereNowOccupantData occupant = channelData.Occupants[index];
                                            Debug.Log(string.Format("uuid: {0}", occupant.Uuid));
                                            Debug.Log(string.Format("state:{1}", (occupant.State != null) ?
                                            pubnub.JsonPluggableLibrary.SerializeToJsonString(occupant.State) : ""));
                                        }
                                    }
                                }
                            }
                        }
                    ));
                // snippet.end

                var hereNowCall = await recorder.WaitFor(PNOperationType.PNHereNowOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(hereNowCall, "here_now_synchronous here now");
                var uuidLine = await Wait.Eventually(
                    () => Task.FromResult(MessagingSupport.FirstLine(Log, "uuid: ")),
                    line => line != null,
                    "here_now_synchronous uuid line",
                    timeout: MessagingSupport.ReceiveTimeout);
                Assert.That(uuidLine, Is.EqualTo("uuid: " + Resources.PresenceOccupant), "the occupant was not printed");
                Assert.That(Log.Contains("channel:" + Resources.CoolChannel), Is.True, "the channel was not printed");
                Assert.That(Log.Contains("occupancy:1"), Is.True, "the occupancy was not printed");
                // The sample's string.Format("state:{1}", ...) has one argument, so it throws a FormatException after the uuid line and
                // no state line prints. This pins the docs bug: update it once the sample is fixed.
                await MessagingSupport.SleepToProveAbsenceAsync(TimeSpan.FromSeconds(3));
                Assert.That(Log.Entries.Any(entry => entry.Message.StartsWith("state:", StringComparison.Ordinal)), Is.False,
                    "the synchronous here now printed a state line");
                presence.Stop();
            }
        }

        [UnityTest]
        public IEnumerator HereNowReturningState() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var reader = DocsClients.Observer(Role.Open);
                var occupantClient = DocsClients.Observer(Role.Open, Resources.PresenceOccupant);
                var presence = await MessagingSupport.JoinAsync(occupantClient, Resources.MyChannel);
                await occupantClient.SetPresenceState().Channels(new[] { Resources.MyChannel })
                    .State(new Dictionary<string, object> { { "age", 20 } }).ExecuteAsync();
                await MessagingSupport.WaitForOccupantStateAsync(reader, Resources.MyChannel, Resources.PresenceOccupant, "\"age\":20");
                var mark = recorder.Mark();

                // snippet.here_now_returning_state
                PNResult<PNHereNowResult> herenowResponse = await pubnub.HereNow()
                    .Channels(new string[] {
                        // who is present on those channels?
                        "my_channel"
                    })
                    .IncludeState(true) // include state with request (false by default)
                    .IncludeUUIDs(true) // if false, only shows occupancy count
                    .ExecuteAsync();

                PNHereNowResult herenowResult = herenowResponse.Result;
                PNStatus status = herenowResponse.Status;
                //handle it
                // snippet.end

                var hereNowCall = await recorder.WaitFor(PNOperationType.PNHereNowOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(hereNowCall, "here_now_returning_state here now");
                Assertions.NoError(status, "here_now_returning_state here now");
                Assert.That(herenowResult.Channels.TryGetValue(Resources.MyChannel, out var channelData), Is.True,
                    "my_channel is missing from the here now result");
                var occupantData = channelData.Occupants.FirstOrDefault(item => item.Uuid == Resources.PresenceOccupant);
                Assert.That(occupantData, Is.Not.Null, "the occupant is missing from the here now result");
                var state = pubnub.JsonPluggableLibrary.SerializeToJsonString(occupantData.State);
                Assert.That(state.Contains("\"age\":20"), Is.True, "the occupant state was not returned");
                presence.Stop();
            }
        }

        [UnityTest]
        public IEnumerator HereNowReturnOccupancyOnly() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var reader = DocsClients.Observer(Role.Open);
                var occupantClient = DocsClients.Observer(Role.Open, Resources.PresenceOccupant);
                var presence = await MessagingSupport.JoinAsync(occupantClient, Resources.MyChannel);
                await MessagingSupport.WaitForOccupantAsync(reader, Resources.MyChannel, Resources.PresenceOccupant);
                var mark = recorder.Mark();

                // snippet.here_now_return_occupancy_only
                PNResult<PNHereNowResult> herenowResponse = await pubnub.HereNow()
                    .Channels(new string[] {
                            // who is present on those channels?
                        "my_channel"
                    })
                    .IncludeState(false) // include state with request (false by default)
                    .IncludeUUIDs(false) // if false, only shows occupancy count
                    .ExecuteAsync();

                PNHereNowResult herenowResult = herenowResponse.Result;
                PNStatus status = herenowResponse.Status;
                //handle it
                // snippet.end

                var hereNowCall = await recorder.WaitFor(PNOperationType.PNHereNowOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(hereNowCall, "here_now_return_occupancy_only here now");
                Assertions.NoError(status, "here_now_return_occupancy_only here now");
                Assert.That(herenowResult.Channels.TryGetValue(Resources.MyChannel, out var channelData), Is.True,
                    "my_channel is missing from the here now result");
                Assert.That(channelData.Occupancy, Is.GreaterThanOrEqualTo(1), "the occupancy was not returned");
                Assert.That(channelData.Occupants, Is.Empty, "the occupant list was returned without the flag asking for it");
                presence.Stop();
            }
        }

        [UnityTest]
        public IEnumerator WhereNowBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var reader = DocsClients.Observer(Role.Open);
                var presence = await MessagingSupport.JoinAsync(pubnub, Resources.WhereNowChannel);
                await MessagingSupport.WaitForWhereNowAsync(reader, Resources.DefaultUser, Resources.WhereNowChannel);
                var mark = recorder.Mark();

                // snippet.where_now_basic_usage
                PNResult<PNWhereNowResult> wherenowResponse = await pubnub.WhereNow()
                    .ExecuteAsync();

                PNWhereNowResult wherenowResult = wherenowResponse.Result;
                PNStatus status = wherenowResponse.Status;
                // returns a pojo with channels
                // channel groups which I am part of.
                // snippet.end

                var whereNowCall = await recorder.WaitFor(PNOperationType.PNWhereNowOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(whereNowCall, "where_now_basic_usage where now");
                Assertions.NoError(status, "where_now_basic_usage where now");
                Assert.That(wherenowResult.Channels, Does.Contain(Resources.WhereNowChannel),
                    "the where now result does not list the channel");
                presence.Stop();
            }
        }

        [UnityTest]
        public IEnumerator WhereNowSynchronous() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var reader = DocsClients.Observer(Role.Open);
                var presence = await MessagingSupport.JoinAsync(pubnub, Resources.WhereNowChannel);
                await MessagingSupport.WaitForWhereNowAsync(reader, Resources.DefaultUser, Resources.WhereNowChannel);
                var mark = recorder.Mark();

                // snippet.where_now_synchronous
                pubnub.WhereNow()
                    .Execute(new PNWhereNowResultExt(
                        (result, status) => {
                            // returns a pojo with channels
                            // channel groups which I am part of.
                        }
                    ));
                // snippet.end

                var whereNowCall = await recorder.WaitFor(PNOperationType.PNWhereNowOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(whereNowCall, "where_now_synchronous where now");
                Assert.That(whereNowCall.Path, Does.Contain("/uuid/" + Resources.DefaultUser),
                    "the where now call did not name the sample user");
                presence.Stop();
            }
        }

        [UnityTest]
        public IEnumerator WhereNowOtherUuid() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var reader = DocsClients.Observer(Role.Open);
                var otherClient = DocsClients.Observer(Role.Open, Resources.SomeOtherUuid);
                var presence = await MessagingSupport.JoinAsync(otherClient, Resources.WhereNowChannel);
                await MessagingSupport.WaitForWhereNowAsync(reader, Resources.SomeOtherUuid, Resources.WhereNowChannel);
                var mark = recorder.Mark();

                // snippet.where_now_other_uuid
                PNResult<PNWhereNowResult> wherenowResponse = await pubnub.WhereNow()
                    .Uuid("some-other-uuid") // uuid of the user we want to spy on.
                    .ExecuteAsync();

                PNWhereNowResult wherenowResult = wherenowResponse.Result;
                PNStatus status = wherenowResponse.Status;
                // returns a pojo with channels
                // channel groups which "some-other-uuid" part of.ere_now_example_1
                // snippet.end

                var whereNowCall = await recorder.WaitFor(PNOperationType.PNWhereNowOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(whereNowCall, "where_now_other_uuid where now");
                Assertions.NoError(status, "where_now_other_uuid where now");
                Assert.That(whereNowCall.Path, Does.Contain("/uuid/" + Resources.SomeOtherUuid),
                    "the where now call did not name the other uuid");
                Assert.That(wherenowResult.Channels, Does.Contain(Resources.WhereNowChannel),
                    "the where now result does not list the channel");
                presence.Stop();
            }
        }

        [UnityTest]
        public IEnumerator SetPresenceStateBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var reader = DocsClients.Observer(Role.Open);
                var presence = await MessagingSupport.JoinAsync(pubnub, Resources.Ch1, Resources.Ch2, Resources.Ch3);
                var mark = recorder.Mark();

                // snippet.set_presence_state_basic_usage
                Dictionary<string, object> myState = new Dictionary<string, object>();
                myState.Add("age", 20);

                PNResult<PNSetStateResult> setstateResponse = await pubnub.SetPresenceState()
                    .Channels(new string[] {
                        "ch1",
                        "ch2",
                        "ch3"
                    })
                    .State(myState)
                    .ExecuteAsync();

                PNSetStateResult setstateResult = setstateResponse.Result;
                PNStatus status = setstateResponse.Status;
                // handle set state response
                // snippet.end

                var setStateCall = await recorder.WaitFor(PNOperationType.PNSetStateOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(setStateCall, "set_presence_state_basic_usage set state");
                Assertions.NoError(status, "set_presence_state_basic_usage set state");
                await Wait.Eventually(
                    () => MessagingSupport.StateOfAsync(reader, Resources.DefaultUser, Resources.Ch1),
                    state => state.Contains("\"age\":20"),
                    "set_presence_state_basic_usage state of ch1",
                    timeout: MessagingSupport.PresenceTimeout);
                presence.Stop();
            }
        }

        [UnityTest]
        public IEnumerator GetPresenceStateBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var reader = DocsClients.Observer(Role.Open);
                var suchClient = DocsClients.Observer(Role.Open, Resources.SuchUuid);
                var presence = await MessagingSupport.JoinAsync(suchClient, Resources.Ch1);
                await suchClient.SetPresenceState().Channels(new[] { Resources.Ch1 })
                    .State(new Dictionary<string, object> { { "age", 20 } }).ExecuteAsync();
                await MessagingSupport.WaitForOccupantStateAsync(reader, Resources.Ch1, Resources.SuchUuid, "\"age\":20");
                var mark = recorder.Mark();

                // snippet.get_presence_state_basic_usage
                PNResult<PNGetStateResult> getstateResponse = await pubnub.GetPresenceState()
                    .Channels(new string[] {
                        // channels to fetch state for
                        "ch1",
                        "ch2",
                        "ch3"
                    })
                    .ChannelGroups(new string[] {
                        // channel groups to fetch state for
                        "cg1",
                        "cg2",
                        "cg3"
                    })
                    .Uuid("suchUUID") // uuid of user to fetch, or for own uuid
                    .ExecuteAsync();

                PNGetStateResult getstateResult = getstateResponse.Result;
                PNStatus status = getstateResponse.Status;
                // handle response
                // snippet.end

                var getStateCall = await recorder.WaitFor(PNOperationType.PNGetStateOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(getStateCall, "get_presence_state_basic_usage get state");
                Assertions.NoError(status, "get_presence_state_basic_usage get state");
                var state = pubnub.JsonPluggableLibrary.SerializeToJsonString(getstateResult.StateByUUID);
                Assert.That(state.Contains("\"age\":20"), Is.True, "the state of suchUUID was not returned");
                presence.Stop();
            }
        }

        [UnityTest]
        public IEnumerator SetPresenceStateSynchronous() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var reader = DocsClients.Observer(Role.Open);
                var presence = await MessagingSupport.JoinAsync(pubnub, Resources.Ch1, Resources.Ch2, Resources.Ch3);
                var mark = recorder.Mark();

                // snippet.set_presence_state_synchronous
                Dictionary<string, object> myState = new Dictionary<string, object>();
                myState.Add("age", 20);

                pubnub.SetPresenceState()
                    .Channels(new string[] {
                        "ch1",
                        "ch2",
                        "ch3"
                    })
                    .State(myState)
                    .Execute(new PNSetStateResultExt(
                        (result, status) => {
                            // handle set state response
                        }
                    ));
                // snippet.end

                var setStateCall = await recorder.WaitFor(PNOperationType.PNSetStateOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(setStateCall, "set_presence_state_synchronous set state");
                await Wait.Eventually(
                    () => MessagingSupport.StateOfAsync(reader, Resources.DefaultUser, Resources.Ch1),
                    state => state.Contains("\"age\":20"),
                    "set_presence_state_synchronous state of ch1",
                    timeout: MessagingSupport.PresenceTimeout);
                presence.Stop();
            }
        }

        [UnityTest]
        public IEnumerator GetPresenceStateSynchronous() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var reader = DocsClients.Observer(Role.Open);
                var suchClient = DocsClients.Observer(Role.Open, Resources.SuchUuid);
                var presence = await MessagingSupport.JoinAsync(suchClient, Resources.Ch1);
                await suchClient.SetPresenceState().Channels(new[] { Resources.Ch1 })
                    .State(new Dictionary<string, object> { { "age", 20 } }).ExecuteAsync();
                await MessagingSupport.WaitForOccupantStateAsync(reader, Resources.Ch1, Resources.SuchUuid, "\"age\":20");
                var mark = recorder.Mark();

                // snippet.get_presence_state_synchronous
                pubnub.GetPresenceState()
                    .Channels(new string[] {
                        // channels to fetch state for
                        "ch1",
                        "ch2",
                        "ch3"
                    })
                    .ChannelGroups(new string[] {
                        // channel groups to fetch state for
                        "cg1",
                        "cg2",
                        "cg3"
                    })
                    .Uuid("suchUUID") // uuid of user to fetch, or for own uuid
                    .Execute(new PNGetStateResultExt(
                        (result, status) => {
                            // handle response
                        }
                    ));
                // snippet.end

                var getStateCall = await recorder.WaitFor(PNOperationType.PNGetStateOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(getStateCall, "get_presence_state_synchronous get state");
                Assert.That(getStateCall.Path, Does.Contain("/uuid/" + Resources.SuchUuid),
                    "the get state call did not name suchUUID");
                presence.Stop();
            }
        }

        [UnityTest]
        public IEnumerator SetPresenceStateForChannelGroups() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var reader = DocsClients.Observer(Role.Open);
                var presence = await MessagingWatch.Start(pubnub, new[] { Resources.Ch1, Resources.Ch2, Resources.Ch3 },
                    new[] { Resources.Cg1, Resources.Cg2, Resources.Cg3 }, withPresence: true);
                var mark = recorder.Mark();

                // snippet.set_presence_state_for_channel_groups
                Dictionary<string, object> myState = new Dictionary<string, object>();
                myState.Add("age", 20);

                PNResult<PNSetStateResult> setstateResponse = await pubnub.SetPresenceState()
                    .ChannelGroups(new string[] {
                        // apply on those channel groups
                        "cg1",
                        "cg2",
                        "cg3"
                    })
                    .Channels(new string[] {
                        // apply on those channels
                        "ch1",
                        "ch2",
                        "ch3"
                    })
                    .State(myState) // the new state
                    .ExecuteAsync();

                PNSetStateResult setstateResult = setstateResponse.Result;
                PNStatus status = setstateResponse.Status;
                // on new state for those channels
                // snippet.end

                var setStateCall = await recorder.WaitFor(PNOperationType.PNSetStateOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(setStateCall, "set_presence_state_for_channel_groups set state");
                Assertions.NoError(status, "set_presence_state_for_channel_groups set state");
                await Wait.Eventually(
                    () => MessagingSupport.StateOfAsync(reader, Resources.DefaultUser, Resources.Ch1),
                    state => state.Contains("\"age\":20"),
                    "set_presence_state_for_channel_groups state of ch1",
                    timeout: MessagingSupport.PresenceTimeout);
                presence.Stop();
            }
        }
    }
}
