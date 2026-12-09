using System;
using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.Entities {
    /// <summary>
    /// Live test of the whole-file get_all_uuid_metadata sample (Samples/Entities/GetAllUuidMetadataExample.cs). The test puts
    /// the sample on a GameObject with a PNManagerBehaviour that holds the live open keys, waits for the sample to log the
    /// user it reads, and checks the console for errors.
    /// </summary>
    public class GetAllUuidMetadataExampleDocsTests : DocsSnippetTest {
        [UnityTest]
        public IEnumerator GetAllUuidMetadataBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var keys = Env.KeysOf(Role.Open);
                var admin = DocsClients.Observer(Role.Open);
                await AppContextSupport.SeedUuidAsync(admin, Resources.DefaultUser, "Default user");

                var asset = UnityEngine.ScriptableObject.CreateInstance<PNConfigAsset>();
                asset.PublishKey = keys.PublishKey;
                asset.SubscribeKey = keys.SubscribeKey;
                var host = new UnityEngine.GameObject("get_all_uuid_metadata test");
                Cleanup.AfterTest("destroy the get_all_uuid_metadata test objects", () => {
                    UnityEngine.Object.Destroy(host);
                    UnityEngine.Object.Destroy(asset);
                    return Task.CompletedTask;
                });

                // The manager holds the live keys. The sample reads its client from the manager in Start.
                var manager = host.AddComponent<PNManagerBehaviour>();
                manager.pnConfiguration = asset;
                DocsClients.Track(manager.Initialize("docs-snippets-get-all-uuid-metadata"));

                // The sample's Start runs on the next frame, so the manager is set before the first frame.
                var sample = host.AddComponent<GetAllUuidMetadataExample>();
                SetSerializedField(sample, "pubnubManager", manager);

                // The keyset can hold more users than one page lists, so the test checks that the sample listed users, not one.
                var fetched = await Wait.Eventually(
                    () => Task.FromResult(Log.Contains("Successfully fetched UUID metadata:")),
                    found => found,
                    "get_all_uuid_metadata logged its success line",
                    TimeSpan.FromSeconds(30));
                Assert.That(fetched, Is.True, "get_all_uuid_metadata did not log its success line");
                Assert.That(Log.Contains("UUID: "), Is.True, "get_all_uuid_metadata listed no user");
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
