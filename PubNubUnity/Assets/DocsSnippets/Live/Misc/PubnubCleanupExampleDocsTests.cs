using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.Misc {
    /// <summary>
    /// Live test of the whole-file cleanup sample (Samples/Misc/PubnubCleanupExample.cs). The sample cleans up when the
    /// application quits, so the test puts it on a GameObject and calls its OnApplicationQuit method through reflection. The
    /// call runs Pubnub.CleanUp, which unsubscribes every instance that is still alive, and the test checks the two lines the
    /// sample logs.
    /// </summary>
    public class PubnubCleanupExampleDocsTests : DocsSnippetTest {
        [UnityTest]
        public IEnumerator CleanupBasicUsage() {
            yield return RunAsync().AsCoroutine();

            Task RunAsync() {
                var host = new UnityEngine.GameObject("cleanup_basic_usage test");
                Cleanup.AfterTest("destroy the cleanup_basic_usage test object", () => {
                    UnityEngine.Object.Destroy(host);
                    return Task.CompletedTask;
                });

                var sample = host.AddComponent<PubnubCleanupExample>();
                var onApplicationQuit = typeof(PubnubCleanupExample).GetMethod(
                    "OnApplicationQuit",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                Assert.That(onApplicationQuit, Is.Not.Null, "the sample has no OnApplicationQuit method");
                onApplicationQuit.Invoke(sample, null);

                Assert.That(Log.Contains("Cleaning up PubNub resources..."), Is.True,
                    "cleanup_basic_usage did not log its first line");
                Assert.That(Log.Contains("Cleanup complete."), Is.True,
                    "cleanup_basic_usage did not log its completion line");
                return Task.CompletedTask;
            }
        }
    }
}
