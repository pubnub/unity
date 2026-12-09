using System;
using System.Collections;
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
                var admin = DocsClients.Observer(Role.Open);
                await AppContextSupport.SeedUuidAsync(admin, Resources.DefaultUser, "Default user");

                // The manager holds the live keys. The sample reads its client from the manager in Start.
                var host = SampleHost.Create("get_all_uuid_metadata test").WithKeys(Role.Open, "docs-snippets-get-all-uuid-metadata");

                // The sample's Start runs on the next frame, so the manager is set before the first frame.
                var sample = host.AddSample<GetAllUuidMetadataExample>();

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
    }
}
