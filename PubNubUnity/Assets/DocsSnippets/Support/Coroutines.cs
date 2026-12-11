using System.Collections;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>Lets a [UnityTest] wait for an async task, one frame at a time, on the main thread.</summary>
    public static class Coroutines {
        /// <summary>Yields one frame per poll until the task completes, then rethrows its exception if it failed.</summary>
        public static IEnumerator AsCoroutine(this Task task) {
            while (!task.IsCompleted) {
                yield return null;
            }

            task.GetAwaiter().GetResult();
        }
    }
}
