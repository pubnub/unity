using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.ChannelGroup {
    /// <summary>
    /// Live test of the whole-file add_to_group sample (Samples/ChannelGroup/AddChannelsToGroupExample.cs). The test puts the
    /// sample on a GameObject with a PNManagerBehaviour that holds the live open keys, waits for the sample to log its
    /// result, and checks the group with a separate client.
    /// </summary>
    public class AddChannelsToGroupExampleDocsTests : DocsSnippetTest {
        [UnityTest]
        public IEnumerator AddToGroup() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var keys = Env.KeysOf(Role.Open);
                var reader = DocsClients.Observer(Role.Open);
                ChannelGroupSupport.DeleteGroupAfterTest(Resources.Cg1, reader);

                var asset = UnityEngine.ScriptableObject.CreateInstance<PNConfigAsset>();
                asset.PublishKey = keys.PublishKey;
                asset.SubscribeKey = keys.SubscribeKey;
                var host = new UnityEngine.GameObject("add_to_group test");
                Cleanup.AfterTest("destroy the add_to_group test objects", () => {
                    UnityEngine.Object.Destroy(host);
                    UnityEngine.Object.Destroy(asset);
                    return Task.CompletedTask;
                });

                // The manager holds the live keys. The sample reads its client from the manager in Start.
                var manager = host.AddComponent<PNManagerBehaviour>();
                manager.pnConfiguration = asset;
                DocsClients.Track(manager.Initialize("docs-snippets-add-to-group"));

                // The sample's Start runs on the next frame, so the manager is set before the first frame.
                var sample = host.AddComponent<AddChannelsToGroupExample>();
                SetSerializedField(sample, "pubnubManager", manager);

                await Wait.Eventually(
                    () => Task.FromResult(Log.Contains("Successfully added channels to group " + Resources.Cg1)),
                    logged => logged,
                    "add_to_group logged its success line",
                    TimeSpan.FromSeconds(30));
                Assertions.NoErrorLogged(Log);

                var channels = await Wait.Eventually(
                    () => ChannelGroupSupport.ChannelsOfGroupAsync(reader, Resources.Cg1),
                    listed => listed.Contains(Resources.Ch1) && listed.Contains(Resources.Ch2) && listed.Contains(Resources.Ch3),
                    "add_to_group channels of cg1",
                    TimeSpan.FromSeconds(30));
                Assert.That(channels, Is.EquivalentTo(new[] { Resources.Ch1, Resources.Ch2, Resources.Ch3 }),
                    "add_to_group left channels in the group that the sample did not add");
            }
        }

        private static void SetSerializedField(object target, string name, object value) {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field == null) {
                throw new InvalidOperationException("the sample has no field named " + name);
            }

            field.SetValue(target, value);
        }
    }
}
