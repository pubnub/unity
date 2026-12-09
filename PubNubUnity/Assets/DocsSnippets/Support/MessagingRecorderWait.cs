using System;
using System.Linq;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// The match overload of RecordingHttpClientService.WaitFor, for the messaging tests that pick one call out of several
    /// of the same operation, such as the subscribe of a named channel and the subscribe of a channel group set.
    /// </summary>
    public static class MessagingRecorderWait {
        /// <summary>
        /// Completes with the first call of the operation, at or after sinceMark, that the match accepts. Polls the record
        /// one frame at a time on the main thread, and throws TimeoutException when no call matches in time.
        /// </summary>
        public static async Task<RecordedCall> WaitFor(
            this RecordingHttpClientService recorder,
            PNOperationType operation,
            TimeSpan timeout,
            int sinceMark,
            Func<RecordedCall, bool> match) {
            var deadline = DateTime.UtcNow + timeout;
            while (true) {
                var found = recorder.Calls.FirstOrDefault(call => call.Index >= sinceMark && call.Operation == operation && match(call));
                if (found != null) {
                    return found;
                }

                if (DateTime.UtcNow >= deadline) {
                    throw new TimeoutException(
                        "No " + operation + " call matched within " + timeout + " since call " + sinceMark + ".");
                }

                await Task.Delay(TimeSpan.FromMilliseconds(100));
            }
        }
    }
}
