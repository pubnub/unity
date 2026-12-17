// snippet.using
using PubnubApi;
using PubnubApi.Unity;

// snippet.end
using Debug = UnityEngine.Debug;
using System.Collections;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.Storage {
    /// <summary>
    /// Live tests of the message persistence docs samples (Storage/StorageAndPlaybackSample.cs). The live test keeps the Unity
    /// client setup of the samples. The whole-file fetch sample has its own test class. The history, delete and
    /// message count samples are compiled only, because the C# SDK docs tests run them against the live service.
    /// </summary>
    public class StorageAndPlaybackDocsTests : DocsSnippetTest {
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

                // The same user id and security on the live open keyset. Only the keys differ from the documented client.
                var live = DocsClients.Recording(Role.Open, Resources.SampleUser, config => config.Secure = pnConfiguration.Secure);
                var time = await live.Time().ExecuteAsync();
                Assertions.NoError(time.Status, "time with the live open keys");
                Assertions.Timetoken(time.Result.Timetoken, "time with the live open keys");
            }
        }

        private async Task FetchHistorySynchronous(Pubnub pubnub) {
                // snippet.fetch_history_synchronous
                        pubnub.FetchHistory()
                            .Channels(new string[] { "my_channel" })
                            .IncludeMeta(true)
                            .MaximumPerChannel(25)
                            .Execute(new PNFetchHistoryResultExt((result, status) =>
                            {

                            }));
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task DeleteMessagesBasicUsage(Pubnub pubnub) {
                // snippet.delete_messages_basic_usage
                        PNResult<PNDeleteMessageResult> delMsgResponse = await pubnub.DeleteMessages()
                            .Channel("history_channel")
                            .Start(15088506076921021)
                            .End(15088532035597390)
                            .ExecuteAsync();

                        PNDeleteMessageResult delMsgResult = delMsgResponse.Result;
                        PNStatus status = delMsgResponse.Status;

                        if (status != null && status.Error)
                        {
                            //Check for any error
                            Debug.Log(status.ErrorData.Information);
                        }
                        else if (delMsgResult != null)
                        {
                            //Expect empty object
                            Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(delMsgResult));
                        }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task DeleteMessagesSynchronous(Pubnub pubnub) {
                // snippet.delete_messages_synchronous
                        pubnub.DeleteMessages()
                            .Channel("history_channel")
                            .Start(15088506076921021)
                            .End(15088532035597390)
                            .Execute(new PNDeleteMessageResultExt(
                                (result, status) => {
                                    if (status != null && status.Error) {
                                        //Check for any error
                                        Debug.Log(status.ErrorData.Information);
                                    }
                                    else if (result != null) {
                                        //Expect empty object
                                        Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(result));
                                    }
                                }
                            ));
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task DeleteSpecificMessage(Pubnub pubnub) {
                // snippet.delete_specific_message
                        PNResult<PNDeleteMessageResult> delMsgResponse = await pubnub.DeleteMessages()
                            .Channel("history_channel")
                            .Start(15526611838554309)
                            .End(15526611838554310)
                            .ExecuteAsync();

                        PNDeleteMessageResult delMsgResult = delMsgResponse.Result;
                        PNStatus status = delMsgResponse.Status;

                        if (status != null && status.Error)
                        {
                            //Check for any error
                            Debug.Log(status.ErrorData.Information);
                        }
                        else if (delMsgResult != null)
                        {
                            //Expect empty object
                            Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(delMsgResult));
                        }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task MessageCountsBasicUsage(Pubnub pubnub) {
                // snippet.message_counts_basic_usage
                        PNResult<PNMessageCountResult> msgCountResponse = await pubnub.MessageCounts()
                            .Channels(new string[] { "message_count_channel" })
                            .ChannelsTimetoken(new long[] { 15088506076921021 })
                            .ExecuteAsync();

                        PNMessageCountResult msgCountResult = msgCountResponse.Result;
                        PNStatus status = msgCountResponse.Status;

                        if (status != null && status.Error)
                        {
                            //Check for any error
                            Debug.Log(status.ErrorData.Information);
                        }
                        else
                        {
                            Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(msgCountResult));
                        }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task MessageCountsSynchronous(Pubnub pubnub) {
                // snippet.message_counts_synchronous
                        pubnub.MessageCounts()
                            .Channels(new string[] { "message_count_channel" })
                            .ChannelsTimetoken(new long[] { 15088506076921021 })
                            .Execute(new PNMessageCountResultExt(
                            (result, status) => {
                                if (status != null && status.Error)
                                {
                                    //Check for any error
                                    Debug.Log(status.ErrorData.Information);
                                }
                                else
                                {
                                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(result));
                                }
                            }));
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task MessageCountsMultipleChannels(Pubnub pubnub) {
                // snippet.message_counts_multiple_channels
                        PNResult<PNMessageCountResult> msgCountResponse = await pubnub.MessageCounts()
                            .Channels(new string[] { "message_count_channel", "message_count_channel2" })
                            .ChannelsTimetoken(new long[] { 15088506076921021, 15088506076921131 })
                            .ExecuteAsync();

                        PNMessageCountResult msgCountResult = msgCountResponse.Result;
                        PNStatus status = msgCountResponse.Status;

                        if (status != null && status.Error)
                        {
                            //Check for any error
                            Debug.Log(status.ErrorData.Information);
                        }
                        else
                        {
                            Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(msgCountResult));
                        }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }
    }
}
