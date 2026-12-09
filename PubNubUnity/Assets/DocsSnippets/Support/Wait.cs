using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Polling waits for the live tests. A probe returns a value, and an accept predicate decides whether that value is the
    /// expected one. The waits never take NUnit assertions as their check. The test asserts on the returned value afterwards.
    /// Every timeout names the wait and says what the last try saw. Waits yield to the frame loop, they never block it.
    /// </summary>
    public static class Wait {
        private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan DefaultInterval = TimeSpan.FromMilliseconds(500);

        /// <summary>
        /// Calls the probe until accept returns true for its value, then returns that value. A probe that throws counts as a
        /// failed try. Default timeout 15 s, interval 500 ms.
        /// </summary>
        /// <param name="probe">The read to repeat.</param>
        /// <param name="accept">Returns true for the expected value.</param>
        /// <param name="label">Names the wait in the timeout message.</param>
        /// <param name="timeout">Longest total wait.</param>
        /// <param name="interval">Pause between tries.</param>
        /// <exception cref="TimeoutException">No try was accepted before the timeout.</exception>
        public static async Task<T> Eventually<T>(
            Func<Task<T>> probe,
            Func<T, bool> accept,
            string label,
            TimeSpan? timeout = null,
            TimeSpan? interval = null) {
            var limit = timeout ?? DefaultTimeout;
            var pause = interval ?? DefaultInterval;
            var clock = Stopwatch.StartNew();
            string lastDetail = "no try completed";

            while (true) {
                try {
                    var value = await probe();
                    if (accept(value)) {
                        return value;
                    }

                    lastDetail = "last value: " + Describe(value);
                } catch (Exception ex) {
                    lastDetail = "last probe error: " + ex.Message;
                }

                if (clock.Elapsed >= limit) {
                    var message = new StringBuilder();
                    message.Append("eventually (").Append(label).Append(") timed out after ")
                        .Append(limit.TotalSeconds.ToString("0.#", CultureInfo.InvariantCulture)).Append(" s. ")
                        .Append(lastDetail);
                    throw new TimeoutException(Redact.Text(message.ToString()));
                }

                await Task.Delay(pause);
            }
        }

        private static string Describe<T>(T value) {
            if (value == null) {
                return "null";
            }

            if (value is string text) {
                return text;
            }

            if (value is IEnumerable items) {
                var parts = new StringBuilder("[");
                foreach (var item in items) {
                    if (parts.Length > 1) {
                        parts.Append(", ");
                    }

                    parts.Append(item);
                }

                return parts.Append(']').ToString();
            }

            return value.ToString();
        }
    }
}
