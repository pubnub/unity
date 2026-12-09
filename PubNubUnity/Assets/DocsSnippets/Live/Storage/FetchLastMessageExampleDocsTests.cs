using System;
using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.Storage {
    /// <summary>
    /// Live test of the whole-file fetch_history_basic_usage sample (Samples/Storage/FetchLastMessageExample.cs). The test
    /// puts the sample on a GameObject with a PNManagerBehaviour that holds the live open keys, waits for the sample to log
    /// the newest message of the channel, and checks that the logged timetoken is the one the test stored.
    /// </summary>
    public class FetchLastMessageExampleDocsTests : DocsSnippetTest {
        [UnityTest]
        public IEnumerator FetchHistoryBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var keys = Env.KeysOf(Role.Open);
                var observer = DocsClients.Observer(Role.Open);
                var stored = await StorageSupport.PublishStoredAsync(observer, Resources.MyChannel, "fetch_history_basic_usage");
                await StorageSupport.WaitStoredAsync(observer, Resources.MyChannel, stored);

                var asset = UnityEngine.ScriptableObject.CreateInstance<PNConfigAsset>();
                asset.PublishKey = keys.PublishKey;
                asset.SubscribeKey = keys.SubscribeKey;
                var host = new UnityEngine.GameObject("fetch_history_basic_usage test");
                Cleanup.AfterTest("destroy the fetch_history_basic_usage test objects", () => {
                    UnityEngine.Object.Destroy(host);
                    UnityEngine.Object.Destroy(asset);
                    return Task.CompletedTask;
                });

                // The manager holds the live keys. The sample reads its client from the manager in Start.
                var manager = host.AddComponent<PNManagerBehaviour>();
                manager.pnConfiguration = asset;
                DocsClients.Track(manager.Initialize("docs-snippets-fetch-history"));

                // The sample's Start runs on the next frame, so the manager is set before the first frame.
                var sample = host.AddComponent<FetchLastMessageExample>();
                SetSerializedField(sample, "pubnubManager", manager);

                // The sample logs the newest message of its channel, so the logged timetoken is the one stored above.
                await Wait.Eventually(
                    () => Task.FromResult(Log.Contains("Timetoken: " + stored)),
                    logged => logged,
                    "fetch_history_basic_usage logged the stored message",
                    TimeSpan.FromSeconds(30));
                Assertions.NoErrorLogged(Log);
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
