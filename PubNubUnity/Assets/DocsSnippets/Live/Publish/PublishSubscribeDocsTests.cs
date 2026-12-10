// snippet.using
using PubnubApi;

// snippet.end

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace PubnubApi.Unity.DocsSnippets.Live.Publish {
    /// <summary>
    /// Live tests of the publish and subscribe docs samples (Publish/PublishSubscribeSample.cs). The text
    /// between a start marker and its end marker is the published sample. The arrangement is above it and the assertions
    /// below it. The static pubnub field is the recording client of the open keyset, assigned in SetUp through
    /// <see cref="InstallRecordingClient"/>, so the samples that use the shared client send their requests with the live keys.
    /// The samples that are static methods read the field, so it is static as well.
    /// </summary>
    public class PublishSubscribeDocsTests : DocsSnippetTest {
        private static Pubnub pubnub;

        // Covers the second handshake rejection of the placeholder keys, which follows about 65 seconds after Subscribe.
        private static readonly TimeSpan HandshakeRetryTimeout = TimeSpan.FromSeconds(120);

        [SetUp]
        public void SetUp() {
            InstallRecordingClient(DocsClients.Recording(Role.Open));
        }

        private static void InstallRecordingClient(Pubnub client) {
            pubnub = client;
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
                Assert.That(pnConfiguration.Secure, Is.True, "the documented configuration is not secure");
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
        public IEnumerator PublishBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.publish_basic_usage
                try
                {
                    // Publishing a message to a channel
                    Dictionary<string, float> position = new Dictionary<string, float>
                    {
                        { "lat", 32F },
                        { "lng", 32F }
                    };

                    Debug.Log("before pub: " + pubnub.JsonPluggableLibrary.SerializeToJsonString(position));

                    PNResult<PNPublishResult> publishResponse = await pubnub.Publish()
                        .Message(position)
                        .Channel("my_channel")
                        .CustomMessageType("text-message")
                        .ExecuteAsync();

                    PNPublishResult publishResult = publishResponse.Result;
                    PNStatus status = publishResponse.Status;

                    if (!status.Error)
                    {
                        Debug.Log("pub timetoken: " + publishResult.Timetoken.ToString());
                        Debug.Log("pub status code : " + status.StatusCode.ToString());
                    }
                    else
                    {
                        Debug.LogError("Error occurred: " + pubnub.JsonPluggableLibrary.SerializeToJsonString(status));
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Request cannot be executed due to error: {ex.Message}");
                }
                // snippet.end

                var publishCall = await recorder.WaitFor(PNOperationType.PNPublishOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(publishCall, "publish_basic_usage publish");
                Assertions.NoErrorLogged(Log);
                await Wait.Eventually(
                    () => Task.FromResult(Log.Contains("pub status code : 200")),
                    found => found,
                    "publish_basic_usage status code line",
                    timeout: MessagingSupport.ReceiveTimeout);
                var timetokenLine = MessagingSupport.FirstLine(Log, "pub timetoken: ");
                Assert.That(timetokenLine != null && Regex.IsMatch(timetokenLine, @"^pub timetoken: \d{17}$"), Is.True,
                    "publish_basic_usage printed no 17 digit timetoken line");
            }
        }

        [UnityTest]
        public IEnumerator PublishSynchronous() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.publish_synchronous
                //Publishing Dictionary
                Dictionary<string, float> position = new Dictionary<string, float>();
                position.Add("lat", 32F);
                position.Add("lng", 32F);

                Debug.Log("before pub: " + pubnub.JsonPluggableLibrary.SerializeToJsonString(position));

                pubnub.Publish()
                    .Message(position)
                    .Channel("my_channel")
                    .CustomMessageType("text-message")
                    .Execute(new PNPublishResultExt(
                        (result, status) =>
                        {
                            Debug.Log("pub timetoken: " + result.Timetoken.ToString());
                            Debug.Log("pub status code : " + status.StatusCode.ToString());
                        }
                    ));
                // snippet.end

                var publishCall = await recorder.WaitFor(PNOperationType.PNPublishOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(publishCall, "publish_synchronous publish");
                var timetokenLine = await Wait.Eventually(
                    () => Task.FromResult(MessagingSupport.FirstLine(Log, "pub timetoken: ")),
                    line => line != null,
                    "publish_synchronous timetoken line",
                    timeout: MessagingSupport.ReceiveTimeout);
                Assert.That(Regex.IsMatch(timetokenLine, @"^pub timetoken: \d{17}$"), Is.True,
                    "publish_synchronous printed no 17 digit timetoken line");
                await Wait.Eventually(
                    () => Task.FromResult(Log.Contains("pub status code : 200")),
                    found => found,
                    "publish_synchronous status code line",
                    timeout: MessagingSupport.ReceiveTimeout);
            }
        }

        [UnityTest]
        public IEnumerator PublishWithMetadata() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var observer = DocsClients.Observer(Role.Open);
                var before = await observer.Time().ExecuteAsync();
                Assertions.NoError(before.Status, "time before the publish with metadata");
                var since = before.Result.Timetoken;
                var mark = recorder.Mark();

                // snippet.publish_with_metadata
                string[] arrayMessage = new string[]
                {
                    "hello",
                    "there"
                };

                pubnub.Publish()
                    .Message(arrayMessage.ToList())
                    .Channel("suchChannel")
                    .ShouldStore(true)
                    .Meta(new Dictionary<string, object>() { { "someKey", "someValue" } })
                    .UsePOST(true)
                    .CustomMessageType("text-message")
                    .Execute(new PNPublishResultExt(
                        (result, status) =>
                        {
                            // handle publish result, status always present, result if successful
                            // status.Error to see if error happened
                        }
                    ));
                // snippet.end

                var publishCall = await recorder.WaitFor(PNOperationType.PNPublishOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(publishCall, "publish_with_metadata publish");
                Assert.That(publishCall.Method, Is.EqualTo("POST"), "publish_with_metadata was not sent with POST");

                var stored = await Wait.Eventually(
                    () => MessagingSupport.HistorySinceAsync(observer, Resources.SuchChannel, since),
                    items => items.Any(item => IsPublishedSample(observer, item)),
                    "publish_with_metadata stored message",
                    timeout: MessagingSupport.ReceiveTimeout);
                var sample = stored.First(item => IsPublishedSample(observer, item));
                var meta = sample.Meta ?? new Dictionary<string, object>();
                Assert.That(meta.TryGetValue("someKey", out var someKey) ? someKey?.ToString() : null, Is.EqualTo("someValue"),
                    "the stored message does not carry the someKey meta value");
            }
        }

        [UnityTest]
        public IEnumerator PublishStoreForHours() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // snippet.publish_store_for_hours
                var publishResult = await pubnub.Publish()
                    .Channel("coolChannel")
                    .Message("test")
                    .ShouldStore(true)
                    .Ttl(10)
                    .ExecuteAsync();
                // snippet.end

                Assertions.NoError(publishResult.Status, "publish_store_for_hours publish");
                Assertions.Timetoken(publishResult.Result.Timetoken, "publish_store_for_hours publish");
            }
        }

        // snippet.publish_mobile_payload

        public class MobilePayload
        {
            public Dictionary<string, object> pn_apns;
            public Dictionary<string, object> pn_gcm;
            public Dictionary<string, object> full_game;
        }

        public static void PublishMobilePayload()
        {
            Dictionary<string, object> apnsData = new Dictionary<string, object>();
            apnsData.Add("aps", new Dictionary<string, object>()
            {
                { "alert", "Game update 49ers touchdown" },
                { "badge", 2 }
            });
            apnsData.Add("teams", new string[] { "49ers", "raiders" });
            apnsData.Add("score", new int[] { 7, 0 });

            Dictionary<string, object> gcmData = new Dictionary<string, object>();
            gcmData.Add("data", new Dictionary<string, object>()
            {
                {
                    "summary", "Game update 49ers touchdown"
                },
                {
                    "teams", new string[] { "49ers", "raiders" }
                },
                {
                    "score", new int[] { 7, 0 }
                },
                {
                    "lastplay", "5yd run up the middle"
                },
            });

            MobilePayload mobilePayload = new MobilePayload();
            mobilePayload.pn_apns = apnsData;
            mobilePayload.pn_gcm = gcmData;
            mobilePayload.full_game = new Dictionary<string, object>()
            {
                { "date", "2014.05.20" },
                { "foobar", "Data that is not pertinent to devices" }
            };

            pubnub.Publish()
                .Message(mobilePayload)
                .Channel("my_channel")
                .ShouldStore(true)
                .CustomMessageType("text-message")
                .Execute(new PNPublishResultExt(
                    (result, status) =>
                    {
                        // Check whether request successfully completed or not.
                        if (status.Error)
                        {
                            // something bad happened.
                            Debug.Log(
                                $"error while publishing: {pubnub.JsonPluggableLibrary.SerializeToJsonString(status)}");
                        }
                        else
                        {
                            Debug.Log($"published with timetoken: {result.Timetoken}");
                        }
                    }
                ));
        }
        // snippet.end
        // lint: used-by MobilePayloadIsPublished

        [UnityTest]
        public IEnumerator MobilePayloadIsPublished() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                PublishMobilePayload();

                var publishCall = await recorder.WaitFor(PNOperationType.PNPublishOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(publishCall, "publish_mobile_payload publish");
                await Wait.Eventually(
                    () => Task.FromResult(MessagingSupport.FirstLine(Log, "published with timetoken: ")),
                    line => line != null,
                    "publish_mobile_payload published line",
                    timeout: MessagingSupport.ReceiveTimeout);
                Assertions.NoErrorLogged(Log);
            }
        }

        [UnityTest]
        public IEnumerator FireBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var watch = await MessagingWatch.Start(DocsClients.Observer(Role.Open), new[] { Resources.SampleMyChannel });
                var mark = recorder.Mark();

                // snippet.fire_basic_usage
                string[] arrMessage = new string[]
                {
                    "hello",
                    "there"
                };

                pubnub.Fire()
                    .Message(arrMessage.ToList())
                    .Channel("my-channel")
                    .UsePOST(true)
                    .Execute(new PNPublishResultExt(
                        (result, status) =>
                        {
                            if (status.Error)
                            {
                                Debug.Log(
                                    $"error while publishing: {pubnub.JsonPluggableLibrary.SerializeToJsonString(status)}");
                            }
                            else
                            {
                                Debug.Log($"published with timetoken: {result.Timetoken}");
                            }
                        }
                    ));
                // snippet.end

                var fireCall = await recorder.WaitFor(PNOperationType.PNFireOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(fireCall, "fire_basic_usage fire");
                Assert.That(fireCall.Method, Is.EqualTo("POST"), "fire_basic_usage was not sent with POST");
                await Wait.Eventually(
                    () => Task.FromResult(MessagingSupport.FirstLine(Log, "published with timetoken: ")),
                    line => line != null,
                    "fire_basic_usage published line",
                    timeout: MessagingSupport.ReceiveTimeout);
                Assertions.NoErrorLogged(Log);

                // Fire is not delivered to subscribers: no message reaches the watch in this window.
                var heard = true;
                try {
                    await watch.NextMessage<object>(message => true, TimeSpan.FromSeconds(5));
                } catch (TimeoutException) {
                    heard = false;
                }

                Assert.That(heard, Is.False, "the fire reached a subscriber");
                watch.Stop();
            }
        }

        [UnityTest]
        public IEnumerator SignalBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var watch = await MessagingWatch.Start(DocsClients.Observer(Role.Open), new[] { Resources.SignalChannel });
                var mark = recorder.Mark();

                // snippet.signal_basic_usage
                Dictionary<string, string> myMessage = new Dictionary<string, string>();
                myMessage.Add("msg", "Hello Signals");

                pubnub.Signal()
                    .Message(myMessage)
                    .Channel("foo")
                    .CustomMessageType("text-message")
                    .Execute(new PNPublishResultExt((result, status) =>
                    {
                        if (status.Error)
                        {
                            Debug.Log(status.ErrorData.Information);
                        }
                        else
                        {
                            Debug.Log(result.Timetoken);
                        }
                    }));
                // snippet.end

                var signalCall = await recorder.WaitFor(PNOperationType.PNSignalOperation, MessagingSupport.RecordTimeout, mark);
                Assertions.RecordedOk(signalCall, "signal_basic_usage signal");
                var signal = await watch.NextSignal<object>(
                    received => received.Channel == Resources.SignalChannel && received.Message != null);
                Assert.That(signal.Channel, Is.EqualTo(Resources.SignalChannel), "the signal arrived on another channel");
                watch.Stop();
            }
        }

        [UnityTest]
        public IEnumerator SubscribeBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(new[] { Resources.MyChannel });

                // snippet.subscribe_basic_usage
                pubnub.Subscribe<string>()
                    .Channels(new string[]
                    {
                        // subscribe to channels
                        "my_channel"
                    })
                    .Execute();
                // snippet.end

                var status = await connected;
                Assert.That(status.Error, Is.False, "the sample subscription reported an error status");

                // The sample's client receives messages published by another client on the same channel.
                var timetoken = await MessagingSupport.PublishAsync(
                    DocsClients.Observer(Role.Open), Resources.MyChannel, new { text = "subscribe_basic_usage" });
                var received = await watch.NextMessage<string>(message => message.Timetoken == timetoken);
                Assert.That(received.Channel, Is.EqualTo(Resources.MyChannel), "the received message is on another channel");
            }
        }

        [UnityTest]
        public IEnumerator SubscribeWithLogging() {
            LogAssert.ignoreFailingMessages = true;
            try {
                yield return RunAsync().AsCoroutine();
            } finally {
                LogAssert.ignoreFailingMessages = false;
            }

            async Task RunAsync() {
                // snippet.subscribe_with_logging
                PNConfiguration pnConfiguration = new PNConfiguration(new UserId("myUniqueUserId"))
                {
                    // subscribeKey from admin panel
                    SubscribeKey = "my_subkey", // required
                    // publishKey from admin panel (only required if publishing)
                    PublishKey = "my_pubkey",
                    // logging level declaration
                    LogLevel = PubnubLogLevel.Debug
                };

                Pubnub pubnub = PubnubUnityUtils.NewUnityPubnub(pnConfiguration);

                pubnub.Subscribe<string>()
                    .Channels(new string[]
                    {
                        // subscribe to channels
                        "my_channel"
                    })
                    .Execute();
                // snippet.end

                // The sample's client is a local of the sample, so the test tracks it to destroy it in teardown.
                DocsClients.Track(pubnub);

                // The sample's client writes its SDK debug output through System.Diagnostics.Debug, which the Release build of
                // the SDK does not emit (PubnubDefaultLogger.cs), so no SDK line reaches the Unity console before a Unity logger
                // is attached.
                Assert.That(Log.Contains("PubNub-" + pubnub.InstanceId), Is.False,
                    "the sample's SDK output reached the Unity console before a Unity logger was attached");

                // The transport writes each HTTP response at debug level (TransportLogger.cs:40-55). The first handshake response
                // arrives about 30 seconds after Subscribe, so a logger attached here still receives every handshake response.
                // The watch is attached at the same point, before any network response can arrive.
                pubnub.SetLogger(new UnityPubNubLogger(pubnub.InstanceId));
                var watch = MessagingWatch.Listen(pubnub);

                // Measured against the public origin, a subscribe with the placeholder key gets HTTP 400 with the body
                // "Invalid Subscribe Key" after about 30 seconds, not at once. The SDK retries with the exponential policy of
                // PNConfiguration.cs:312, Exponential(2, 150, 6), after waits of 2, 2, 4, 8, 16 and 32 seconds
                // (RetryConfiguration.cs:71-81 and HandshakeEffectHandler.cs:135-138). The second rejection therefore follows
                // about 65 seconds after Subscribe. The give-up comes after the seventh rejection, about 275 seconds after
                // Subscribe, which is past the 180 second limit of a Unity test, so this test pins the retry instead.
                await Wait.Eventually(
                    () => Task.FromResult(Log.Entries.Count(entry => entry.Message.Contains("operation=PNSubscribeOperation")
                        && entry.Message.Contains("Status: 400"))),
                    count => count >= 2,
                    "subscribe_with_logging second handshake rejection",
                    timeout: HandshakeRetryTimeout,
                    interval: TimeSpan.FromSeconds(1));

                // The SDK emits no status while it retries (HandshakingState.cs:36-43 and HandshakeReconnectingState.cs:49-54),
                // so no status of any kind reaches the watch during the retries.
                var heard = true;
                try {
                    await watch.NextStatus(status => true, TimeSpan.FromSeconds(1));
                } catch (TimeoutException) {
                    heard = false;
                }

                Assert.That(heard, Is.False, "a status reached the listener while the SDK was retrying the handshake");

                // The same subscribe with the live open keyset connects.
                var live = DocsClients.Recording(Role.Open, Resources.SampleUser);
                var liveWatch = MessagingWatch.Listen(live);
                var connected = liveWatch.NextConnected(new[] { Resources.MyChannel });
                live.Subscribe<string>()
                    .Channels(new string[] { Resources.MyChannel })
                    .Execute();
                var liveStatus = await connected;
                Assert.That(liveStatus.Error, Is.False, "the live subscription reported an error status");
            }
        }

        [UnityTest]
        public IEnumerator SubscribeBasicUsageNew() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var watch = MessagingWatch.Listen(pubnub);
                var connectedChannel = watch.NextConnected(new[] { Resources.ChannelName });
                var connectedSet = watch.NextConnected(
                    new[] { Resources.Channel1, Resources.Channel2 },
                    new[] { Resources.ChannelGroup1, Resources.ChannelGroup2 });

                // snippet.subscribe_basic_usage_new
                Subscription subscription1 = pubnub.Channel("channelName").Subscription();
                subscription1.Subscribe<object>();

                SubscriptionSet subscriptionSet = pubnub.SubscriptionSet(
                    new string[] { "channel1", "channel2" },
                    new string[] { "channel_group_1", "channel_group_2" },
                    SubscriptionOptions.ReceivePresenceEvents
                );

                subscriptionSet.Subscribe<object>();
                // snippet.end

                Assert.That((await connectedChannel).Error, Is.False, "the channelName subscription reported an error status");
                Assert.That((await connectedSet).Error, Is.False, "the subscription set reported an error status");
                var channels = pubnub.GetSubscribedChannels();
                Assert.That(channels, Does.Contain(Resources.ChannelName), "channelName is not subscribed");
                Assert.That(channels, Does.Contain(Resources.Channel1), "channel1 is not subscribed");
                Assert.That(channels, Does.Contain(Resources.Channel2), "channel2 is not subscribed");
                var groups = pubnub.GetSubscribedChannelGroups();
                Assert.That(groups, Does.Contain(Resources.ChannelGroup1), "channel_group_1 is not subscribed");
                Assert.That(groups, Does.Contain(Resources.ChannelGroup2), "channel_group_2 is not subscribed");
            }
        }

        [UnityTest]
        public IEnumerator SubscribeMultipleChannels() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(new[] { Resources.MyChannel1, Resources.MyChannel2 });

                // snippet.subscribe_multiple_channels
                pubnub.Subscribe<string>()
                    .Channels(new string[]
                    {
                        // subscribe to channels information
                        "my_channel1",
                        "my_channel2"
                    })
                    .Execute();
                // snippet.end

                var status = await connected;
                Assert.That(status.Error, Is.False, "the sample subscription reported an error status");
                var channels = pubnub.GetSubscribedChannels();
                Assert.That(channels, Does.Contain(Resources.MyChannel1), "my_channel1 is not subscribed");
                Assert.That(channels, Does.Contain(Resources.MyChannel2), "my_channel2 is not subscribed");
            }
        }

        [UnityTest]
        public IEnumerator SubscribeWithPresence() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // Earlier tests of the run subscribed the same user to my_channel and did not leave it, and the teardown
                // destroys clients without a leave. The service does not send a join for a user that is still present, so
                // the user leaves first, and the test waits until the here now of the channel stops listing it.
                var observer = DocsClients.Observer(Role.Open);
                var reset = await MessagingWatch.Start(pubnub, new[] { Resources.MyChannel });
                reset.Stop();
                await WaitUntilNotPresentAsync(observer, Resources.MyChannel, Resources.DefaultUser);

                var presence = await MessagingWatch.Start(observer, new[] { Resources.MyChannel }, withPresence: true);

                // snippet.subscribe_with_presence
                pubnub.Subscribe<string>()
                    .Channels(new string[]
                    {
                        // subscribe to channels
                        "my_channel"
                    })
                    .WithPresence() // also subscribe to related presence information
                    .Execute();
                // snippet.end

                // The sample's client keeps the user present until it unsubscribes, so the next test starts clean.
                Cleanup.AfterTest("leave my_channel", () => {
                    pubnub.UnsubscribeAll<object>();
                    return Task.CompletedTask;
                });

                var join = await presence.NextPresence(evt => evt.Event == "join" && evt.Uuid == Resources.DefaultUser);
                Assert.That(join.Channel, Is.EqualTo(Resources.MyChannel), "the join event is on another channel");
                presence.Stop();
            }

            static async Task WaitUntilNotPresentAsync(Pubnub reader, string channel, string userId) {
                await Wait.Eventually(
                    () => MessagingSupport.OccupantsAsync(reader, channel, withState: false),
                    occupants => !occupants.Any(occupant => occupant.Uuid == userId),
                    "the presence of " + userId + " on " + channel + " to clear",
                    timeout: MessagingSupport.PresenceTimeout);
            }
        }

        [UnityTest]
        public IEnumerator SubscribeWithState() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.subscribe_with_state
                var listener = new SubscribeCallbackListener();
                listener.onStatus += (pubnubObj, status) =>
                {
                 if (status.Category == PNStatusCategory.PNConnectedCategory)
                 {
                  Dictionary<string, object> data = new Dictionary<string, object>();
                  data.Add("FieldA", "Awesome");
                  data.Add("FieldB", 10);

                  pubnub.SetPresenceState()
                   .Channels(new string[] { "awesomeChannel" })
                   .ChannelGroups(new string[] { "awesomeChannelGroup" })
                   .State(data)
                   .Execute(new PNSetStateResultExt(
                    (r, s) =>
                    {
                     // handle set state response
                    }
                   ));
                 }
                };
                pubnub.AddListener(listener);

                pubnub.Subscribe<string>()
                    .Channels(new string[]
                    {
                        "awesomeChannel"
                    })
                    .Execute();
                // snippet.end

                var stateCall = await recorder.WaitFor(PNOperationType.PNSetStateOperation, MessagingSupport.ReceiveTimeout, mark);
                Assertions.RecordedOk(stateCall, "subscribe_with_state set state");
                Assert.That(stateCall.Path, Does.Contain(Resources.AwesomeChannel),
                    "the state was not set on the channel of the sample");
            }
        }

        [UnityTest]
        public IEnumerator SubscribeChannelGroup() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ChannelGroupSupport.CreateGroupAsync(Resources.Cg1, Resources.Ch1, Resources.Ch2);
                await ChannelGroupSupport.CreateGroupAsync(Resources.Cg2, Resources.Ch1, Resources.Ch2);
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(
                    new[] { Resources.Ch1, Resources.Ch2 },
                    new[] { Resources.Cg1, Resources.Cg2 });

                // snippet.subscribe_channel_group
                pubnub.Subscribe<string>()
                    .Channels(new string[]
                    {
                        // subscribe to channels
                        "ch1",
                        "ch2"
                    })
                    .ChannelGroups(new string[]
                    {
                        // subscribe to channel groups
                        "cg1",
                        "cg2"
                    })
                    .WithTimetoken(1337L) // optional, pass a timetoken
                    .WithPresence() // also subscribe to related presence information
                    .Execute();
                // snippet.end

                var status = await connected;
                Assert.That(status.Error, Is.False, "the sample subscription reported an error status");
                Assert.That(pubnub.GetSubscribedChannelGroups(), Does.Contain(Resources.Cg1), "cg1 is not subscribed");
                Assert.That(pubnub.GetSubscribedChannelGroups(), Does.Contain(Resources.Cg2), "cg2 is not subscribed");
            }
        }

        [UnityTest]
        public IEnumerator SubscribeChannelGroupPresence() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ChannelGroupSupport.CreateGroupAsync(Resources.Cg1, Resources.Ch1, Resources.Ch2);
                await ChannelGroupSupport.CreateGroupAsync(Resources.Cg2, Resources.Ch1, Resources.Ch2);
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(Array.Empty<string>(), new[] { Resources.Cg1, Resources.Cg2 });

                // snippet.subscribe_channel_group_presence
                pubnub.Subscribe<string>()
                    .ChannelGroups(new string[]
                    {
                        // subscribe to channel groups
                        "cg1",
                        "cg2"
                    })
                    .WithTimetoken(1337L) // optional, pass a timetoken
                    .WithPresence() // also subscribe to related presence information
                    .Execute();
                // snippet.end

                var status = await connected;
                Assert.That(status.Error, Is.False, "the sample subscription reported an error status");
                Assert.That(pubnub.GetSubscribedChannelGroups(), Does.Contain(Resources.Cg1), "cg1 is not subscribed with presence");
            }
        }

        // snippet.subscribe_custom_type
        public class Phone
        {
            public string Number { get; set; }
            public string Extenion { get; set; }

            [Newtonsoft.Json.JsonConverter(typeof(Newtonsoft.Json.Converters.StringEnumConverter))]
            public PhoneType PhoneType { get; set; }
        }

        public enum PhoneType
        {
            Home,
            Mobile,
            Work
        }

        public static void SubscribeWithCustomType()
        {
            Phone myPhone = new Phone()
            {
                Number = "111-222-2222",
                PhoneType = PhoneType.Mobile,
                Extenion = "11"
            };

            pubnub.Publish()
                .Message(myPhone)
                .Channel("my_channel")
                .ShouldStore(true)
                .Execute(new PNPublishResultExt(
                    (result, status) =>
                    {
                        // Check whether request successfully completed or not.
                        if (status.Error)
                        {
                            // something bad happened.
                            Debug.Log("error happened while publishing: " +
                                              pubnub.JsonPluggableLibrary.SerializeToJsonString(status));
                        }
                        else
                        {
                            Debug.Log("publish worked! timetoken: " + result.Timetoken.ToString());
                        }
                    }
                ));

            SubscribeCallbackListener objectListenerSubscribeCallack = new SubscribeCallbackListener();
            objectListenerSubscribeCallack.onMessage += (pubnubObj, message) => {
             //message.Message gives the Phone object because you subscribed to type Phone during subscribe.
            };

            pubnub.AddListener(objectListenerSubscribeCallack);
            pubnub.Subscribe<Phone>()
                .Channels(new string[]
                {
                    "my_channel" // subscribe to channels
                })
                .Execute();

            //If you are subscribing to multiple message types, then
            SubscribeCallbackListener stringListenerSubscribeCallback = new SubscribeCallbackListener();
            stringListenerSubscribeCallback.onMessage += (pubnubObj, message) => {
             //message.Message gives the string object because you subscribed to type "string" during subscribe.
             string phoneStringMessage = message.Message.ToString(); //this is your string message
             //using pluggable JSON library from the Pubnub instance, but you can use any form of JSON deserialization you wish
             var deserializedMessage = pubnub.JsonPluggableLibrary.DeserializeToObject<Phone>(phoneStringMessage);
            };

            pubnub.AddListener(stringListenerSubscribeCallback);
            pubnub.Subscribe<string>()
                .Channels(new string[]
                {
                    "my_channel" // subscribe to channels
                })
                .Execute();
        }
        // snippet.end
        // lint: used-by SubscribeWithCustomTypeDelivers

        [UnityTest]
        public IEnumerator SubscribeWithCustomTypeDelivers() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var observer = DocsClients.Observer(Role.Open);
                var watch = await MessagingWatch.Start(observer, new[] { Resources.MyChannel });

                SubscribeWithCustomType();

                var printed = await Wait.Eventually(
                    () => Task.FromResult(MessagingSupport.FirstLine(Log, "publish worked! timetoken: ")),
                    line => line != null,
                    "subscribe_custom_type publish line",
                    timeout: MessagingSupport.ReceiveTimeout);
                var timetoken = long.Parse(printed.Substring("publish worked! timetoken: ".Length));
                var received = await watch.NextMessage<object>(message => message.Timetoken == timetoken);
                var json = observer.JsonPluggableLibrary.SerializeToJsonString(received.Message);
                var phone = observer.JsonPluggableLibrary.DeserializeToObject<Phone>(json);
                Assert.That(phone.Number, Is.EqualTo("111-222-2222"), "the phone number was not delivered");
                Assert.That(phone.Extenion, Is.EqualTo("11"), "the phone extension was not delivered");
                Assert.That(phone.PhoneType, Is.EqualTo(PhoneType.Mobile), "the phone type was not delivered");
                watch.Stop();
            }
        }

        [UnityTest]
        public IEnumerator CreateSubscriptionSetFromIndividual() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(new[] { Resources.ChannelName }, new[] { Resources.ChannelGroupName });

                // snippet.create_subscription_set_from_individual
                // Create a subscription from a channel entity
                Subscription subscription1 = pubnub.Channel("channelName").Subscription();

                // Create a subscription from a channel group entity
                Subscription subscription2 = pubnub.ChannelGroup("channelGroupName").Subscription();

                // create a subscription set from individual entities
                SubscriptionSet subscriptionSet = subscription1.Add(subscription2);

                subscriptionSet.Subscribe<object>();
                // snippet.end

                var status = await connected;
                Assert.That(status.Error, Is.False, "the sample subscription reported an error status");
                Assert.That(pubnub.GetSubscribedChannels(), Does.Contain(Resources.ChannelName), "channelName is not subscribed");
                Assert.That(pubnub.GetSubscribedChannelGroups(), Does.Contain(Resources.ChannelGroupName),
                    "channelGroupName is not subscribed");
            }
        }

        [UnityTest]
        public IEnumerator WildcardSubscribe() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(new[] { Resources.WildcardChannel });

                // snippet.wildcard_subscribe
                pubnub.Subscribe<string>()
                    .Channels(new string[]
                    {
                        // subscribe to channels information
                        "foo.*"
                    })
                    .Execute();
                // snippet.end

                var status = await connected;
                Assert.That(status.Error, Is.False, "the wildcard subscription reported an error status");

                var timetoken = await MessagingSupport.PublishAsync(
                    DocsClients.Observer(Role.Open), Resources.WildcardMember, new { text = "wildcard_subscribe" });
                // The sample subscribes with string, so the wildcard match arrives as PNMessageResult<string>.
                var received = await watch.NextMessage<string>(message => message.Timetoken == timetoken);
                Assert.That(received.Channel, Is.EqualTo(Resources.WildcardMember), "the wildcard did not match foo.bar");
                Assert.That(received.Subscription, Is.EqualTo(Resources.WildcardChannel),
                    "the message did not arrive through the foo.* subscription");
            }
        }

        [UnityTest]
        public IEnumerator UnsubscribeBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(new[] { Resources.MyChannel });
                pubnub.Subscribe<string>().Channels(new[] { Resources.MyChannel }).Execute();
                Assert.That((await connected).Error, Is.False, "the setup subscription failed");

                // snippet.unsubscribe_basic_usage
                pubnub.Unsubscribe<string>()
                    .Channels(new string[]
                    {
                        "my_channel"
                    })
                    .Execute();
                // snippet.end

                await Wait.Eventually(
                    () => Task.FromResult(pubnub.GetSubscribedChannels()),
                    channels => !channels.Contains(Resources.MyChannel),
                    "unsubscribe_basic_usage channel list",
                    timeout: MessagingSupport.ReceiveTimeout);
            }
        }

        [UnityTest]
        public IEnumerator UnsubscribeMultipleChannels() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ChannelGroupSupport.CreateGroupAsync(Resources.Cg1, Resources.Ch1);
                await ChannelGroupSupport.CreateGroupAsync(Resources.Cg2, Resources.Ch2);
                await ChannelGroupSupport.CreateGroupAsync(Resources.Cg3, Resources.Ch3);
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(
                    new[] { Resources.Ch1, Resources.Ch2, Resources.Ch3 },
                    new[] { Resources.Cg1, Resources.Cg2, Resources.Cg3 });
                pubnub.Subscribe<string>()
                    .Channels(new[] { Resources.Ch1, Resources.Ch2, Resources.Ch3 })
                    .ChannelGroups(new[] { Resources.Cg1, Resources.Cg2, Resources.Cg3 })
                    .Execute();
                Assert.That((await connected).Error, Is.False, "the setup subscription failed");

                // snippet.unsubscribe_multiple_channels
                pubnub.Unsubscribe<string>()
                    .Channels(new string[]
                    {
                        "ch1",
                        "ch2",
                        "ch3"
                    })
                    .ChannelGroups(new string[]
                    {
                        "cg1",
                        "cg2",
                        "cg3"
                    })
                    .Execute();
                // snippet.end

                await Wait.Eventually(
                    () => Task.FromResult(pubnub.GetSubscribedChannels()),
                    channels => !channels.Contains(Resources.Ch1) && !channels.Contains(Resources.Ch2)
                        && !channels.Contains(Resources.Ch3),
                    "unsubscribe_multiple_channels channel list",
                    timeout: MessagingSupport.ReceiveTimeout);
                await Wait.Eventually(
                    () => Task.FromResult(pubnub.GetSubscribedChannelGroups()),
                    groups => !groups.Contains(Resources.Cg1) && !groups.Contains(Resources.Cg2)
                        && !groups.Contains(Resources.Cg3),
                    "unsubscribe_multiple_channels group list",
                    timeout: MessagingSupport.ReceiveTimeout);
            }
        }

        [UnityTest]
        public IEnumerator UnsubscribeChannelGroup() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ChannelGroupSupport.CreateGroupAsync(Resources.Cg1, Resources.Ch1);
                await ChannelGroupSupport.CreateGroupAsync(Resources.Cg2, Resources.Ch2);
                await ChannelGroupSupport.CreateGroupAsync(Resources.Cg3, Resources.Ch3);
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(
                    Array.Empty<string>(),
                    new[] { Resources.Cg1, Resources.Cg2, Resources.Cg3 });
                pubnub.Subscribe<string>()
                    .ChannelGroups(new[] { Resources.Cg1, Resources.Cg2, Resources.Cg3 })
                    .Execute();
                Assert.That((await connected).Error, Is.False, "the setup subscription failed");

                // snippet.unsubscribe_channel_group
                pubnub.Unsubscribe<string>()
                    .ChannelGroups(new string[]
                    {
                        "cg1",
                        "cg2",
                        "cg3"
                    })
                    .Execute();
                // snippet.end

                await Wait.Eventually(
                    () => Task.FromResult(pubnub.GetSubscribedChannelGroups()),
                    groups => !groups.Contains(Resources.Cg1) && !groups.Contains(Resources.Cg2)
                        && !groups.Contains(Resources.Cg3),
                    "unsubscribe_channel_group group list",
                    timeout: MessagingSupport.ReceiveTimeout);
            }
        }

        [UnityTest]
        public IEnumerator UnsubscribeAllBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(new[] { Resources.MyChannel });
                pubnub.Subscribe<string>().Channels(new[] { Resources.MyChannel }).Execute();
                Assert.That((await connected).Error, Is.False, "the setup subscription failed");

                // snippet.unsubscribe_all_basic_usage
                pubnub.UnsubscribeAll<string>();
                // snippet.end

                await Wait.Eventually(
                    () => Task.FromResult(pubnub.GetSubscribedChannels()),
                    channels => channels.Count == 0,
                    "unsubscribe_all_basic_usage channel list",
                    timeout: MessagingSupport.ReceiveTimeout);
            }
        }

        [UnityTest]
        public IEnumerator AddListenersBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var watch = MessagingWatch.Listen(pubnub);
                var connectedChannel = watch.NextConnected(new[] { Resources.ChannelName });
                var connectedSet = watch.NextConnected(
                    new[] { Resources.Channel1, Resources.Channel2 },
                    new[] { Resources.ChannelGroup1, Resources.ChannelGroup2 });

                // snippet.add_listeners_basic_usage
                Subscription subscription1 = pubnub.Channel("channelName").Subscription();

                SubscriptionSet subscriptionSet = pubnub.SubscriptionSet(
                    new string[] { "channel1", "channel2" },
                    new string[] { "channel_group_1", "channel_group_2" },
                    SubscriptionOptions.ReceivePresenceEvents
                );

                SubscribeCallbackListener eventListener = new SubscribeCallbackListener();
                eventListener.onMessage += delegate(Pubnub pn, PNMessageResult<object> messageEvent) {
                 Debug.Log($"received message {messageEvent.Message}");
                };
                eventListener.onPresence += delegate(Pubnub pn, PNPresenceEventResult e) { Debug.Log("Presence event"); };
                eventListener.onStatus += delegate(Pubnub pn, PNStatus s) { Debug.Log("Status event"); };

                subscription1.AddListener(eventListener);
                subscriptionSet.onSignal += (Pubnub pn, PNSignalResult<object> signalEvent) =>
                {
                    Debug.Log($"Message received {signalEvent.Message}");
                };

                subscription1.Subscribe<object>();
                subscriptionSet.Subscribe<object>();
                // snippet.end

                Assert.That((await connectedChannel).Error, Is.False, "the channelName subscription reported an error status");
                Assert.That((await connectedSet).Error, Is.False, "the subscription set reported an error status");

                var observer = DocsClients.Observer(Role.Open);
                Assertions.NoError((await observer.Publish().Channel(Resources.ChannelName)
                    .Message("hello").ExecuteAsync()).Status, "publish to channelName");
                Assertions.NoError((await observer.Signal().Channel(Resources.Channel1)
                    .Message("hello signal").ExecuteAsync()).Status, "signal to channel1");

                var messageLine = await Wait.Eventually(
                    () => Task.FromResult(MessagingSupport.FirstLine(Log, "received message ")),
                    line => line != null,
                    "add_listeners_basic_usage message line",
                    timeout: MessagingSupport.ReceiveTimeout);
                Assert.That(messageLine, Does.Contain("hello"), "the channelName message was not received");
                var signalLine = await Wait.Eventually(
                    () => Task.FromResult(MessagingSupport.FirstLine(Log, "Message received ")),
                    line => line != null,
                    "add_listeners_basic_usage signal line",
                    timeout: MessagingSupport.ReceiveTimeout);
                Assert.That(signalLine, Does.Contain("hello signal"), "the signal was not received by the subscription set");
            }
        }

        [UnityTest]
        public IEnumerator AddListenerBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var watch = MessagingWatch.Listen(pubnub);
                var connectedChannel = watch.NextConnected(new[] { Resources.ChannelName });
                var connectedFirst = watch.NextConnected(new[] { Resources.First });

                // snippet.add_listener_basic_usage
                // Add event-specific listeners
                // Add a listener to receive Message changes
                Subscription subscription1 = pubnub.Channel("channelName").Subscription();

                subscription1.onMessage += (Pubnub pn, PNMessageResult<object> messageEvent) =>
                {
                    Debug.Log($"Message received {messageEvent.Message}");
                };

                subscription1.Subscribe<object>();


                // Add multiple listeners
                SubscribeCallbackListener eventListener = new SubscribeCallbackListener(
                    delegate(Pubnub pn, PNMessageResult<object> messageEvent)
                    {
                        Debug.Log($"received message {messageEvent.Message}");
                    },
                    delegate(Pubnub pn, PNPresenceEventResult e) { Debug.Log("Presence event"); },
                    delegate(Pubnub pn, PNSignalResult<object> e) { Debug.Log("Signal event"); },
                    delegate(Pubnub pn, PNObjectEventResult e) { Debug.Log("Object event"); },
                    delegate(Pubnub pn, PNDataSyncEventResult e) { Debug.Log("Data Sync event"); },
                    delegate(Pubnub pn, PNMessageActionEventResult e) { Debug.Log("Message Action event"); },
                    delegate(Pubnub pn, PNFileEventResult e) { Debug.Log("File event"); },
                    delegate(Pubnub pn, PNStatus e) { Debug.Log("Status event"); }
                );

                Channel firstChannel = pubnub.Channel("first");
                var subscription = firstChannel.Subscription(SubscriptionOptions.ReceivePresenceEvents);
                subscription.AddListener(eventListener);
                subscription.Subscribe<object>();
                // snippet.end

                Assert.That((await connectedChannel).Error, Is.False, "the channelName subscription reported an error status");
                Assert.That((await connectedFirst).Error, Is.False, "the first subscription reported an error status");

                var observer = DocsClients.Observer(Role.Open);
                await MessagingSupport.PublishAsync(observer, Resources.ChannelName, "hello");
                await MessagingSupport.PublishAsync(observer, Resources.First, "there");

                // The sample's subscription logs the channelName message, and its listener logs the message of the first channel.
                var messageLine = await Wait.Eventually(
                    () => Task.FromResult(MessagingSupport.FirstLine(Log, "Message received ")),
                    line => line != null,
                    "add_listener_basic_usage message line",
                    timeout: MessagingSupport.ReceiveTimeout);
                Assert.That(messageLine, Does.Contain("hello"), "the channelName message was not received");
                var firstLine = await Wait.Eventually(
                    () => Task.FromResult(MessagingSupport.FirstLine(Log, "received message ")),
                    line => line != null,
                    "add_listener_basic_usage first line",
                    timeout: MessagingSupport.ReceiveTimeout);
                Assert.That(firstLine, Does.Contain("there"), "the first message was not received by the listener");
            }
        }

        [UnityTest]
        public IEnumerator AddListenerMethod1() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(new[] { Resources.MyChannel });

                // snippet.add_listener_method1
                // Adding listener.
                pubnub.AddListener(new SubscribeCallbackListener(
                    delegate(Pubnub pnObj, PNMessageResult<object> pubMsg)
                    {
                        Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(pubMsg));
                        var channelName = pubMsg.Channel;
                        var channelGroupName = pubMsg.Subscription;
                        var pubTT = pubMsg.Timetoken;
                        var msg = pubMsg.Message;
                        var publisher = pubMsg.Publisher;
                    },
                    delegate(Pubnub pnObj, PNPresenceEventResult presenceEvnt)
                    {
                        Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(presenceEvnt));
                        var action = presenceEvnt.Event; // Can be join, leave, state-change or timeout
                        var channelName = presenceEvnt.Channel; // The channel for which the message belongs
                        var occupancy = presenceEvnt.Occupancy; // No. of users connected with the channel
                        var state = presenceEvnt.State; // User State
                        var channelGroupName =
                            presenceEvnt.Subscription; //  The channel group or wildcard subscription match (if exists)
                        var publishTime = presenceEvnt.Timestamp; // Publish timetoken
                        var timetoken = presenceEvnt.Timetoken; // Current timetoken
                        var uuid = presenceEvnt.Uuid; // UUIDs of users who are connected with the channel
                    },
                    delegate(Pubnub pnObj, PNSignalResult<object> signalMsg)
                    {
                        Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(signalMsg));
                        var channelName = signalMsg.Channel; // The channel for which the signal belongs
                        var channelGroupName =
                            signalMsg.Subscription; // The channel group or wildcard subscription match (if exists)
                        var pubTT = signalMsg.Timetoken; // Publish timetoken
                        var msg = signalMsg.Message; // The Payload
                        var publisher = signalMsg.Publisher; //The Publisher
                    },
                    delegate(Pubnub pnObj, PNObjectEventResult objectEventObj)
                    {
                        var channelName = objectEventObj.Channel; // Channel
                        var channelMetadata = objectEventObj.ChannelMetadata; //Channel Metadata
                        var uidMetadata = objectEventObj.UuidMetadata; // UUID metadata
                        var evnt = objectEventObj.Event; // Event
                        var type = objectEventObj.Type; // Event type
                        if (objectEventObj.Type == "uuid")
                        {
                            /* got uuid metadata related event. */
                        }
                        else if (objectEventObj.Type == "channel")
                        {
                            /* got channel metadata related event. */
                        }
                        else if (objectEventObj.Type == "membership")
                        {
                            /* got membership related event. */
                        }

                        Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(objectEventObj));
                    },
                    delegate(Pubnub pnObj, PNDataSyncEventResult dataSyncEventObj)
                    {
                     var channelName = dataSyncEventObj.Channel; // Channel
                     var evnt = dataSyncEventObj.Event; // Event
                     var type = dataSyncEventObj.Type; // Event type
                     if (type == "user")
                     {
                      /* got user related event. */
                     }
                     else if (type == "channel")
                     {
                      /* got channel related event. */
                     }
                     else if (type == "membership")
                     {
                      /* got membership related event. */
                     }
                     else if (type == "entity")
                     {
                      /* got generic entity related event. */
                     }
                     else if (type == "relationship")
                     {
                      /* got generic relationship related event. */
                     }
                     Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(dataSyncEventObj));
                    },
                    delegate(Pubnub pnObj, PNMessageActionEventResult msgActionEvent)
                    {
                        //handle message action
                        var channelName = msgActionEvent.Channel; // The channel for which the message belongs
                        var msgEvent = msgActionEvent.Action; // message action added or removed
                        var msgActionType = msgActionEvent.Event; // message action type
                        var messageTimetoken = msgActionEvent.MessageTimetoken; // The timetoken of the original message
                        var actionTimetoken = msgActionEvent.ActionTimetoken; //The timetoken of the message action
                    },
                    delegate(Pubnub pnObj, PNFileEventResult fileEvent)
                    {
                        //handle file message event
                        var channelName = fileEvent.Channel;
                        var chanelGroupName = fileEvent.Subscription;
                        var fieldId = (fileEvent.File != null) ? fileEvent.File.Id : null;
                        var fileName = (fileEvent.File != null) ? fileEvent.File.Name : null;
                        var fileUrl = (fileEvent.File != null) ? fileEvent.File.Url : null;
                        var fileMessage = fileEvent.Message;
                        var filePublisher = fileEvent.Publisher;
                        var filePubTT = fileEvent.Timetoken;
                    },
                    delegate(Pubnub pnObj, PNStatus pnStatus)
                    {
                        Debug.Log($"{pnStatus.Operation} {pnStatus.Category} {pnStatus.StatusCode}");
                        var affectedChannelGroups =
                            pnStatus.AffectedChannelGroups; // The channel groups affected in the operation, of type array.
                        var affectedChannels =
                            pnStatus.AffectedChannels; // The channels affected in the operation, of type array.
                        var category = pnStatus.Category; //Returns PNConnectedCategory
                        var operation = pnStatus.Operation; //Returns PNSubscribeOperation
                    }
                ));

                //Add listener to receive Signal messages
                SubscribeCallbackListener signalSubscribeCallback = new SubscribeCallbackListener();
                signalSubscribeCallback.onSignal += delegate (Pubnub pubnubObj, PNSignalResult<object> message) {
                  // Handle new signal message stored in message.Message
                 };
                signalSubscribeCallback.onStatus += delegate (Pubnub pubnubObj, PNStatus status) {
                  // the status object returned is always related to subscribe but could contain
                  // information about subscribe, heartbeat, or errors
                 };
                pubnub.AddListener(signalSubscribeCallback);

                //Add listener to receive Events
                SubscribeCallbackListener eventListener = new SubscribeCallbackListener();
                eventListener.onObject += delegate(Pubnub pnObj, PNObjectEventResult objectEvent) {
                 string channelMetadataId = objectEvent.Channel; // The channel
                 string uuidMetadataId = objectEvent.UuidMetadata.Uuid; // The UUID
                 string objEvent = objectEvent.Event; // The event name that occurred
                 string eventType = objectEvent.Type; // The event type that occurred
                 PNUuidMetadataResult uuidMetadata = objectEvent.UuidMetadata; // UuidMetadata
                 PNChannelMetadataResult channelMetadata = objectEvent.ChannelMetadata; // ChannelMetadata
                };
                pubnub.AddListener(eventListener);
                // snippet.end

                pubnub.Subscribe<string>().Channels(new[] { Resources.MyChannel }).Execute();
                Assert.That((await connected).Error, Is.False, "the subscription reported an error status");

                await MessagingSupport.PublishAsync(DocsClients.Observer(Role.Open), Resources.MyChannel, "add_listener_method1");
                await Wait.Eventually(
                    () => Task.FromResult(Log.Entries.Any(entry => entry.Message.Contains("add_listener_method1"))),
                    printed => printed,
                    "add_listener_method1 message line",
                    timeout: MessagingSupport.ReceiveTimeout);
            }
        }

        // snippet.add_listener_method2
        public class DevSubscribeCallback : SubscribeCallback
        {
            public override void Message<T>(Pubnub pubnub, PNMessageResult<T> message)
            {
                // Handle new message stored in message.Message
            }

            public override void Presence(Pubnub pubnub, PNPresenceEventResult presence)
            {
                // handle incoming presence data
            }

            public override void Signal<T>(Pubnub pubnub, PNSignalResult<T> signal)
            {
                // Handle new signal message stored in signal.Message
            }

            public override void Status(Pubnub pubnub, PNStatus status)
            {
                // the status object returned is always related to subscribe but could contain
                // information about subscribe, heartbeat, or errors
                // use the PNOperationType to switch on different options
                switch (status.Operation)
                {
                    // let's combine unsubscribe and subscribe handling for ease of use
                    case PNOperationType.PNSubscribeOperation:
                    case PNOperationType.PNUnsubscribeOperation:
                        // note: subscribe statuses never have traditional
                        // errors, they just have categories to represent the
                        // different issues or successes that occur as part of subscribe
                        switch (status.Category)
                        {
                            case PNStatusCategory.PNConnectedCategory:
                                // this is expected for a subscribe, this means there is no error or issue whatsoever
                                break;
                            case PNStatusCategory.PNReconnectedCategory:
                                // this usually occurs if subscribe temporarily fails but reconnects. This means
                                // there was an error but there is no longer any issue
                                break;
                            case PNStatusCategory.PNDisconnectedCategory:
                                // this is the expected category for an unsubscribe. This means there
                                // was no error in unsubscribing from everything
                                break;
                            case PNStatusCategory.PNUnexpectedDisconnectCategory:
                                // this is usually an issue with the internet connection, this is an error, handle appropriately
                                break;
                            case PNStatusCategory.PNAccessDeniedCategory:
                                // this means that Access Manager does allow this client to subscribe to this
                                // channel and channel group configuration. This is another explicit error
                                break;
                            default:
                                // More errors can be directly specified by creating explicit cases for other
                                // error categories of `PNStatusCategory` such as `PNTimeoutCategory` or `PNMalformedFilterExpressionCategory` or `PNDecryptionErrorCategory`
                                break;
                        }

                        break;
                    case PNOperationType.PNHeartbeatOperation:
                        // heartbeat operations can in fact have errors, so it is important to check first for an error.
                        if (status.Error)
                        {
                            // There was an error with the heartbeat operation, handle here
                        }
                        else
                        {
                            // heartbeat operation was successful
                        }

                        break;
                    default:
                        // Encountered unknown status type
                        break;
                }
            }

            public override void ObjectEvent(Pubnub pubnub, PNObjectEventResult objectEvent)
            {
                // handle incoming user, space and membership event data
            }

            public override void MessageAction(Pubnub pubnub, PNMessageActionEventResult messageAction)
            {
                // handle incoming message action events
            }

            public override void File(Pubnub pubnub, PNFileEventResult fileEvent)
            {
                // handle incoming file messages
            }
        }

        public static void AddListenerMethod2()
        {
            // Usage of the above listener
            DevSubscribeCallback regularListener = new DevSubscribeCallback();
            pubnub.AddListener(regularListener);
        }
        // snippet.end
        // lint: used-by DevSubscribeCallbackIsRegistered

        [UnityTest]
        public IEnumerator DevSubscribeCallbackIsRegistered() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                AddListenerMethod2();
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(new[] { Resources.MyChannel });
                pubnub.Subscribe<string>().Channels(new[] { Resources.MyChannel }).Execute();
                var status = await connected;
                Assert.That(status.Error, Is.False, "the subscription with the registered callback reported an error status");
                Assert.That(pubnub.GetSubscribedChannels(), Does.Contain(Resources.MyChannel),
                    "my_channel is not subscribed with the registered callback");
            }
        }

        [UnityTest]
        public IEnumerator AddConnectionStatusListener() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // snippet.add_connection_status_listener
                SubscribeCallbackListener eventListener = new SubscribeCallbackListener();
                eventListener.onStatus += delegate(Pubnub pn, PNStatus e) { Debug.Log("Status event"); };

                pubnub.AddListener(eventListener);
                // snippet.end

                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(new[] { Resources.MyChannel });
                pubnub.Subscribe<string>().Channels(new[] { Resources.MyChannel }).Execute();
                Assert.That((await connected).Error, Is.False, "the subscription reported an error status");
                var statusLine = await Wait.Eventually(
                    () => Task.FromResult(MessagingSupport.FirstLine(Log, "Status event")),
                    line => line != null,
                    "add_connection_status_listener status line",
                    timeout: MessagingSupport.ReceiveTimeout);
                Assert.That(statusLine, Is.EqualTo("Status event"), "the status listener did not print");
            }
        }

        [UnityTest]
        public IEnumerator UnsubscribeNewBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.unsubscribe_new_basic_usage
                Subscription subscription1 = pubnub.Channel("channelName").Subscription();

                SubscriptionSet subscriptionSet = pubnub.SubscriptionSet(
                    new string[] { "channel1", "channel2" },
                    new string[] { "channel_group_1", "channel_group_2" },
                    SubscriptionOptions.ReceivePresenceEvents
                );

                subscription1.Subscribe<object>();
                subscriptionSet.Subscribe<object>();

                subscription1.Unsubscribe<object>();
                subscriptionSet.Unsubscribe<object>();
                // snippet.end

                // The recorder shows the subscribe and the leave of the sample. The handshake of the subscription set carries its
                // channel groups in the query string, so its path shows no channel names. Its leave does name the channels.
                var subscribed = await recorder.WaitFor(PNOperationType.PNSubscribeOperation, MessagingSupport.RecordTimeout, mark,
                    call => call.Path.Contains(Resources.ChannelName));
                Assert.That(subscribed.Path, Does.Contain(Resources.ChannelName), "the subscribe did not name channelName");
                var subscribedSet = await recorder.WaitFor(PNOperationType.PNSubscribeOperation, MessagingSupport.RecordTimeout, mark,
                    call => !call.Path.Contains(Resources.ChannelName));
                Assert.That(subscribedSet.Method, Is.EqualTo("GET"), "the subscription set handshake was not recorded");
                var left = await recorder.WaitFor(PNOperationType.Leave, MessagingSupport.RecordTimeout, mark,
                    call => call.Path.Contains(Resources.ChannelName));
                Assert.That(left.Path, Does.Contain(Resources.ChannelName), "the leave did not name channelName");
                var leftSet = await recorder.WaitFor(PNOperationType.Leave, MessagingSupport.RecordTimeout, mark,
                    call => call.Path.Contains(Resources.Channel1));
                Assert.That(leftSet.Path, Does.Contain(Resources.Channel1), "the leave of the subscription set did not name channel1");

                await Wait.Eventually(
                    () => Task.FromResult(pubnub.GetSubscribedChannels()),
                    channels => !channels.Contains(Resources.ChannelName) && !channels.Contains(Resources.Channel1)
                        && !channels.Contains(Resources.Channel2),
                    "unsubscribe_new_basic_usage channel list",
                    timeout: MessagingSupport.ReceiveTimeout);
                await Wait.Eventually(
                    () => Task.FromResult(pubnub.GetSubscribedChannelGroups()),
                    groups => !groups.Contains(Resources.ChannelGroup1) && !groups.Contains(Resources.ChannelGroup2),
                    "unsubscribe_new_basic_usage group list",
                    timeout: MessagingSupport.ReceiveTimeout);
            }
        }

        [UnityTest]
        public IEnumerator CreateChannel() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(new[] { Resources.ChannelName });

                // snippet.create_channel
                var channel = pubnub.Channel("channelName");

                // Listener to add relevant callbacks to
                SubscribeCallbackListener channelListener = new SubscribeCallbackListener();

                channel.Subscription().AddListener(channelListener);
                channel.Subscription().Subscribe<object>();
                // snippet.end

                var status = await connected;
                Assert.That(status.Error, Is.False, "the channelName subscription reported an error status");
                var timetoken = await MessagingSupport.PublishAsync(
                    DocsClients.Observer(Role.Open), Resources.ChannelName, new { text = "create_channel" });
                var received = await watch.NextMessage<object>(message => message.Timetoken == timetoken);
                Assert.That(received.Channel, Is.EqualTo(Resources.ChannelName), "the message is on another channel");
            }
        }

        [UnityTest]
        public IEnumerator CreateChannelGroup() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ChannelGroupSupport.CreateGroupAsync(Resources.ChannelGroupName, Resources.ChannelGroupMember);
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(Array.Empty<string>(), new[] { Resources.ChannelGroupName });

                // snippet.create_channel_group
                var channelGroup = pubnub.ChannelGroup("channelGroupName");

                // Listener to add relevant callbacks to
                SubscribeCallbackListener channelGroupListener = new SubscribeCallbackListener();

                channelGroup.Subscription().AddListener(channelGroupListener);
                channelGroup.Subscription().Subscribe<object>();
                // snippet.end

                var status = await connected;
                Assert.That(status.Error, Is.False, "the channel group subscription reported an error status");
                var timetoken = await MessagingSupport.PublishAsync(
                    DocsClients.Observer(Role.Open), Resources.ChannelGroupMember, new { text = "create_channel_group" });
                var received = await watch.NextMessage<object>(message => message.Timetoken == timetoken);
                Assert.That(received.Channel, Is.EqualTo(Resources.ChannelGroupMember),
                    "the group did not deliver the member message");
            }
        }

        [UnityTest]
        public IEnumerator CreateChannelMetadata() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(new[] { Resources.ChannelMetadataId });

                // snippet.create_channel_metadata
                var channelMetadata = pubnub.ChannelMetadata("channelMetadata");

                // Listener to add relevant callbacks to
                SubscribeCallbackListener channelMetadataListener = new SubscribeCallbackListener();

                channelMetadata.Subscription().AddListener(channelMetadataListener);
                channelMetadata.Subscription().Subscribe<object>();
                // snippet.end

                var status = await connected;
                Assert.That(status.Error, Is.False, "the channel metadata subscription reported an error status");
                var admin = DocsClients.Observer(Role.Open);
                Cleanup.AfterTest("remove the channel metadata", async () =>
                    (await admin.RemoveChannelMetadata().Channel(Resources.ChannelMetadataId).ExecuteAsync()).Status);
                var write = await admin.SetChannelMetadata().Channel(Resources.ChannelMetadataId)
                    .Name("docs snippets channel").ExecuteAsync();
                Assertions.NoError(write.Status, "set the channel metadata");
                var change = await watch.NextObjectEvent(
                    evt => evt.Type == "channel" && evt.Channel == Resources.ChannelMetadataId);
                Assert.That(change.Event, Is.EqualTo("set"), "the channel metadata change was not an update");
                watch.Stop();
            }
        }

        [UnityTest]
        public IEnumerator CreateUserMetadata() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(new[] { Resources.UserMetadataId });

                // snippet.create_user_metadata
                var userMetadata = pubnub.UserMetadata("userMetadata");

                // Listener to add relevant callbacks to
                SubscribeCallbackListener userMetadataListener = new SubscribeCallbackListener();

                userMetadata.Subscription().AddListener(userMetadataListener);
                userMetadata.Subscription().Subscribe<object>();
                // snippet.end

                var status = await connected;
                Assert.That(status.Error, Is.False, "the user metadata subscription reported an error status");
                var admin = DocsClients.Observer(Role.Open);
                Cleanup.AfterTest("remove the user metadata", async () =>
                    (await admin.RemoveUuidMetadata().Uuid(Resources.UserMetadataId).ExecuteAsync()).Status);
                var write = await admin.SetUuidMetadata().Uuid(Resources.UserMetadataId)
                    .Name("docs snippets user").ExecuteAsync();
                Assertions.NoError(write.Status, "set the user metadata");
                var change = await watch.NextObjectEvent(
                    evt => evt.Type == "uuid" && evt.Channel == Resources.UserMetadataId);
                Assert.That(change.Event, Is.EqualTo("set"), "the user metadata change was not an update");
                watch.Stop();
            }
        }

        private static bool IsPublishedSample(Pubnub client, PNHistoryItemResult item) {
            var entry = client.JsonPluggableLibrary.SerializeToJsonString(item.Entry);
            return entry.Contains("hello") && entry.Contains("there");
        }
    }
}
