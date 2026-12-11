using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Records the events of a client for the messaging docs tests (Publish and Presence samples). The recorder is a plain
    /// SubscribeCallback, so the SDK calls it on its own thread and it stores each event under a lock. Waits complete with
    /// an event recorded before the wait started, or with one that arrives later. The SDK does not replay events to a
    /// listener added after they arrive, so create the watch before the action that produces them.
    /// </summary>
    public sealed class MessagingWatch {
        private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(15);

        private readonly object gate = new object();
        private readonly Pubnub client;
        private readonly string[] channels;
        private readonly string[] channelGroups;
        private readonly List<Observed> observed = new List<Observed>();
        private readonly List<Waiter> waiters = new List<Waiter>();
        private bool stopped;

        private MessagingWatch(Pubnub client, string[] channels, string[] channelGroups) {
            this.client = client;
            this.channels = channels;
            this.channelGroups = channelGroups;
        }

        /// <summary>
        /// Registers a recorder on the client and subscribes it to the channels and channel groups. Completes when a
        /// connected status covers every requested name, and throws when the wait times out.
        /// </summary>
        /// <param name="client">The client that subscribes. Its listeners receive the recorder.</param>
        /// <param name="channels">Channels to subscribe to.</param>
        /// <param name="channelGroups">Channel groups to subscribe to, or null.</param>
        /// <param name="withPresence">Subscribes with presence events too.</param>
        public static async Task<MessagingWatch> Start(
            Pubnub client,
            IEnumerable<string> channels,
            IEnumerable<string> channelGroups = null,
            bool withPresence = false) {
            var names = channels.ToArray();
            var groups = channelGroups?.ToArray() ?? Array.Empty<string>();
            var watch = new MessagingWatch(client, names, groups);
            client.AddListener(new Recorder(watch));

            var connected = watch.NextConnected(names, groups);
            var subscribe = client.Subscribe<object>().Channels(names);
            if (groups.Length > 0) {
                subscribe = subscribe.ChannelGroups(groups);
            }

            if (withPresence) {
                subscribe = subscribe.WithPresence();
            }

            subscribe.Execute();
            await connected;
            return watch;
        }

        /// <summary>
        /// Registers a recorder on the client and subscribes to nothing. The events it records are the ones the client's own
        /// subscriptions produce, so a sample that subscribes by itself is observed through its own subscription.
        /// </summary>
        /// <param name="client">The client whose events are recorded.</param>
        public static MessagingWatch Listen(Pubnub client) {
            var watch = new MessagingWatch(client, Array.Empty<string>(), Array.Empty<string>());
            client.AddListener(new Recorder(watch));
            return watch;
        }

        /// <summary>Completes with a connected, subscription changed or reconnected status that covers the names.</summary>
        public Task<PNStatus> NextConnected(IEnumerable<string> channelNames, IEnumerable<string> groupNames = null) {
            var wantedChannels = channelNames.ToArray();
            var wantedGroups = groupNames?.ToArray() ?? Array.Empty<string>();
            return NextStatus(status => IsConnectedLike(status)
                && Covers(status.AffectedChannels, wantedChannels)
                && Covers(status.AffectedChannelGroups, wantedGroups));
        }

        /// <summary>Completes with the first status, recorded or later, that matches.</summary>
        public Task<PNStatus> NextStatus(Func<PNStatus, bool> match, TimeSpan? timeout = null) {
            return NextAsync<PNStatus>("status", "status", match, timeout ?? DefaultTimeout);
        }

        /// <summary>
        /// Completes with the first message of the payload type, recorded or later, that matches. The SDK delivers a message
        /// as the type its subscription was made with, so pass the type the sample subscribes with.
        /// </summary>
        public Task<PNMessageResult<T>> NextMessage<T>(Func<PNMessageResult<T>, bool> match, TimeSpan? timeout = null) {
            return NextAsync<PNMessageResult<T>>("message", "message", match, timeout ?? DefaultTimeout);
        }

        /// <summary>Completes with the first presence event, recorded or later, that matches.</summary>
        public Task<PNPresenceEventResult> NextPresence(Func<PNPresenceEventResult, bool> match, TimeSpan? timeout = null) {
            return NextAsync<PNPresenceEventResult>("presence", "presence event", match, timeout ?? MessagingSupport.PresenceTimeout);
        }

        /// <summary>Completes with the first signal of the payload type, recorded or later, that matches.</summary>
        public Task<PNSignalResult<T>> NextSignal<T>(Func<PNSignalResult<T>, bool> match, TimeSpan? timeout = null) {
            return NextAsync<PNSignalResult<T>>("signal", "signal", match, timeout ?? DefaultTimeout);
        }

        /// <summary>Completes with the first App Context object event, recorded or later, that matches.</summary>
        public Task<PNObjectEventResult> NextObjectEvent(Func<PNObjectEventResult, bool> match, TimeSpan? timeout = null) {
            return NextAsync<PNObjectEventResult>("object event", "object event", match, timeout ?? DefaultTimeout);
        }

        /// <summary>Completes with the first DataSync event, recorded or later, that matches.</summary>
        public Task<PNDataSyncEventResult> NextDataSyncEvent(Func<PNDataSyncEventResult, bool> match, TimeSpan? timeout = null) {
            return NextAsync<PNDataSyncEventResult>("datasync event", "DataSync event", match, timeout ?? DefaultTimeout);
        }

        /// <summary>
        /// Unsubscribes the channels and channel groups this watch subscribed to, and makes the watch inert. Later events
        /// are not recorded, and no new wait completes. A watch made with Listen unsubscribes nothing.
        /// </summary>
        public void Stop() {
            lock (gate) {
                if (stopped) {
                    return;
                }

                stopped = true;
            }

            if (channels.Length == 0 && channelGroups.Length == 0) {
                return;
            }

            client.Unsubscribe<object>().Channels(channels).ChannelGroups(channelGroups).Execute();
        }

        private static bool IsConnectedLike(PNStatus status) {
            return status.Category == PNStatusCategory.PNConnectedCategory
                || status.Category == PNStatusCategory.PNSubscriptionChangedCategory
                || status.Category == PNStatusCategory.PNReconnectedCategory;
        }

        private static bool Covers(IEnumerable<string> affected, IEnumerable<string> wanted) {
            var have = new HashSet<string>(affected ?? Enumerable.Empty<string>(), StringComparer.Ordinal);
            return wanted.All(have.Contains);
        }

        private void Record(string kind, object payload) {
            if (payload == null) {
                return;
            }

            var completed = new List<Waiter>();
            lock (gate) {
                if (stopped) {
                    return;
                }

                observed.Add(new Observed(kind, payload));
                for (var i = waiters.Count - 1; i >= 0; i--) {
                    var waiter = waiters[i];
                    if (waiter.Kind == kind && waiter.Match(payload)) {
                        completed.Add(waiter);
                        waiters.RemoveAt(i);
                    }
                }
            }

            foreach (var waiter in completed) {
                waiter.Completion.TrySetResult(payload);
            }
        }

        private static bool SafeMatch<T>(Func<T, bool> match, T value) {
            try {
                return match(value);
            } catch (Exception) {
                return false;
            }
        }

        private async Task<T> NextAsync<T>(string kind, string what, Func<T, bool> match, TimeSpan limit) where T : class {
            Waiter waiter;
            lock (gate) {
                foreach (var item in observed) {
                    if (item.Kind == kind && item.Event is T typed && SafeMatch(match, typed)) {
                        return typed;
                    }
                }

                waiter = new Waiter(kind, candidate => candidate is T typed && SafeMatch(match, typed));
                waiters.Add(waiter);
            }

            var finished = await Task.WhenAny(waiter.Completion.Task, Task.Delay(limit));
            if (finished != waiter.Completion.Task) {
                lock (gate) {
                    if (waiters.Remove(waiter)) {
                        throw new TimeoutException(TimeoutMessage(what, limit));
                    }
                }
            }

            return (T)await waiter.Completion.Task;
        }

        private string TimeoutMessage(string what, TimeSpan limit) {
            string summary;
            lock (gate) {
                var statuses = observed
                    .Where(item => item.Event is PNStatus)
                    .Select(item => Describe((PNStatus)item.Event))
                    .ToList();
                var counts = observed
                    .Where(item => !(item.Event is PNStatus))
                    .GroupBy(item => item.Kind)
                    .OrderBy(group => group.Key, StringComparer.Ordinal)
                    .Select(group => group.Key + " x" + group.Count())
                    .ToList();
                summary = "Statuses seen: " + (statuses.Count == 0 ? "none" : string.Join("; ", statuses))
                    + ". Events seen: " + (counts.Count == 0 ? "none" : string.Join(", ", counts)) + ".";
            }

            var seconds = limit.TotalSeconds.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            var subscriptions = channels.Length == 0 && channelGroups.Length == 0
                ? "No names of its own, so it is listening to an existing subscription."
                : "Subscribed to channels [" + string.Join(", ", channels) + "] and channel groups ["
                    + string.Join(", ", channelGroups) + "].";
            return Redact.Text("watch: timed out after " + seconds + " s waiting for a " + what + ". " + summary
                + " " + subscriptions);
        }

        private static string Describe(PNStatus status) {
            return status.Category + " " + status.Operation + " " + (status.Error ? "error" : "ok")
                + " status " + status.StatusCode;
        }

        private sealed class Observed {
            public Observed(string kind, object payload) {
                Kind = kind;
                Event = payload;
            }

            public string Kind { get; }

            public object Event { get; }
        }

        private sealed class Waiter {
            public Waiter(string kind, Func<object, bool> match) {
                Kind = kind;
                Match = match;
                Completion = new TaskCompletionSource<object>(TaskCreationOptions.RunContinuationsAsynchronously);
            }

            public string Kind { get; }

            public Func<object, bool> Match { get; }

            public TaskCompletionSource<object> Completion { get; }
        }

        private sealed class Recorder : SubscribeCallback {
            private readonly MessagingWatch owner;

            public Recorder(MessagingWatch owner) {
                this.owner = owner;
            }

            public override void Status(Pubnub pubnub, PNStatus status) {
                owner.Record("status", status);
            }

            public override void Message<T>(Pubnub pubnub, PNMessageResult<T> message) {
                owner.Record("message", message);
            }

            public override void Presence(Pubnub pubnub, PNPresenceEventResult presence) {
                owner.Record("presence", presence);
            }

            public override void Signal<T>(Pubnub pubnub, PNSignalResult<T> signal) {
                owner.Record("signal", signal);
            }

            public override void ObjectEvent(Pubnub pubnub, PNObjectEventResult objectEvent) {
                owner.Record("object event", objectEvent);
            }

            public override void DataSyncEvent(Pubnub pubnub, PNDataSyncEventResult dataSyncEvent) {
                owner.Record("datasync event", dataSyncEvent);
            }

            public override void MessageAction(Pubnub pubnub, PNMessageActionEventResult messageAction) {
                owner.Record("message action", messageAction);
            }

            public override void File(Pubnub pubnub, PNFileEventResult fileEvent) {
                owner.Record("file", fileEvent);
            }
        }
    }
}
