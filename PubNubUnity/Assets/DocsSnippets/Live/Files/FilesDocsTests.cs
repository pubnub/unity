// snippet.using
using PubnubApi;
using PubnubApi.Unity;

// snippet.end
using Debug = UnityEngine.Debug;
using System.Collections;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.Files {
    /// <summary>
    /// Live tests of the files docs samples (Files/FilesSample.cs). The live test keeps the Unity client setup of the samples.
    /// The other samples use a file id that the server never issues, so they are compiled only. The C# SDK docs tests run them
    /// against the live service.
    /// </summary>
    public class FilesDocsTests : DocsSnippetTest {
        [UnityTest]
        public IEnumerator Init() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // snippet.init
                        PNConfiguration pnConfiguration = new PNConfiguration(new UserId("myUniqueUserId"))
                        {
                            SubscribeKey = "demo",
                            PublishKey = "demo",
                            Secure = true
                        };

                        Pubnub pubnub = PubnubUnityUtils.NewUnityPubnub(pnConfiguration);

                        // If you're using Unity Editor setup you can get the Pubnub instance from PNManagerBehaviour
                        // For more details, see https://www.pubnub.com/docs/sdks/unity#configure-pubnub
                        /*
                        [SerializeField] private PNManagerBehaviour pubnubManager;
                        Pubnub pubnub = pubnubManager.pubnub;
                        */

                // snippet.end
                Assert.That(pnConfiguration.SubscribeKey, Is.EqualTo("demo"), "the documented subscribe key is not demo");
                Assert.That(pnConfiguration.PublishKey, Is.EqualTo("demo"), "the documented publish key is not demo");
                Assert.That(pnConfiguration.Secure, Is.True, "the documented configuration is not secure");
                Assert.That(pnConfiguration.UserId.ToString(), Is.EqualTo(Resources.SampleUser),
                    "the documented user id is not the sample user id");
                DocsClients.Track(pubnub);

                // The same user id and security on the live open keyset. Only the keys differ from the documented client.
                var keys = Env.KeysOf(Role.Open);
                var liveConfig = new PNConfiguration(new UserId(Resources.SampleUser)) {
                    PublishKey = keys.PublishKey,
                    SubscribeKey = keys.SubscribeKey,
                    Secure = pnConfiguration.Secure,
                };
                var live = DocsClients.Track(PubnubUnityUtils.NewUnityPubnub(liveConfig));
                var time = await live.Time().ExecuteAsync();
                Assertions.NoError(time.Status, "time with the live open keys");
                Assertions.Timetoken(time.Result.Timetoken, "time with the live open keys");
            }
        }

        private async Task ListFilesBasicUsage(Pubnub pubnub) {
                // snippet.list_files_basic_usage
                        PNResult<PNListFilesResult> listFilesResponse = await pubnub.ListFiles()
                            .Channel("my_channel")
                            .ExecuteAsync();
                        PNListFilesResult listFilesResult = listFilesResponse.Result;
                        PNStatus listFilesStatus = listFilesResponse.Status;
                        if (!listFilesStatus.Error && listFilesResult != null)
                        {
                            Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(listFilesResult));
                        }
                        else
                        {
                            Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(listFilesStatus));
                        }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetFileUrlBasicUsage(Pubnub pubnub) {
                // snippet.get_file_url_basic_usage
                        PNResult<PNFileUrlResult> getFileUrlResponse = await pubnub.GetFileUrl()
                            .Channel("my_channel")
                            .FileId("d9515cb7-48a7-41a4-9284-f4bf331bc770")
                            .FileName("cat_picture.jpg")
                            .ExecuteAsync();
                        PNFileUrlResult getFileUrlResult = getFileUrlResponse.Result;
                        PNStatus getFileUrlStatus = getFileUrlResponse.Status;
                        if (!getFileUrlStatus.Error && getFileUrlResult != null)
                        {
                            Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(getFileUrlResult));
                        }
                        else
                        {
                            Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(getFileUrlStatus));
                        }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task DownloadFileBasicUsage(Pubnub pubnub, string downloadUrlFileName) {
                // snippet.download_file_basic_usage
                        PNResult<PNDownloadFileResult> fileDownloadResponse = await pubnub.DownloadFile()
                            .Channel("my_channel")
                            .FileId("d9515cb7-48a7-41a4-9284-f4bf331bc770")
                            .FileName("cat_picture.jpg")
                            .ExecuteAsync();
                        PNDownloadFileResult fileDownloadResult = fileDownloadResponse.Result;
                        PNStatus fileDownloadStatus = fileDownloadResponse.Status;
                        if (!fileDownloadStatus.Error && fileDownloadResult != null)
                        {
                            fileDownloadResult.SaveFileToLocal(downloadUrlFileName); //saves to bin folder if no path is provided
                            Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(fileDownloadResult.FileName));
                        }
                        else
                        {
                            Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(fileDownloadStatus));
                        }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task DeleteFileBasicUsage(Pubnub pubnub) {
                // snippet.delete_file_basic_usage
                        PNResult<PNDeleteFileResult> deleteFileResponse = await pubnub.DeleteFile()
                            .Channel("my_channel")
                            .FileId("d9515cb7-48a7-41a4-9284-f4bf331bc770")
                            .FileName("cat_picture.jpg")
                            .ExecuteAsync();
                        PNDeleteFileResult deleteFileResult = deleteFileResponse.Result;
                        PNStatus deleteFileStatus = deleteFileResponse.Status;
                        if (!deleteFileStatus.Error && deleteFileResult != null)
                        {
                            Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(deleteFileResult));
                        }
                        else
                        {
                            Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(deleteFileStatus));
                        }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task PublishFileMessageBasicUsage(Pubnub pubnub) {
                // snippet.publish_file_message_basic_usage
                        PNResult<PNPublishFileMessageResult> publishFileMsgResponse = await pubnub.PublishFileMessage()
                            .Channel("my_channel")
                            .FileId("d9515cb7-48a7-41a4-9284-f4bf331bc770")
                            .FileName("cat_picture.jpg") //checks the bin folder if no path is provided
                            .Message("This is a sample message")
                            .CustomMessageType("file-message")
                            .ExecuteAsync();
                        PNPublishFileMessageResult publishFileMsgResult = publishFileMsgResponse.Result;
                        PNStatus publishFileMsgStatus = publishFileMsgResponse.Status;
                        if (!publishFileMsgStatus.Error && publishFileMsgResult != null)
                        {
                            Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(publishFileMsgResult));
                        }
                        else
                        {
                            Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(publishFileMsgStatus));
                        }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }
    }
}
