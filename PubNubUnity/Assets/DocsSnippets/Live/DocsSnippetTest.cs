using System;
using System.Collections;
using System.Threading.Tasks;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live {
    /// <summary>
    /// Base class of the live docs snippet test classes. Its setup waits for the live run check, and its teardown cleans up
    /// after every test. Each teardown step has its own try block, so one failure never skips the next.
    /// </summary>
    public abstract class DocsSnippetTest {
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

        private static async Task TearDownAsync() {
            try {
                Log?.Dispose();
            } catch (Exception ex) {
                NoteFailure("could not release the console capture", ex);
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
