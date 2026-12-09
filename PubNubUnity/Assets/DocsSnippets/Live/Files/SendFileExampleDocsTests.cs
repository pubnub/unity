using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.Files {
    /// <summary>
    /// Live test of the whole-file send_file_basic_usage sample (Samples/Files/SendFileExample.cs). The test writes the
    /// fixture to a temporary file, puts the sample on a GameObject with a PNManagerBehaviour that holds the live open keys,
    /// and points the sample at that file. The sample encrypts the file with its cipher key, so the test reads the file back
    /// with the same key, and without it.
    /// </summary>
    public class SendFileExampleDocsTests : DocsSnippetTest {
        private const string CipherKey = "my_cipher_key";

        [UnityTest]
        public IEnumerator SendFileBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var keys = Env.KeysOf(Role.Open);
                var observer = DocsClients.Observer(Role.Open);
                var filePath = FilesSupport.WriteFixtureFile(FilesSupport.SampleFileName);

                var asset = UnityEngine.ScriptableObject.CreateInstance<PNConfigAsset>();
                asset.PublishKey = keys.PublishKey;
                asset.SubscribeKey = keys.SubscribeKey;
                var host = new UnityEngine.GameObject("send_file_basic_usage test");
                Cleanup.AfterTest("destroy the send_file_basic_usage test objects", () => {
                    UnityEngine.Object.Destroy(host);
                    UnityEngine.Object.Destroy(asset);
                    return Task.CompletedTask;
                });

                // The manager holds the live keys. The sample reads its client from the manager in Start.
                var manager = host.AddComponent<PNManagerBehaviour>();
                manager.pnConfiguration = asset;
                DocsClients.Track(manager.Initialize("docs-snippets-send-file"));

                // The sample's Start runs on the next frame, so the fields are set before the first frame.
                var sample = host.AddComponent<SendFileExample>();
                SetSerializedField(sample, "pubnubManager", manager);
                SetSerializedField(sample, "filePath", filePath);

                var uploadLine = await Wait.Eventually(
                    () => Task.FromResult(Log.Entries
                        .Select(entry => entry.Message)
                        .FirstOrDefault(message => message.StartsWith("File uploaded successfully:", StringComparison.Ordinal))),
                    line => line != null,
                    "send_file_basic_usage upload line",
                    TimeSpan.FromSeconds(30));
                Assertions.NoErrorLogged(Log);
                var match = Regex.Match(uploadLine, "\"FileId\":\"([^\"]+)\"");
                Assert.That(match.Success, Is.True, "send_file_basic_usage printed no file id");
                var uploadedId = match.Groups[1].Value;
                Cleanup.AfterTest("delete the file of the send sample",
                    () => FilesSupport.DeleteFileAsync(observer, uploadedId, FilesSupport.SampleFileName));
                Assert.That(uploadLine.Contains("\"FileName\":\"" + FilesSupport.SampleFileName + "\""), Is.True,
                    "send_file_basic_usage printed another file name");
                await FilesSupport.WaitListedAsync(observer, uploadedId);

                // The stored file holds the bytes the sample read from the path, encrypted with the sample's cipher key.
                var withKey = await observer.DownloadFile()
                    .Channel(Resources.MyChannel)
                    .FileId(uploadedId)
                    .FileName(FilesSupport.SampleFileName)
                    .CipherKey(CipherKey)
                    .ExecuteAsync();
                Assertions.NoError(withKey.Status, "download of the sample file with the cipher key");
                Assert.That(withKey.Result.FileBytes?.SequenceEqual(FilesSupport.FixtureBytes) == true, Is.True,
                    "the cipher key does not restore the bytes the sample sent");
                var withoutKey = await observer.DownloadFile()
                    .Channel(Resources.MyChannel)
                    .FileId(uploadedId)
                    .FileName(FilesSupport.SampleFileName)
                    .ExecuteAsync();
                Assert.That(withoutKey.Result?.FileBytes?.SequenceEqual(FilesSupport.FixtureBytes) == true, Is.False,
                    "the file sent with the cipher key downloads without the key");
            }
        }

        private static void SetSerializedField(object target, string name, object value) {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field == null) {
                throw new InvalidOperationException("the sample has no field named " + name);
            }

            field.SetValue(target, value);
        }
    }
}
