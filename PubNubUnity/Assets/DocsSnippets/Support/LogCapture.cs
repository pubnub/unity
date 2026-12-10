using System;
using System.Collections.Generic;
using System.Linq;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Captures the Unity console while a sample runs, the Unity counterpart of the C# ConsoleCapture. Only one capture
    /// can be active. Dispose removes it. It listens on Application.logMessageReceivedThreaded, so it sees every entry.
    /// </summary>
    public sealed class LogCapture : IDisposable {
        private static readonly object activeGate = new object();
        private static LogCapture active;

        private readonly object gate = new object();
        private readonly List<LogEntry> entries = new List<LogEntry>();
        private bool subscribed = true;

        private LogCapture() {
            UnityEngine.Application.logMessageReceivedThreaded += OnLog;
        }

        /// <summary>Starts capturing. Throws when another capture is still active.</summary>
        public static LogCapture Start() {
            lock (activeGate) {
                if (active != null) {
                    throw new InvalidOperationException("a log capture is already active");
                }

                active = new LogCapture();
                return active;
            }
        }

        /// <summary>Every entry written so far, oldest first.</summary>
        public IReadOnlyList<LogEntry> Entries {
            get {
                lock (gate) {
                    return entries.ToList();
                }
            }
        }

        /// <summary>True when a captured message contains the text.</summary>
        public bool Contains(string text) {
            lock (gate) {
                return entries.Any(entry => entry.Message.Contains(text));
            }
        }

        /// <summary>Removes the listener. Safe to call more than once.</summary>
        public void Dispose() {
            lock (activeGate) {
                if (subscribed) {
                    subscribed = false;
                    UnityEngine.Application.logMessageReceivedThreaded -= OnLog;
                }

                ReleaseActive(this);
            }
        }

        /// <summary>Clears the active capture when it is the given one. The caller holds <c>activeGate</c>.</summary>
        private static void ReleaseActive(LogCapture capture) {
            if (ReferenceEquals(active, capture)) {
                active = null;
            }
        }

        private void OnLog(string condition, string stackTrace, UnityEngine.LogType type) {
            lock (gate) {
                entries.Add(new LogEntry(condition, type));
            }
        }
    }

    /// <summary>One console entry: its message and its Unity log type.</summary>
    public sealed class LogEntry {
        /// <summary>Creates the entry of one console message.</summary>
        public LogEntry(string message, UnityEngine.LogType type) {
            Message = message;
            Type = type;
        }

        /// <summary>The message of the entry.</summary>
        public string Message { get; }

        /// <summary>The Unity log type of the entry.</summary>
        public UnityEngine.LogType Type { get; }
    }
}
