using System;
using System.IO;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Retries for setup and cleanup calls, where a transient failure is not what the test checks.
    /// Never use it for sample code, for a call whose failure the test asserts, or for a non-idempotent create.
    /// Each retry prints one line. The helper never throws for an error status.
    /// </summary>
    public static class Retry {
        private const int DefaultAttempts = 3;
        private static readonly TimeSpan DefaultBackoff = TimeSpan.FromMilliseconds(500);

        /// <summary>
        /// Calls until the result is not transient, or until the attempts run out, and returns the last result.
        /// A transient exception is retried too. A non-transient exception propagates.
        /// </summary>
        /// <param name="call">The call to repeat.</param>
        /// <param name="label">Names the call in the retry lines.</param>
        /// <param name="attempts">Total tries, default 3.</param>
        public static async Task<PNResult<T>> Transient<T>(
            Func<Task<PNResult<T>>> call,
            string label,
            int attempts = DefaultAttempts) {
            if (attempts < 1) {
                throw new ArgumentOutOfRangeException(nameof(attempts), "attempts must be at least 1");
            }

            for (var attempt = 1; ; attempt++) {
                PNResult<T> result;
                try {
                    result = await call();
                } catch (Exception ex) when (IsTransient(ex) && attempt < attempts) {
                    Progress(label, attempt, attempts, "exception " + ex.GetType().Name);
                    await Task.Delay(BackoffFor(attempt));
                    continue;
                }

                if (IsTransient(result.Status) && attempt < attempts) {
                    Progress(label, attempt, attempts, result.Status.Category + " " + result.Status.StatusCode);
                    await Task.Delay(BackoffFor(attempt));
                    continue;
                }

                return result;
            }
        }

        /// <summary>True only for HTTP 429 or 5xx, or a status 0 network, timeout or unknown error. Never true for a 4xx or a success.</summary>
        public static bool IsTransient(PNStatus status) {
            if (status == null || !status.Error) {
                return false;
            }

            if (status.StatusCode == 429 || (status.StatusCode >= 500 && status.StatusCode <= 599)) {
                return true;
            }

            return status.StatusCode == 0
                && (status.Category == PNStatusCategory.PNNetworkIssuesCategory
                    || status.Category == PNStatusCategory.PNTimeoutCategory
                    || status.Category == PNStatusCategory.PNUnknownCategory);
        }

        /// <summary>True for an HTTP, I/O, socket or timeout exception, also when one of them is an inner exception.</summary>
        public static bool IsTransient(Exception ex) {
            for (var current = ex; current != null; current = current.InnerException) {
                if (current is HttpRequestException || current is IOException || current is SocketException || current is TimeoutException) {
                    return true;
                }
            }

            return false;
        }

        private static TimeSpan BackoffFor(int attempt) {
            return TimeSpan.FromTicks(DefaultBackoff.Ticks * (1L << (attempt - 1)));
        }

        private static void Progress(string label, int attempt, int attempts, string after) {
            UnityEngine.Debug.Log(Redact.Text("retryTransient: " + label + ": attempt " + attempt + " of " + attempts + " after " + after));
        }
    }
}
