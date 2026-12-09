using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Wraps the HTTP service that Pubnub builds by default and records every request with its outcome.
    /// Responses and exceptions pass through unchanged. Unity's NewUnityPubnub accepts it as the custom transport.
    /// </summary>
    public sealed class RecordingHttpClientService : IHttpClientService {
        private readonly object gate = new object();
        private readonly IHttpClientService inner;
        private readonly List<RecordedCall> calls = new List<RecordedCall>();

        /// <summary>Builds the inner service exactly as Pubnub does by default (PubnubApi/Pubnub.cs, the transport argument).</summary>
        public RecordingHttpClientService(PNConfiguration config) {
            inner = new HttpClientService(proxy: config.Proxy, enableHttp2: config.EnableHttp2);
        }

        /// <summary>Snapshot of every recorded call, oldest first.</summary>
        public IReadOnlyList<RecordedCall> Calls {
            get {
                lock (gate) {
                    return calls.ToList();
                }
            }
        }

        /// <summary>Number of calls recorded so far. Pass it as sinceMark to WaitFor to ignore earlier calls.</summary>
        public int Mark() {
            lock (gate) {
                return calls.Count;
            }
        }

        /// <summary>
        /// Completes with the first call of the operation, at or after sinceMark, that the match accepts. Calls already recorded
        /// count. Polls the record on the main thread, one frame at a time, and throws TimeoutException with the calls seen
        /// since sinceMark. Pass a match when a test tells two calls of one operation apart, such as two subscribes.
        /// </summary>
        public async Task<RecordedCall> WaitFor(
            PNOperationType operation,
            TimeSpan timeout,
            int sinceMark = 0,
            Func<RecordedCall, bool> match = null) {
            var clock = Stopwatch.StartNew();
            while (true) {
                var found = Calls.FirstOrDefault(call => call.Index >= sinceMark && call.Operation == operation
                    && (match == null || match(call)));
                if (found != null) {
                    return found;
                }

                if (clock.Elapsed >= timeout) {
                    throw new TimeoutException(Redact.Text(TimeoutMessage(operation, timeout, sinceMark)));
                }

                await Task.Delay(TimeSpan.FromMilliseconds(100));
            }
        }

        public Task<TransportResponse> DeleteRequest(TransportRequest transportRequest) {
            return RecordAsync(transportRequest, "DELETE", inner.DeleteRequest);
        }

        public Task<TransportResponse> GetRequest(TransportRequest transportRequest) {
            return RecordAsync(transportRequest, "GET", inner.GetRequest);
        }

        public Task<TransportResponse> PostRequest(TransportRequest transportRequest) {
            return RecordAsync(transportRequest, "POST", inner.PostRequest);
        }

        public Task<TransportResponse> PatchRequest(TransportRequest transportRequest) {
            return RecordAsync(transportRequest, "PATCH", inner.PatchRequest);
        }

        public Task<TransportResponse> PutRequest(TransportRequest transportRequest) {
            return RecordAsync(transportRequest, "PUT", inner.PutRequest);
        }

        public void SetLogger(PubnubLogModule logger) {
            inner.SetLogger(logger);
        }

        private async Task<TransportResponse> RecordAsync(
            TransportRequest request,
            string verb,
            Func<TransportRequest, Task<TransportResponse>> send) {
            TransportResponse response;
            try {
                response = await send(request);
            } catch (Exception ex) {
                Record(request, verb, 0, Redact.Text(ex.Message), false, false);
                throw;
            }

            Record(
                request,
                verb,
                response.StatusCode,
                response.Error == null ? null : Redact.Text(response.Error.Message),
                response.IsTimeOut,
                response.IsCancelled);
            return response;
        }

        private void Record(TransportRequest request, string verb, int statusCode, string error, bool timedOut, bool cancelled) {
            lock (gate) {
                var method = string.IsNullOrEmpty(request.RequestType) ? verb : request.RequestType;
                calls.Add(new RecordedCall(
                    calls.Count,
                    request.OperationType,
                    method,
                    PathOf(request.RequestUrl),
                    statusCode,
                    error,
                    timedOut,
                    cancelled,
                    DateTimeOffset.UtcNow));
            }
        }

        private string TimeoutMessage(PNOperationType operation, TimeSpan timeout, int sinceMark) {
            var text = "timed out after " + timeout.TotalSeconds.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture)
                + " s waiting for " + operation + ".";
            var since = Calls.Where(call => call.Index >= sinceMark).ToList();
            if (since.Count == 0) {
                return text + " No calls were recorded since call " + sinceMark + ".";
            }

            var lines = since.Select(call => "  " + call.Operation + " " + call.Method + " " + call.Path + " status " + call.StatusCode);
            return text + " Calls since call " + sinceMark + ":\n" + string.Join("\n", lines);
        }

        private static string PathOf(string url) {
            if (string.IsNullOrEmpty(url)) {
                return string.Empty;
            }

            string path;
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri)) {
                path = uri.AbsolutePath;
            } else {
                var cut = url.IndexOf('?');
                path = cut >= 0 ? url.Substring(0, cut) : url;
            }

            return Redact.Text(path);
        }
    }
}
