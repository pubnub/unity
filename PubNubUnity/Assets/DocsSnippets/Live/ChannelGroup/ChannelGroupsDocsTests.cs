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

namespace PubnubApi.Unity.DocsSnippets.Live.ChannelGroup {
    /// <summary>
    /// Live tests of the channel group docs samples (Assets/Snippets/ChannelGroup/ChannelGroupsSample.cs). The text between
    /// a start marker and its end marker is the published sample. The arrangement is above it and the assertions below it.
    /// The static pubnub field is the recording client of the open keyset, assigned in SetUp, so the samples that use the
    /// shared client send their requests with the live keys.
    /// </summary>
    public class ChannelGroupsDocsTests : DocsSnippetTest {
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
                //Create configuration
                PNConfiguration pnConfiguration = new PNConfiguration(new UserId("myUniqueUserId"))
                {
                    SubscribeKey = "demo",
                    PublishKey = "demo"
                };
                //Create a new PubNub instance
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
                Assert.That(pnConfiguration.UserId.ToString(), Is.EqualTo("myUniqueUserId"),
                    "the documented user id is not myUniqueUserId");
                DocsClients.Track(pubnub);

                // The same user id on the live open keyset. Only the keys differ from the documented client.
                var live = DocsClients.Recording(Role.Open, pnConfiguration.UserId.ToString());
                var time = await live.Time().ExecuteAsync();
                Assertions.NoError(time.Status, "time with the live open keys");
                Assertions.Timetoken(time.Result.Timetoken, "time with the live open keys");
            }
        }

        [UnityTest]
        public IEnumerator List() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var reader = DocsClients.Observer(Role.Open);
                await ChannelGroupSupport.CreateGroupAsync(Resources.Cg1, Resources.Ch1, Resources.Ch2);

                // snippet.list
                PNResult<PNChannelGroupsAllChannelsResult> cgListChResponse = await pubnub.ListChannelsForChannelGroup()
                    .ChannelGroup("cg1")
                    .ExecuteAsync();
                // snippet.end

                Assertions.NoError(cgListChResponse.Status, "list channel group cg1");
                Assert.That(cgListChResponse.Result.Channels, Is.EquivalentTo(new[] { Resources.Ch1, Resources.Ch2 }),
                    "list did not return the channels that were added to cg1");
                Assert.That(await ChannelGroupSupport.ChannelsOfGroupAsync(reader, Resources.Cg1),
                    Is.EquivalentTo(new[] { Resources.Ch1, Resources.Ch2 }),
                    "the channel group cg1 changed while the sample listed it");
            }
        }

        [UnityTest]
        public IEnumerator Remove() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var reader = DocsClients.Observer(Role.Open);
                await ChannelGroupSupport.CreateGroupAsync(Resources.Family, Resources.Son, Resources.Daughter);
                var mark = recorder.Mark();

                // snippet.remove
                PNResult<PNChannelGroupsRemoveChannelResult> rmChFromCgResponse = await pubnub.RemoveChannelsFromChannelGroup()
                    .ChannelGroup("family")
                    .Channels(new string[] {
                        "son"
                    })
                    .ExecuteAsync();
                // snippet.end

                var removeCall = await recorder.WaitFor(PNOperationType.PNRemoveChannelsFromGroupOperation, RecordTimeout, mark);
                Assertions.RecordedOk(removeCall, "remove channel son from family");
                Assertions.NoError(rmChFromCgResponse.Status, "remove channel son from family");
                var channels = await Wait.Eventually(
                    () => ChannelGroupSupport.ChannelsOfGroupAsync(reader, Resources.Family),
                    listed => !listed.Contains(Resources.Son),
                    "remove the channel son from family");
                Assert.That(channels, Is.EquivalentTo(new[] { Resources.Daughter }),
                    "remove left a channel in family that the sample did not remove, or removed the wrong channel");
            }
        }

        [UnityTest]
        public IEnumerator Delete() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var reader = DocsClients.Observer(Role.Open);
                await ChannelGroupSupport.CreateGroupAsync(Resources.Family, Resources.Son);
                var mark = recorder.Mark();

                // snippet.delete
                PNResult<PNChannelGroupsDeleteGroupResult> delCgResponse = await pubnub.DeleteChannelGroup()
                    .ChannelGroup("family")
                    .ExecuteAsync();
                // snippet.end

                var deleteCall = await recorder.WaitFor(PNOperationType.PNRemoveGroupOperation, RecordTimeout, mark);
                Assertions.RecordedOk(deleteCall, "delete channel group family");
                Assertions.NoError(delCgResponse.Status, "delete channel group family");
                var channels = await Wait.Eventually(
                    () => ChannelGroupSupport.ChannelsOfGroupAsync(reader, Resources.Family),
                    listed => listed.Length == 0,
                    "delete channel group family");
                Assert.That(channels, Is.Empty, "the channel group family still lists channels after the delete");
            }
        }
    }
}
