using System.Threading.Tasks;
using PubnubApi.Unity.DocsSnippets.Maintenance;
using PubnubApi.Unity.DocsSnippets.Support;

namespace PubnubApi.Unity.DocsSnippets.Live {
    /// <summary>
    /// The check and the janitor pass that run once before the first live test of an editor session. Unity has no one-time
    /// setup that can yield, so the first test starts this task and every test waits for it.
    /// </summary>
    public static class LiveRun {
        private static readonly object gate = new object();
        private static Task ready;

        /// <summary>Completes after the keys are checked and the janitor has run (unless LIVE_JANITOR is off).</summary>
        public static Task Ready {
            get {
                lock (gate) {
                    if (ready == null) {
                        ready = PrepareAsync();
                    }

                    return ready;
                }
            }
        }

        private static async Task PrepareAsync() {
            UnityEngine.Debug.Log(Env.RoleReport());
            // Throws, naming the missing variables, when the open keyset is not configured.
            Env.KeysOf(Role.Open);
            if (Env.Switch("LIVE_JANITOR", true)) {
                await Janitor.RunAsync(new[] { Role.Open, Role.Pam, Role.DataSync });
            }
        }
    }
}
