// snippet.using
using PubnubApi;
using PubnubApi.Unity;

// snippet.end
using Debug = UnityEngine.Debug;
using System;
using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.Storage {
    /// <summary>
    /// Live tests of the message persistence docs samples (Assets/Snippets/Storage/StorageAndPlaybackSample.cs). The text
    /// between a start marker and its end marker is the published sample. The arrangement is above it and the assertions
    /// below it. The static pubnub field is the recording client of the open keyset, assigned in SetUp, so the samples
    /// that use the shared client send their requests with the live keys.
    /// The samples read fixed channels and fixed timetokens from 2017 to 2019. The tests store their own messages on the
    /// channels the samples read, and the delete samples remove only the messages a test stored, because the sample
    /// ranges lie in the past and remove nothing.
    /// </summary>
    public class StorageAndPlaybackDocsTests : DocsSnippetTest {
        private static readonly TimeSpan RecordTimeout = TimeSpan.FromSeconds(15);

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
        public IEnumerator FetchHistorySynchronous() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var observer = DocsClients.Observer(Role.Open);
                var stored = await StorageSupport.PublishStoredAsync(observer, Resources.MyChannel, "fetch_history_synchronous");
                await StorageSupport.WaitStoredAsync(observer, Resources.MyChannel, stored);
                var mark = recorder.Mark();

                // snippet.fetch_history_synchronous
                        pubnub.FetchHistory()
                            .Channels(new string[] { "my_channel" })
                            .IncludeMeta(true)
                            .MaximumPerChannel(25)
                            .Execute(new PNFetchHistoryResultExt((result, status) =>
                            {

                            }));
                // snippet.end

                var fetchCall = await recorder.WaitFor(PNOperationType.PNFetchHistoryOperation, RecordTimeout, mark);
                // The sample's callback has an empty body, so the request is the only effect a test can see. The status and
                // the path prove that the request went to the channel. The live copy reads the result through the same
                // callback shape and checks the stored message in it.
                Assertions.RecordedOk(fetchCall, "fetch_history_synchronous fetch");
                Assert.That(fetchCall.Path.Contains(Resources.MyChannel), Is.True,
                    "fetch_history_synchronous did not fetch the sample channel");

                var answer = new TaskCompletionSource<PNFetchHistoryResult>(TaskCreationOptions.RunContinuationsAsynchronously);
                observer.FetchHistory()
                    .Channels(new string[] { Resources.MyChannel })
                    .IncludeMeta(true)
                    .MaximumPerChannel(25)
                    .Execute(new PNFetchHistoryResultExt((result, status) => answer.TrySetResult(status.Error ? null : result)));
                var fetched = await StorageSupport.AwaitAnswerAsync(answer, "the callback of fetch_history_synchronous");
                Assert.That(fetched != null && fetched.Messages != null
                    && fetched.Messages.TryGetValue(Resources.MyChannel, out var items)
                    && items.Any(item => item.Timetoken == stored), Is.True,
                    "the callback shape of fetch_history_synchronous did not return the stored message");
            }
        }

        [UnityTest]
        public IEnumerator DeleteMessagesBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var observer = DocsClients.Observer(Role.Open);
                var stored = await StorageSupport.PublishStoredAsync(observer, Resources.HistoryChannel, "delete_messages_basic_usage");
                await StorageSupport.WaitStoredAsync(observer, Resources.HistoryChannel, stored);
                var mark = recorder.Mark();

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

                var deleteCall = await recorder.WaitFor(PNOperationType.PNDeleteMessageOperation, RecordTimeout, mark);
                Assertions.RecordedOk(deleteCall, "delete_messages_basic_usage delete");
                Assertions.NoError(delMsgResponse.Status, "delete_messages_basic_usage delete");
                Assertions.NoErrorLogged(Log);
                // The sample range lies in 2017, before the stored message, so the stored message stays.
                var kept = await StorageSupport.StoredTimetokensAsync(observer, Resources.HistoryChannel);
                Assert.That(kept.Contains(stored), Is.True, "the sample range removed the stored message");
                await StorageSupport.DeleteStoredAsync(observer, Resources.HistoryChannel, stored);
            }
        }

        [UnityTest]
        public IEnumerator DeleteMessagesSynchronous() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var observer = DocsClients.Observer(Role.Open);
                var stored = await StorageSupport.PublishStoredAsync(observer, Resources.HistoryChannel, "delete_messages_synchronous");
                await StorageSupport.WaitStoredAsync(observer, Resources.HistoryChannel, stored);
                var mark = recorder.Mark();
                var entriesBefore = Log.Entries.Count;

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

                var deleteCall = await recorder.WaitFor(PNOperationType.PNDeleteMessageOperation, RecordTimeout, mark);
                Assertions.RecordedOk(deleteCall, "delete_messages_synchronous delete");
                // The callback logs the result when the delete succeeds, so the test waits for the first entry after the request.
                await Wait.Eventually(
                    () => Task.FromResult(Log.Entries.Count),
                    count => count > entriesBefore,
                    "delete_messages_synchronous callback entry");
                Assertions.NoErrorLogged(Log);
                var kept = await StorageSupport.StoredTimetokensAsync(observer, Resources.HistoryChannel);
                Assert.That(kept.Contains(stored), Is.True, "the sample range removed the stored message");
                await StorageSupport.DeleteStoredAsync(observer, Resources.HistoryChannel, stored);
            }
        }

        [UnityTest]
        public IEnumerator DeleteSpecificMessage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var observer = DocsClients.Observer(Role.Open);
                var stored = await StorageSupport.PublishStoredAsync(observer, Resources.HistoryChannel, "delete_specific_message");
                await StorageSupport.WaitStoredAsync(observer, Resources.HistoryChannel, stored);
                var mark = recorder.Mark();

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

                var deleteCall = await recorder.WaitFor(PNOperationType.PNDeleteMessageOperation, RecordTimeout, mark);
                Assertions.RecordedOk(deleteCall, "delete_specific_message delete");
                Assertions.NoError(delMsgResponse.Status, "delete_specific_message delete");
                Assertions.NoErrorLogged(Log);
                // The sample names the message at 2019 timetoken 15526611838554310, which no test stores, so the stored one stays.
                var kept = await StorageSupport.StoredTimetokensAsync(observer, Resources.HistoryChannel);
                Assert.That(kept.Contains(stored), Is.True, "the sample range removed the stored message");
                await StorageSupport.DeleteStoredAsync(observer, Resources.HistoryChannel, stored);
            }
        }

        [UnityTest]
        public IEnumerator MessageCountsBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var observer = DocsClients.Observer(Role.Open);
                var stored = await StorageSupport.PublishStoredAsync(observer, Resources.MessageCountChannel, "message_counts_basic_usage");
                await StorageSupport.WaitCountedAsync(observer, Resources.MessageCountChannel, stored - 1, 1);
                var mark = recorder.Mark();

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

                var countCall = await recorder.WaitFor(PNOperationType.PNMessageCountsOperation, RecordTimeout, mark);
                Assertions.RecordedOk(countCall, "message_counts_basic_usage count");
                Assertions.NoError(msgCountResponse.Status, "message_counts_basic_usage count");
                // The sample counts from 2017, so the count holds every message of the channel since then.
                Assert.That(msgCountResponse.Result.Channels.TryGetValue(Resources.MessageCountChannel, out var counted)
                    && counted >= 1, Is.True, "the sample count of the channel is below the stored message");
                // A count from just before the stored message holds exactly that message.
                var exact = await StorageSupport.MessageCountSinceAsync(observer, Resources.MessageCountChannel, stored - 1);
                Assert.That(exact, Is.EqualTo(1L), "the count since the stored message is not one");
            }
        }

        [UnityTest]
        public IEnumerator MessageCountsSynchronous() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var observer = DocsClients.Observer(Role.Open);
                var stored = await StorageSupport.PublishStoredAsync(observer, Resources.MessageCountChannel, "message_counts_synchronous");
                await StorageSupport.WaitCountedAsync(observer, Resources.MessageCountChannel, stored - 1, 1);
                var mark = recorder.Mark();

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

                var countCall = await recorder.WaitFor(PNOperationType.PNMessageCountsOperation, RecordTimeout, mark);
                Assertions.RecordedOk(countCall, "message_counts_synchronous count");
                var printed = await Wait.Eventually(
                    () => Task.FromResult(Log.Entries
                        .Select(entry => entry.Message)
                        .FirstOrDefault(message => Regex.IsMatch(message, "\"" + Resources.MessageCountChannel + "\":\\d+"))),
                    line => line != null,
                    "message_counts_synchronous count line");
                var match = Regex.Match(printed, "\"" + Resources.MessageCountChannel + "\":(\\d+)");
                Assert.That(match.Success && long.Parse(match.Groups[1].Value) >= 1, Is.True,
                    "the printed count of the channel is below the stored message");
                Assertions.NoErrorLogged(Log);
            }
        }

        [UnityTest]
        public IEnumerator MessageCountsMultipleChannels() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var observer = DocsClients.Observer(Role.Open);
                var first = await StorageSupport.PublishStoredAsync(observer, Resources.MessageCountChannel, "message_counts_multiple_channels");
                var second = await StorageSupport.PublishStoredAsync(observer, Resources.MessageCountChannel2, "message_counts_multiple_channels");
                await StorageSupport.WaitCountedAsync(observer, Resources.MessageCountChannel, first - 1, 1);
                await StorageSupport.WaitCountedAsync(observer, Resources.MessageCountChannel2, second - 1, 1);
                var mark = recorder.Mark();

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

                var countCall = await recorder.WaitFor(PNOperationType.PNMessageCountsOperation, RecordTimeout, mark);
                Assertions.RecordedOk(countCall, "message_counts_multiple_channels count");
                Assertions.NoError(msgCountResponse.Status, "message_counts_multiple_channels count");
                Assert.That(msgCountResponse.Result.Channels.TryGetValue(Resources.MessageCountChannel, out var firstCount)
                    && firstCount >= 1, Is.True, "the count of the first channel is below the stored message");
                Assert.That(msgCountResponse.Result.Channels.TryGetValue(Resources.MessageCountChannel2, out var secondCount)
                    && secondCount >= 1, Is.True, "the count of the second channel is below the stored message");
            }
        }
    }
}
