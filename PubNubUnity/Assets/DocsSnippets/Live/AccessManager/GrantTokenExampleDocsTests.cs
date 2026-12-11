using System;
using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.AccessManager {
    /// <summary>
    /// Live test of the whole-file grant_token_example sample (Samples/AccessManager/GrantTokenExample.cs). The test puts the
    /// sample on a GameObject with a PNManagerBehaviour that holds the Access Manager keyset with its secret key. The sample
    /// keeps its token and does not print it, so the test waits for the trace line of the grant request that the sample makes.
    /// The token expires with its 30 second TTL.
    /// </summary>
    public class GrantTokenExampleDocsTests : DocsSnippetTest {
        private static readonly TimeSpan GrantTimeout = TimeSpan.FromSeconds(30);

        [UnityTest]
        public IEnumerator GrantTokenExampleRuns() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var host = SampleHost.Create("grant_token_example test");
                var manager = AccessManagerSupport.AddServerManager(host, Role.Pam, "docs-snippets-grant-token-example");

                var sample = host.Host.AddComponent<GrantTokenExample>();
                SampleHost.SetSerializedField(sample, "pubnubManager", manager);

                // The SDK logs a trace line once the service answers, for a grant that succeeded and for one that was refused. A
                // refused grant also makes the sample log an error, which the check below reports.
                await Wait.Eventually(
                    () => Task.FromResult(Log.Entries.Any(entry =>
                        entry.Message.Contains("GrantTokenOperation request finished with status code"))),
                    answered => answered,
                    "grant_token_example grant answered",
                    timeout: GrantTimeout);

                // The sample logs its error on the main thread after the answer, so the test waits a second before it checks.
                await Task.Delay(TimeSpan.FromSeconds(1));
                Assertions.NoErrorLogged(Log);
            }
        }
    }
}
