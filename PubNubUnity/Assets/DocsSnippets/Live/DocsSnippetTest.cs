using System;
using System.Collections;
using System.Threading.Tasks;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live {
    /// <summary>
    /// Base class of the live docs snippet test classes. Its setup waits for the live run check, and its teardown leaves the
    /// channels of every client, runs the cleanups and destroys the clients. Each teardown step has its own try block, so one
    /// failure never skips the next.
    /// </summary>
    public abstract class DocsSnippetTest {
        /// <summary>
        /// Pause after the clients unsubscribe, so the service has sent the leave of each user before the next test looks at
        /// presence.
        /// </summary>
        private static readonly TimeSpan LeaveSettle = TimeSpan.FromSeconds(1);

        /// <summary>The console entries of the current test, for the checks of the sample's output.</summary>
        protected LogCapture Log;

        [UnitySetUp]
        public IEnumerator DocsSnippetSetUp() {
            Log = LogCapture.Start();
            yield return LiveRun.Ready.AsCoroutine();
        }

        [UnityTearDown]
        public IEnumerator DocsSnippetTearDown() {
            yield return TearDownAsync().AsCoroutine();
        }

        private async Task TearDownAsync() {
            try {
                Log?.Dispose();
            } catch (Exception ex) {
                NoteFailure("could not release the console capture", ex);
            }

            try {
                DocsClients.UnsubscribeAll();
                await Task.Delay(LeaveSettle);
            } catch (Exception ex) {
                NoteFailure("leaving the channels failed", ex);
            }

            try {
                await Cleanup.RunAllAsync();
            } catch (Exception ex) {
                NoteFailure("the cleanups failed", ex);
            }

            try {
                DocsClients.DestroyAll();
            } catch (Exception ex) {
                NoteFailure("destroying the clients failed", ex);
            }
        }

        private static void NoteFailure(string what, Exception ex) {
            UnityEngine.Debug.Log("docs snippets teardown: " + what + ": " + Redact.Text(ex.Message));
        }
    }
}
