using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Fixture files, listings and deletes that the files docs tests share.
    /// </summary>
    internal static class FilesSupport {
        /// <summary>The name of the files the tests upload, the name the samples use.</summary>
        internal const string SampleFileName = "cat_picture.jpg";

        /// <summary>The bytes of every file the tests upload or place.</summary>
        public static readonly byte[] FixtureBytes = System.Text.Encoding.UTF8.GetBytes("docs snippets file fixture\n");

        private static readonly TimeSpan ListedTimeout = TimeSpan.FromSeconds(30);

        /// <summary>Deletes a file of the sample channel and returns the status of the call.</summary>
        public static async Task<PNStatus> DeleteFileAsync(Pubnub client, string fileId, string fileName) {
            var deleted = await client.DeleteFile()
                .Channel(Resources.MyChannel)
                .FileId(fileId)
                .FileName(fileName)
                .ExecuteAsync();
            return deleted.Status;
        }

        /// <summary>The ids of the files the sample channel lists. Throws on a failed listing, for the waits.</summary>
        public static async Task<List<string>> ListedIdsAsync(Pubnub reader) {
            var listed = await reader.ListFiles()
                .Channel(Resources.MyChannel)
                .ExecuteAsync();
            if (listed.Status.Error) {
                throw new InvalidOperationException(
                    "list files failed: category " + listed.Status.Category + ", status " + listed.Status.StatusCode);
            }

            return listed.Result?.FilesList?.Select(file => file.Id).ToList() ?? new List<string>();
        }

        /// <summary>Waits until the sample channel lists the file, so a sample that lists or reads it finds it.</summary>
        public static async Task WaitListedAsync(Pubnub reader, string fileId) {
            await Wait.Eventually(
                () => ListedIdsAsync(reader),
                ids => ids.Contains(fileId),
                "uploaded file in the listing",
                ListedTimeout);
        }

        /// <summary>
        /// Writes the fixture to a new folder under the temporary folder, under the given file name, and registers the
        /// removal of the folder. Returns the full path. The send sample reads the path it is given.
        /// </summary>
        public static string WriteFixtureFile(string fileName) {
            var directory = Path.Combine(Path.GetTempPath(), "docs-snippets-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, fileName);
            File.WriteAllBytes(path, FixtureBytes);
            Cleanup.AfterTest("remove the file the send sample reads", () => {
                if (Directory.Exists(directory)) {
                    Directory.Delete(directory, true);
                }

                return Task.CompletedTask;
            });
            return path;
        }
    }
}
