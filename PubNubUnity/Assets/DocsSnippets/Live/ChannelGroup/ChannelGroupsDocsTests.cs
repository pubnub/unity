// snippet.using
using PubnubApi;
using PubnubApi.Unity;

// snippet.end
using System.Collections;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.ChannelGroup {
    /// <summary>
    /// Live tests of the channel group docs samples (ChannelGroup/ChannelGroupsSample.cs). The live test keeps the Unity client
    /// setup of the samples. The list, remove and delete samples are compiled only, because the C# SDK docs tests run them
    /// against the live service.
    /// </summary>
    public class ChannelGroupsDocsTests : DocsSnippetTest {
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

        private async Task List(Pubnub pubnub) {
                // snippet.list
                PNResult<PNChannelGroupsAllChannelsResult> cgListChResponse = await pubnub.ListChannelsForChannelGroup()
                    .ChannelGroup("cg1")
                    .ExecuteAsync();
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task Remove(Pubnub pubnub) {
                // snippet.remove
                PNResult<PNChannelGroupsRemoveChannelResult> rmChFromCgResponse = await pubnub.RemoveChannelsFromChannelGroup()
                    .ChannelGroup("family")
                    .Channels(new string[] {
                        "son"
                    })
                    .ExecuteAsync();
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task Delete(Pubnub pubnub) {
                // snippet.delete
                PNResult<PNChannelGroupsDeleteGroupResult> delCgResponse = await pubnub.DeleteChannelGroup()
                    .ChannelGroup("family")
                    .ExecuteAsync();
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }
    }
}
