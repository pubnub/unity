using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Subscription and status waits of the Misc docs tests. The waits are scoped to the Misc tests, so they stay separate from
    /// the waits of the other test classes. Events are not replayed, so every expectation is registered before the action that
    /// produces the status.
    /// </summary>
    public static class MiscSubscriptions {
        private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(15);

        /// <summary>
        /// Subscribes the client to the channels and channel groups, and completes when a connected, subscription changed or
        /// reconnected status covers every one of them.
        /// </summary>
        public static async Task SubscribeAsync(Pubnub client, string[] channels, string[] channelGroups) {
            var connected = ExpectConnected(client, channels, channelGroups, DefaultTimeout);
            var subscribe = client.Subscribe<object>().Channels(channels);
            if (channelGroups.Length > 0) {
                subscribe = subscribe.ChannelGroups(channelGroups);
            }

            subscribe.Execute();
            await connected;
        }

        /// <summary>
        /// Registers the expectation now, and completes with the first connected, subscription changed or reconnected status that
        /// covers the channels and channel groups.
        /// </summary>
        public static Task<PNStatus> ExpectConnected(Pubnub client, string[] channels, string[] channelGroups, TimeSpan timeout) {
            return Expect(
                client,
                status => IsConnectedLike(status)
                    && Covers(status.AffectedChannels, channels)
                    && Covers(status.AffectedChannelGroups, channelGroups),
                timeout);
        }

        /// <summary>Registers a status listener now and completes on the first status that matches. Throws on timeout.</summary>
        public static Task<PNStatus> Expect(Pubnub client, Func<PNStatus, bool> match, TimeSpan timeout) {
            var expectation = new Expectation(match);
            client.AddListener(expectation);
            return expectation.AwaitAsync(timeout);
        }

        /// <summary>True for the connected, subscription changed and reconnected categories.</summary>
        public static bool IsConnectedLike(PNStatus status) {
            return status.Category == PNStatusCategory.PNConnectedCategory
                || status.Category == PNStatusCategory.PNSubscriptionChangedCategory
                || status.Category == PNStatusCategory.PNReconnectedCategory;
        }

        private static bool Covers(IEnumerable<string> affected, IEnumerable<string> wanted) {
            var have = new HashSet<string>(affected ?? Enumerable.Empty<string>(), StringComparer.Ordinal);
            return wanted.All(have.Contains);
        }

        private static string Describe(PNStatus status) {
            return status.Category + " " + status.Operation + " " + (status.Error ? "error" : "ok")
                + " status " + status.StatusCode
                + " channels [" + Names(status.AffectedChannels) + "] channel groups [" + Names(status.AffectedChannelGroups) + "]";
        }

        private static string Names(IEnumerable<string> names) {
            return string.Join(", ", names ?? Enumerable.Empty<string>());
        }

        private sealed class Expectation : SubscribeCallback {
            private readonly object gate = new object();
            private readonly Func<PNStatus, bool> match;
            private readonly List<PNStatus> seen = new List<PNStatus>();
            private readonly TaskCompletionSource<PNStatus> completion =
                new TaskCompletionSource<PNStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
            private bool inert;

            public Expectation(Func<PNStatus, bool> match) {
                this.match = match;
            }

            public override void Status(Pubnub pubnub, PNStatus status) {
                lock (gate) {
                    if (inert) {
                        return;
                    }

                    seen.Add(status);
                    if (Matches(status)) {
                        completion.TrySetResult(status);
                    }
                }
            }

            public override void Message<T>(Pubnub pubnub, PNMessageResult<T> message) {
                // The expectation waits for a status only, so the other events of the listener are ignored.
            }

            public override void Presence(Pubnub pubnub, PNPresenceEventResult presence) {
                // The expectation waits for a status only, so the other events of the listener are ignored.
            }

            public override void Signal<T>(Pubnub pubnub, PNSignalResult<T> signal) {
                // The expectation waits for a status only, so the other events of the listener are ignored.
            }

            public override void ObjectEvent(Pubnub pubnub, PNObjectEventResult objectEvent) {
                // The expectation waits for a status only, so the other events of the listener are ignored.
            }

            public override void MessageAction(Pubnub pubnub, PNMessageActionEventResult messageAction) {
                // The expectation waits for a status only, so the other events of the listener are ignored.
            }

            public override void File(Pubnub pubnub, PNFileEventResult fileEvent) {
                // The expectation waits for a status only, so the other events of the listener are ignored.
            }

            /// <summary>
            /// Waits for the status or the timeout. Then the listener goes inert: it ignores later statuses and stays registered,
            /// because the SDK iterates its listener list while it dispatches. The client is destroyed in teardown.
            /// </summary>
            public async Task<PNStatus> AwaitAsync(TimeSpan timeout) {
                await Task.WhenAny(completion.Task, Task.Delay(timeout));
                string seenText;
                lock (gate) {
                    inert = true;
                    seenText = seen.Count == 0 ? "none" : string.Join("; ", seen.Select(Describe));
                }

                if (completion.Task.IsCompleted) {
                    return await completion.Task;
                }

                throw new TimeoutException(Redact.Text(
                    "expect status timed out after " + timeout.TotalSeconds + " s. Statuses seen since the registration: " + seenText + "."));
            }

            private bool Matches(PNStatus status) {
                try {
                    return match(status);
                } catch (Exception) {
                    return false;
                }
            }
        }
    }
}
