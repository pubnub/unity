using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Setup, cleanup and reads of the user metadata that the App Context (Entities) docs tests write. The writes go through a
    /// client that the test passes in, so the test chooses the keyset. Every write registers its removal for the end of the test.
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
    }
}
