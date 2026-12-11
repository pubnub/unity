using System;
using System.Linq;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>Setup and reads shared by the channel group tests.</summary>
    public static class ChannelGroupSupport {
        /// <summary>Creates a channel group with the given channels, and deletes it at the end of the test.</summary>
        public static async Task CreateGroupAsync(string group, params string[] channels) {
            var admin = DocsClients.Observer(Role.Open);
            var added = await Retry.Transient(
                () => admin.AddChannelsToChannelGroup().ChannelGroup(group).Channels(channels).ExecuteAsync(),
                "add channels to " + group);
            Assertions.NoError(added.Status, "create channel group " + group);
            DeleteGroupAfterTest(group, admin);
        }

        /// <summary>Registers the deletion of a channel group for the end of the test. A missing group is not an error.</summary>
        public static void DeleteGroupAfterTest(string group, Pubnub client) {
            Cleanup.AfterTest("delete channel group " + group, async () => {
                var deleted = await client.DeleteChannelGroup().ChannelGroup(group).ExecuteAsync();
                return deleted.Status;
            });
        }

        /// <summary>The channels of a channel group. Throws when the request fails.</summary>
        public static async Task<string[]> ChannelsOfGroupAsync(Pubnub reader, string group) {
            var result = await reader.ListChannelsForChannelGroup()
                .ChannelGroup(group)
                .ExecuteAsync();
            if (result.Status.Error) {
                throw new InvalidOperationException(
                    "list channels of the group failed: category " + result.Status.Category + ", status " + result.Status.StatusCode);
            }

            return result.Result?.Channels?.ToArray() ?? Array.Empty<string>();
        }
    }
}
