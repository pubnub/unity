using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Setup and reads shared by the storage docs tests. The samples read fixed channels with fixed timetokens from the past,
    /// so each test stores its own message first and waits until the channel shows it.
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

        /// <summary>Whether the entry of a history item holds the text. Entries are read as JSON, the way the samples print them.</summary>
        public static bool EntryHas(Pubnub reader, PNHistoryItemResult item, string text) {
            return reader.JsonPluggableLibrary.SerializeToJsonString(item.Entry).Contains(text);
        }
    }
}
