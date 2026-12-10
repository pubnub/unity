using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Uploads, listings, deletes and file watches shared by the files docs tests. The samples use a file id the server
    /// never issues, so each test that reads a file uploads its own fixture and works with that id as well.
    /// </summary>
    internal static class FilesSupport {
        /// <summary>The name of the files the tests upload, the name the samples use.</summary>
        internal const string SampleFileName = "cat_picture.jpg";

        /// <summary>The bytes of every file the tests upload or place.</summary>
        public static readonly byte[] FixtureBytes = System.Text.Encoding.UTF8.GetBytes("docs snippets file fixture\n");

        private static readonly TimeSpan ListedTimeout = TimeSpan.FromSeconds(30);

        /// <summary>Uploads the fixture to the sample channel, registers the removal of the file, and returns its id.</summary>
        public static async Task<string> UploadFixtureAsync(Pubnub uploader, string fileName) {
            var uploaded = await uploader.SendFile()
                .Channel(Resources.MyChannel)
                .File(FixtureBytes)
                .FileName(fileName)
                .ExecuteAsync();
            Assertions.NoError(uploaded.Status, "upload of " + fileName);
            var fileId = uploaded.Result.FileId;
            Cleanup.AfterTest("delete an uploaded test file", () => DeleteFileAsync(uploader, fileId, fileName));
            return fileId;
        }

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

        /// <summary>A full path in the temporary folder for a file a test downloads. The removal of the file is registered.</summary>
        public static string TemporaryPath(string fileName) {
            var path = Path.Combine(Path.GetTempPath(), "docs-snippets-" + Guid.NewGuid().ToString("N") + "-" + fileName);
            Cleanup.AfterTest("remove the downloaded test file", () => {
                if (File.Exists(path)) {
                    File.Delete(path);
                }

                return Task.CompletedTask;
            });
            return path;
        }

        /// <summary>
        /// A subscription on one channel that records the file events it receives. Events are not replayed, so start the
        /// watch before the publish it waits for. The events reach the test through the Dispatcher, on the main thread,
        /// so the waits yield frames.
        /// </summary>
        public sealed class FileWatch {
            private readonly ConcurrentQueue<PNFileEventResult> received = new ConcurrentQueue<PNFileEventResult>();
            private volatile bool connected;

            private FileWatch() {
            }

            /// <summary>Subscribes the client to the channel and waits for the connected status, so later publishes reach the watch.</summary>
            /// <exception cref="TimeoutException">No connected status arrived before the timeout.</exception>
            public static async Task<FileWatch> StartAsync(Pubnub client, string channel) {
                var watch = new FileWatch();
                var listener = new SubscribeCallbackListener();
                listener.onFile += (pubnub, file) => watch.received.Enqueue(file);
                listener.onStatus += (pubnub, status) => {
                    if (status.Category == PNStatusCategory.PNConnectedCategory) {
                        watch.connected = true;
                    }
                };
                client.AddListener(listener);
                client.Subscribe<object>().Channels(new[] { channel }).Execute();
                await Wait.Eventually(
                    () => Task.FromResult(watch.connected),
                    up => up,
                    "connected to " + channel,
                    TimeSpan.FromSeconds(15));
                return watch;
            }

            /// <summary>Completes with the first file event, recorded or later, that matches.</summary>
            /// <exception cref="TimeoutException">No matching file event arrived before the timeout.</exception>
            public Task<PNFileEventResult> NextFileAsync(Func<PNFileEventResult, bool> match) {
                return Wait.Eventually(
                    () => Task.FromResult(received.FirstOrDefault(match)),
                    found => found != null,
                    "file event",
                    TimeSpan.FromSeconds(30));
            }
        }
    }
}
