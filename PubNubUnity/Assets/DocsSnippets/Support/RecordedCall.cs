using System;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>One HTTP request made by a client built by DocsClients, with its outcome.</summary>
    public sealed class RecordedCall {
        /// <summary>Creates the record of one request.</summary>
        /// <param name="path">The request path without scheme, host and query, passed through Redact.Text.</param>
        /// <param name="error">The redacted transport error message, or null.</param>
        public RecordedCall(
            int index,
            PNOperationType operation,
            string method,
            string path,
            int statusCode,
            string error,
            bool timedOut,
            bool cancelled,
            DateTimeOffset at) {
            Index = index;
            Operation = operation;
            Method = method;
            Path = path;
            StatusCode = statusCode;
            Error = error;
            TimedOut = timedOut;
            Cancelled = cancelled;
            At = at;
        }

        /// <summary>The position of the request in the recorder.</summary>
        public int Index { get; }

        /// <summary>The operation that sent the request.</summary>
        public PNOperationType Operation { get; }

        /// <summary>The HTTP method.</summary>
        public string Method { get; }

        /// <summary>The request path without scheme, host and query, passed through Redact.Text.</summary>
        public string Path { get; }

        /// <summary>The HTTP status code, or 0 when no response arrived.</summary>
        public int StatusCode { get; }

        /// <summary>The redacted transport error message, or null.</summary>
        public string Error { get; }

        /// <summary>True when the request timed out.</summary>
        public bool TimedOut { get; }

        /// <summary>True when the request was cancelled.</summary>
        public bool Cancelled { get; }

        /// <summary>When the request completed.</summary>
        public DateTimeOffset At { get; }
    }
}
