using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Setup and reads shared by the storage docs tests: stored messages, history reads, message counts and deletes. The
    /// samples read fixed channels with fixed timetokens from the past, so each test stores its own message first and
    /// waits until the channel shows it.
    /// </summary>
    public static class StorageSupport {
        private static readonly TimeSpan StoredTimeout = TimeSpan.FromSeconds(30);

        /// <summary>Stores a message on the channel and returns its timetoken. Throws when the publish fails.</summary>
        public static async Task<long> PublishStoredAsync(Pubnub publisher, string channel, object message) {
            var published = await Retry.Transient(
                () => publisher.Publish().Channel(channel).Message(message).ShouldStore(true).ExecuteAsync(),
                "publish to " + channel);
            Assertions.NoError(published.Status, "store a message on " + channel);
            Assertions.Timetoken(published.Result.Timetoken, "store a message on " + channel);
            return published.Result.Timetoken;
        }

        /// <summary>The timetokens of the messages a channel holds. Throws on a failed read, for the waits.</summary>
        public static async Task<List<long>> StoredTimetokensAsync(Pubnub reader, string channel) {
            var history = await reader.FetchHistory()
                .Channels(new string[] { channel })
                .MaximumPerChannel(100)
                .ExecuteAsync();
            if (history.Status.Error) {
                throw new InvalidOperationException(
                    "fetch history failed: category " + history.Status.Category + ", status " + history.Status.StatusCode);
            }

            if (history.Result?.Messages == null || !history.Result.Messages.TryGetValue(channel, out var items)) {
                return new List<long>();
            }

            return items.Select(item => item.Timetoken).ToList();
        }

        /// <summary>Waits until the history of a channel lists the stored message, so the sample reads it.</summary>
        public static async Task WaitStoredAsync(Pubnub reader, string channel, long timetoken) {
            await Wait.Eventually(
                () => StoredTimetokensAsync(reader, channel),
                tokens => tokens.Contains(timetoken),
                "stored message on " + channel,
                StoredTimeout);
        }

        /// <summary>The number of messages a channel holds after a timetoken. Throws on a failed read, for the waits.</summary>
        public static async Task<long> MessageCountSinceAsync(Pubnub reader, string channel, long since) {
            var counted = await reader.MessageCounts()
                .Channels(new string[] { channel })
                .ChannelsTimetoken(new long[] { since })
                .ExecuteAsync();
            if (counted.Status.Error) {
                throw new InvalidOperationException(
                    "message counts failed: category " + counted.Status.Category + ", status " + counted.Status.StatusCode);
            }

            return counted.Result?.Channels != null && counted.Result.Channels.TryGetValue(channel, out var value)
                ? value
                : 0L;
        }

        /// <summary>Waits until the message count of a channel since a timetoken reaches the given number.</summary>
        public static async Task WaitCountedAsync(Pubnub reader, string channel, long since, long atLeast) {
            await Wait.Eventually(
                () => MessageCountSinceAsync(reader, channel, since),
                count => count >= atLeast,
                "message count of " + channel,
                StoredTimeout);
        }

        /// <summary>Whether the entry of a history item holds the text. Entries are read as JSON, the way the samples print them.</summary>
        public static bool EntryHas(Pubnub reader, PNHistoryItemResult item, string text) {
            return reader.JsonPluggableLibrary.SerializeToJsonString(item.Entry).Contains(text);
        }

        /// <summary>
        /// Deletes exactly one stored message with the range form the samples use: the start is the exclusive older bound,
        /// the end the inclusive newer bound. Then waits until the history no longer lists it.
        /// </summary>
        public static async Task DeleteStoredAsync(Pubnub client, string channel, long timetoken) {
            var deleted = await client.DeleteMessages()
                .Channel(channel)
                .Start(timetoken - 1)
                .End(timetoken)
                .ExecuteAsync();
            Assertions.NoError(deleted.Status, "delete the stored message on " + channel);
            await Wait.Eventually(
                () => StoredTimetokensAsync(client, channel),
                tokens => !tokens.Contains(timetoken),
                "stored message removed from " + channel,
                StoredTimeout);
        }

        /// <summary>Waits for a callback that completes a task source, then returns its value. Throws on the timeout.</summary>
        public static async Task<T> AwaitAnswerAsync<T>(TaskCompletionSource<T> answer, string label) {
            await Wait.Eventually(
                () => Task.FromResult(answer.Task.IsCompleted),
                done => done,
                label,
                TimeSpan.FromSeconds(15));
            return answer.Task.Result;
        }
    }
}
