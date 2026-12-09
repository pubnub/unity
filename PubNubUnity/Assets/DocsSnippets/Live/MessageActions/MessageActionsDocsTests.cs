// snippet.using
using PubnubApi;
using PubnubApi.Unity;

// snippet.end
using System;
using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.MessageActions {
    /// <summary>
    /// Live tests of the message actions docs samples (Assets/Snippets/MessageActions/MessageActionsSample.cs). The text
    /// between a start marker and its end marker is the published sample. The arrangement is above it and the assertions
    /// below it. The static pubnub field is the recording client of the open keyset, assigned in SetUp, so the samples
    /// that use the shared client send their requests with the live keys.
    /// </summary>
    public class MessageActionsDocsTests : DocsSnippetTest {
        private static readonly TimeSpan RecordTimeout = TimeSpan.FromSeconds(15);

        private static Pubnub pubnub;

        [SetUp]
        public void SetUp() {
            pubnub = DocsClients.Recording(Role.Open);
        }

        [UnityTest]
        public IEnumerator Init() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // snippet.init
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

                // The same user id and security on the live open keyset. Only the keys differ from the documented client.
                var keys = Env.KeysOf(Role.Open);
                var liveConfig = new PNConfiguration(new UserId(Resources.SampleUser)) {
                    PublishKey = keys.PublishKey,
                    SubscribeKey = keys.SubscribeKey,
                    Secure = pnConfiguration.Secure,
                };
                var live = DocsClients.Track(PubnubUnityUtils.NewUnityPubnub(liveConfig));
                var time = await live.Time().ExecuteAsync();
                Assertions.NoError(time.Status, "time with the live open keys");
                Assertions.Timetoken(time.Result.Timetoken, "time with the live open keys");
            }
        }

        [UnityTest]
        public IEnumerator RemoveMessageActionBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // Pinned behavior: the sample's Execute call throws ArgumentException before any request is sent. The request
                // query gets the sample's uuid (RemoveMessageActionOperation.cs:258) and the client's user id (Middleware.cs:36).
                // Middleware.cs:76 merges them with Union, which keeps both entries because their values differ, and then
                // ToDictionary throws on the duplicate key. Execute reaches that line synchronously, at
                // RemoveMessageActionOperation.cs:84 and :143, so the exception surfaces in the sample's call.
                var thrown = Assert.Throws<ArgumentException>(() => {
                // snippet.remove_message_action_basic_usage
                        pubnub.RemoveMessageAction()
                            .Channel("my_channel")
                            .MessageTimetoken(15701761818730000)
                            .ActionTimetoken(15701775691010000)
                            .Uuid("mytestuuid")
                            .Execute(new PNRemoveMessageActionResultExt((result, status) =>
                            {
                                //empty result of type PNRemoveMessageActionResult.
                            }));
                // snippet.end
                });

                Assert.That(thrown.Message, Does.Contain("uuid"),
                    "remove_message_action_basic_usage did not fail on the uuid query parameter");
                Assert.That(recorder.Calls.Any(call => call.Index >= mark
                        && call.Operation == PNOperationType.PNRemoveMessageActionOperation), Is.False,
                    "remove_message_action_basic_usage sent a request before it failed");

                // The live copy: a real message and its real timetoken.
                var message = await pubnub.Publish().Channel(Resources.MyChannel).Message("hello").ExecuteAsync();
                Assertions.NoError(message.Status, "publish the message for the live copy");
                var added = await pubnub.AddMessageAction()
                    .Channel(Resources.MyChannel)
                    .MessageTimetoken(message.Result.Timetoken)
                    .Action(new PNMessageAction { Type = "reaction", Value = "smiley_face" })
                    .ExecuteAsync();
                Assertions.NoError(added.Status, "add the action for the live copy");
                var removed = await pubnub.RemoveMessageAction()
                    .Channel(Resources.MyChannel)
                    .MessageTimetoken(message.Result.Timetoken)
                    .ActionTimetoken(added.Result.ActionTimetoken)
                    .ExecuteAsync();
                Assertions.NoError(removed.Status, "remove_message_action_basic_usage live copy");
                var actions = await Wait.Eventually(
                    () => MessageActionsSupport.ActionTimetokensAsync(pubnub),
                    listed => !listed.Contains(added.Result.ActionTimetoken),
                    "the removed action of the live copy");
                Assert.That(actions.Contains(added.Result.ActionTimetoken), Is.False,
                    "the live copy left the removed action in the message actions");
            }
        }

        [UnityTest]
        public IEnumerator GetMessageActionsBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.get_message_actions_basic_usage
                        pubnub.GetMessageActions()
                            .Channel("my_channel")
                            .Execute(new PNGetMessageActionsResultExt((result, status) =>
                            {
                                //result is of type PNGetMessageActionsResult.
                            }));
                // snippet.end

                // The callback body is empty, so the list is not observable in the sample. The test proves the request asked the
                // channel of the sample and was answered with 2xx. The live copy below reads the list that the sample would read.
                var getCall = await recorder.WaitFor(PNOperationType.PNGetMessageActionsOperation, RecordTimeout, mark);
                Assertions.RecordedOk(getCall, "get_message_actions_basic_usage get message actions");
                Assert.That(getCall.Path.Contains("/channel/my_channel"), Is.True,
                    "get_message_actions_basic_usage did not ask for the channel of the sample");

                var message = await pubnub.Publish().Channel(Resources.MyChannel).Message("hello").ExecuteAsync();
                Assertions.NoError(message.Status, "publish the message for the live copy");
                var added = await pubnub.AddMessageAction()
                    .Channel(Resources.MyChannel)
                    .MessageTimetoken(message.Result.Timetoken)
                    .Action(new PNMessageAction { Type = "reaction", Value = "smiley_face" })
                    .ExecuteAsync();
                Assertions.NoError(added.Status, "add the action for the live copy");
                var listed = await Wait.Eventually(
                    () => MessageActionsSupport.ActionTimetokensAsync(pubnub),
                    actions => actions.Contains(added.Result.ActionTimetoken),
                    "the action of the live copy in the message actions");
                Assert.That(listed.Contains(added.Result.ActionTimetoken), Is.True,
                    "the live copy of get message actions did not list the added action");
            }
        }
    }
}
