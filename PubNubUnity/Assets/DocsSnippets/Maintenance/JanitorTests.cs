using System.Collections;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Maintenance {
    /// <summary>
    /// Runs the janitor alone. The Janitor category selects these tests, so the janitor command runs no sample.
    /// </summary>
    public class JanitorTests {
        [UnityTest, Category("Janitor")]
        public IEnumerator CleansTheListedChannelGroups() {
            // Throws, naming the missing variables, when the open keyset is not configured. A skipped role would pass silently.
            Env.KeysOf(Role.Open);
            yield return Janitor.RunAsync(new[] { Role.Open, Role.Pam, Role.DataSync }).AsCoroutine();
        }
    }
}
