using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Setup, cleanup and reads shared by the App Context (Entities) docs tests. The writes go through a client that the
    /// test passes in, so the tests choose the keyset. Every write registers its removal for the end of the test.
    /// </summary>
    public static class AppContextSupport {
        /// <summary>Writes the user metadata through the client and registers its removal for the end of the test.</summary>
        public static async Task SeedUuidAsync(Pubnub client, string uuid, string name) {
            var write = await Retry.Transient(
                () => client.SetUuidMetadata().Uuid(uuid).Name(name).ExecuteAsync(),
                "seed uuid metadata");
            Assertions.NoError(write.Status, "seed the uuid metadata");
            RemoveUuidAfterTest(client, uuid);
            await Wait.Eventually(
                () => ReadUuidAsync(client, uuid),
                read => !read.Status.Error && read.Result?.Name == name,
                "seeded uuid metadata");
        }

        /// <summary>Registers the removal of the user metadata for the end of the test. A missing object is not an error.</summary>
        public static void RemoveUuidAfterTest(Pubnub client, string uuid) {
            Cleanup.AfterTest("remove uuid metadata " + uuid, async () =>
                (await client.RemoveUuidMetadata().Uuid(uuid).ExecuteAsync()).Status);
        }

        /// <summary>Reads the metadata of a user.</summary>
        public static Task<PNResult<PNGetUuidMetadataResult>> ReadUuidAsync(Pubnub client, string uuid) {
            return client.GetUuidMetadata().Uuid(uuid).ExecuteAsync();
        }

        /// <summary>Writes the channel metadata through the client and registers its removal for the end of the test.</summary>
        public static async Task SeedChannelAsync(Pubnub client, string channel, string name) {
            var write = await Retry.Transient(
                () => client.SetChannelMetadata().Channel(channel).Name(name).ExecuteAsync(),
                "seed channel metadata");
            Assertions.NoError(write.Status, "seed the channel metadata");
            RemoveChannelAfterTest(client, channel);
            await Wait.Eventually(
                () => ReadChannelAsync(client, channel),
                read => !read.Status.Error && read.Result?.Name == name,
                "seeded channel metadata");
        }

        /// <summary>Registers the removal of the channel metadata for the end of the test. A missing object is not an error.</summary>
        public static void RemoveChannelAfterTest(Pubnub client, string channel) {
            Cleanup.AfterTest("remove channel metadata " + channel, async () =>
                (await client.RemoveChannelMetadata().Channel(channel).ExecuteAsync()).Status);
        }

        /// <summary>Reads the metadata of a channel, with its custom fields.</summary>
        public static Task<PNResult<PNGetChannelMetadataResult>> ReadChannelAsync(Pubnub client, string channel) {
            return client.GetChannelMetadata().Channel(channel).IncludeCustom(true).ExecuteAsync();
        }

        /// <summary>Adds the channel to the memberships of the user and registers its removal for the end of the test.</summary>
        public static async Task SeedMembershipAsync(Pubnub client, string uuid, string channel) {
            var write = await Retry.Transient(
                () => client.SetMemberships().Uuid(uuid)
                    .Channels(new List<PNMembership> { new PNMembership() { Channel = channel } })
                    .ExecuteAsync(),
                "seed memberships");
            Assertions.NoError(write.Status, "seed the memberships");
            RemoveMembershipAfterTest(client, uuid, channel);
            await Wait.Eventually(
                () => ReadMembershipsAsync(client, uuid),
                read => MembershipChannels(read.Result).Contains(channel),
                "seeded memberships");
        }

        /// <summary>Registers the removal of one membership for the end of the test. A missing membership is not an error.</summary>
        public static void RemoveMembershipAfterTest(Pubnub client, string uuid, string channel) {
            Cleanup.AfterTest("remove membership " + uuid + " " + channel, async () =>
                (await client.RemoveMemberships().Uuid(uuid)
                    .Channels(new List<string> { channel })
                    .ExecuteAsync()).Status);
        }

        /// <summary>Reads the memberships of a user, with their channels.</summary>
        public static Task<PNResult<PNMembershipsResult>> ReadMembershipsAsync(Pubnub client, string uuid) {
            return client.GetMemberships().Uuid(uuid)
                .Include(new PNMembershipField[] { PNMembershipField.CHANNEL })
                .ExecuteAsync();
        }

        /// <summary>Adds the user to the members of the channel and registers its removal for the end of the test.</summary>
        public static async Task SeedChannelMemberAsync(Pubnub client, string channel, string uuid) {
            var write = await Retry.Transient(
                () => client.SetChannelMembers().Channel(channel)
                    .Uuids(new List<PNChannelMember> { new PNChannelMember() { Uuid = uuid } })
                    .ExecuteAsync(),
                "seed channel members");
            Assertions.NoError(write.Status, "seed the channel members");
            RemoveChannelMemberAfterTest(client, channel, uuid);
            await Wait.Eventually(
                () => ReadChannelMembersAsync(client, channel),
                read => MemberUuids(read.Result).Contains(uuid),
                "seeded channel members");
        }

        /// <summary>Registers the removal of one channel member for the end of the test. A missing member is not an error.</summary>
        public static void RemoveChannelMemberAfterTest(Pubnub client, string channel, string uuid) {
            Cleanup.AfterTest("remove channel member " + channel + " " + uuid, async () =>
                (await client.RemoveChannelMembers().Channel(channel)
                    .Uuids(new List<string> { uuid })
                    .ExecuteAsync()).Status);
        }

        /// <summary>Reads the members of a channel, with their user ids.</summary>
        public static Task<PNResult<PNChannelMembersResult>> ReadChannelMembersAsync(Pubnub client, string channel) {
            return client.GetChannelMembers().Channel(channel)
                .Include(new PNChannelMemberField[] { PNChannelMemberField.UUID })
                .ExecuteAsync();
        }

        /// <summary>The channel names of a memberships result. Empty when the result holds no memberships.</summary>
        public static List<string> MembershipChannels(PNMembershipsResult result) {
            return result?.Memberships?
                .Select(item => item.ChannelMetadata?.Channel ?? string.Empty)
                .ToList() ?? new List<string>();
        }

        /// <summary>The user ids of a channel members result. Empty when the result holds no members.</summary>
        public static List<string> MemberUuids(PNChannelMembersResult result) {
            return result?.ChannelMembers?
                .Select(item => item.UuidMetadata?.Uuid ?? string.Empty)
                .ToList() ?? new List<string>();
        }

        /// <summary>The recorded calls of one operation, from the mark on. Pass the mark taken before the sample ran.</summary>
        public static IReadOnlyList<RecordedCall> CallsSince(RecordingHttpClientService recorder, int mark, PNOperationType operation) {
            return recorder.Calls.Where(call => call.Index >= mark && call.Operation == operation).ToList();
        }
    }
}
