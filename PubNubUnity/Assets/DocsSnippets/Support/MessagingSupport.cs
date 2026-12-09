using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Shared setup, reads and waits of the messaging docs tests (the Publish and Presence samples). Waits are polled one
    /// frame at a time, and the test asserts on the value they return. Messages name the operation and carry redacted text.
    /// </summary>
    public static class MessagingSupport {
        /// <summary>Longest wait for a request the test recorded.</summary>
        public static readonly TimeSpan RecordTimeout = TimeSpan.FromSeconds(15);

        /// <summary>Longest wait for an event that a sample or a second client produces.</summary>
        public static readonly TimeSpan ReceiveTimeout = TimeSpan.FromSeconds(30);

        /// <summary>Longest wait for presence to show a user, which the service can take a few seconds to report.</summary>
        public static readonly TimeSpan PresenceTimeout = TimeSpan.FromSeconds(30);

        /// <summary>The first captured console line that starts with the prefix, or null.</summary>
        public static string FirstLine(LogCapture log, string prefix) {
            return log.Entries.Select(entry => entry.Message).FirstOrDefault(text => text.StartsWith(prefix, StringComparison.Ordinal));
        }

        /// <summary>Publishes a message from a client, asserts the status, and returns the timetoken the service assigned.</summary>
        public static async Task<long> PublishAsync(Pubnub publisher, string channel, object message) {
            var publish = await publisher.Publish().Channel(channel).Message(message).ExecuteAsync();
            Assertions.NoError(publish.Status, "publish to " + channel);
            return publish.Result.Timetoken;
        }

        /// <summary>
        /// Subscribes a client with presence to the channels, leaves them when the test ends, and completes when the
        /// subscription is connected. The caller stops the returned watch.
        /// </summary>
        public static async Task<MessagingWatch> JoinAsync(Pubnub client, params string[] channels) {
            Cleanup.AfterTest("leave the presence channels", () => {
                client.UnsubscribeAll<object>();
                return Task.CompletedTask;
            });
            return await MessagingWatch.Start(client, channels, null, withPresence: true);
        }

        /// <summary>Waits until a here now of the channel lists the user id as an occupant.</summary>
        public static async Task WaitForOccupantAsync(Pubnub reader, string channel, string userId) {
            await Wait.Eventually(
                () => OccupantsAsync(reader, channel, withState: false),
                occupants => occupants.Any(occupant => occupant.Uuid == userId),
                "occupant " + userId + " on " + channel,
                timeout: PresenceTimeout);
        }

        /// <summary>Waits until a here now with state lists the user id with a state that contains the text.</summary>
        public static async Task WaitForOccupantStateAsync(Pubnub reader, string channel, string userId, string text) {
            await Wait.Eventually(
                () => OccupantsAsync(reader, channel, withState: true),
                occupants => occupants.Any(occupant => occupant.Uuid == userId
                    && reader.JsonPluggableLibrary.SerializeToJsonString(occupant.State).Contains(text)),
                "state of " + userId + " on " + channel,
                timeout: PresenceTimeout);
        }

        /// <summary>Waits until the where now of the user lists the channel.</summary>
        public static async Task WaitForWhereNowAsync(Pubnub reader, string userId, string channel) {
            await Wait.Eventually(
                () => WhereNowChannelsAsync(reader, userId),
                channels => channels.Contains(channel),
                "where now of " + userId,
                timeout: PresenceTimeout);
        }

        /// <summary>The occupants of one channel of a here now with UUIDs. Throws when the request fails.</summary>
        public static async Task<List<PNHereNowOccupantData>> OccupantsAsync(Pubnub reader, string channel, bool withState) {
            var result = await reader.HereNow()
                .Channels(new[] { channel })
                .IncludeUUIDs(true)
                .IncludeState(withState)
                .ExecuteAsync();
            if (result.Status.Error) {
                throw new InvalidOperationException(
                    "here now failed: category " + result.Status.Category + ", status " + result.Status.StatusCode);
            }

            if (result.Result == null || !result.Result.Channels.TryGetValue(channel, out var data)) {
                return new List<PNHereNowOccupantData>();
            }

            return data.Occupants;
        }

        /// <summary>The channels a user is subscribed to. Throws when the request fails.</summary>
        public static async Task<List<string>> WhereNowChannelsAsync(Pubnub reader, string userId) {
            var result = await reader.WhereNow().Uuid(userId).ExecuteAsync();
            if (result.Status.Error) {
                throw new InvalidOperationException(
                    "where now failed: category " + result.Status.Category + ", status " + result.Status.StatusCode);
            }

            return result.Result?.Channels ?? new List<string>();
        }

        /// <summary>The state of a user on one channel, serialized. Throws when the request fails.</summary>
        public static async Task<string> StateOfAsync(Pubnub reader, string userId, string channel) {
            var result = await reader.GetPresenceState()
                .Channels(new[] { channel })
                .Uuid(userId)
                .ExecuteAsync();
            if (result.Status.Error) {
                throw new InvalidOperationException(
                    "get presence state failed: category " + result.Status.Category + ", status " + result.Status.StatusCode);
            }

            return reader.JsonPluggableLibrary.SerializeToJsonString(result.Result?.StateByUUID ?? new Dictionary<string, object>());
        }

        /// <summary>The messages of a channel stored after a timetoken. Throws when the request fails.</summary>
        public static async Task<List<PNHistoryItemResult>> HistorySinceAsync(Pubnub client, string channel, long since) {
            var history = await client.FetchHistory()
                .Channels(new[] { channel })
                .IncludeMeta(true)
                .ExecuteAsync();
            if (history.Status.Error) {
                throw new InvalidOperationException(
                    "fetch history failed: category " + history.Status.Category + ", status " + history.Status.StatusCode);
            }

            var messages = history.Result?.Messages;
            if (messages == null || !messages.TryGetValue(channel, out var items)) {
                return new List<PNHistoryItemResult>();
            }

            return items.Where(item => item.Timetoken > since).ToList();
        }

        /// <summary>Waits for a fixed time, so that an absence of output or of a state can be checked afterwards.</summary>
        public static async Task SleepToProveAbsenceAsync(TimeSpan duration) {
            await Task.Delay(duration);
        }

        /// <summary>Sets a private or serialized field of a component, the way the sample's inspector would.</summary>
        public static void SetSerializedField(object target, string name, object value) {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field == null) {
                throw new InvalidOperationException("the sample has no field named " + name);
            }

            field.SetValue(target, value);
        }
    }
}
