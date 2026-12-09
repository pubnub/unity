// snippet.using
using PubnubApi;
using PubnubApi.Unity;

// snippet.end
using Debug = UnityEngine.Debug;
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.Files {
    /// <summary>
    /// Live tests of the files docs samples (Assets/Snippets/Files/FilesSample.cs). The text between a start marker and its
    /// end marker is the published sample. The arrangement is above it and the assertions below it. The static pubnub
    /// field is the recording client of the open keyset, assigned in SetUp, so the samples send their requests with the
    /// live keys.
    /// The samples use a file id that the server never issues, so each of them is pinned to the answer its reader gets,
    /// and a live copy runs the same call with the id of a file the test uploaded.
    /// </summary>
    public class FilesDocsTests : DocsSnippetTest {
        private static readonly TimeSpan RecordTimeout = TimeSpan.FromSeconds(15);

        /// <summary>The file id the samples use. The server issues random ids, so no upload of the tests gets this one.</summary>
        private const string SampleFileId = "d9515cb7-48a7-41a4-9284-f4bf331bc770";

        private static Pubnub pubnub;

        [SetUp]
        public void SetUp() {
            pubnub = DocsClients.Recording(Role.Open);
        }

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

        [UnityTest]
        public IEnumerator ListFilesBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var observer = DocsClients.Observer(Role.Open);
                var uploadedId = await FilesSupport.UploadFixtureAsync(observer, FilesSupport.SampleFileName);
                await FilesSupport.WaitListedAsync(observer, uploadedId);
                var mark = recorder.Mark();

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

                var listCall = await recorder.WaitFor(PNOperationType.PNListFilesOperation, RecordTimeout, mark);
                Assertions.RecordedOk(listCall, "list_files_basic_usage list");
                Assertions.NoError(listFilesResponse.Status, "list_files_basic_usage list");
                Assertions.NoErrorLogged(Log);
                Assert.That(listFilesResponse.Result?.FilesList?.Any(file => file.Id == uploadedId) == true, Is.True,
                    "the listing of the sample channel does not hold the uploaded file");
            }
        }

        [UnityTest]
        public IEnumerator GetFileUrlBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var observer = DocsClients.Observer(Role.Open);
                var uploadedId = await FilesSupport.UploadFixtureAsync(observer, FilesSupport.SampleFileName);
                using var http = new HttpClient();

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

                // The URL is built without a request, so the sample succeeds and hands out a URL for the fixed id. Opening
                // that URL is refused, because no upload has that id.
                Assertions.NoError(getFileUrlResponse.Status, "get_file_url_basic_usage");
                var sampleUrl = getFileUrlResponse.Result?.Url ?? string.Empty;
                Assert.That(sampleUrl.Contains(SampleFileId), Is.True,
                    "the URL of the sample does not name the sample file id");
                using (var refused = await http.GetAsync(sampleUrl)) {
                    Assert.That((int)refused.StatusCode, Is.EqualTo(404),
                        "the URL of the sample file id was not refused with 404");
                }

                // The live copy: the URL of the uploaded file serves the bytes the test uploaded.
                var liveUrl = await observer.GetFileUrl()
                    .Channel(Resources.MyChannel)
                    .FileId(uploadedId)
                    .FileName(FilesSupport.SampleFileName)
                    .ExecuteAsync();
                Assertions.NoError(liveUrl.Status, "file url of the uploaded file");
                using var served = await http.GetAsync(liveUrl.Result.Url);
                Assert.That((int)served.StatusCode, Is.EqualTo(200), "the URL of the uploaded file was not served");
                var servedBytes = await served.Content.ReadAsByteArrayAsync();
                Assert.That(servedBytes.SequenceEqual(FilesSupport.FixtureBytes), Is.True,
                    "the URL of the uploaded file does not serve the uploaded bytes");
            }
        }

        [UnityTest]
        public IEnumerator DownloadFileBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var observer = DocsClients.Observer(Role.Open);
                var destination = FilesSupport.TemporaryPath(FilesSupport.SampleFileName);
                var mark = recorder.Mark();
                // The sample's destination is a parameter of its method. The sample is written in this test's body, so the
                // same name is a local that holds the destination.
                string downloadUrlFileName = destination;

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

                // The sample saves the file only when the download succeeds, so the call with the fixed id leaves no file.
                var downloadCall = await recorder.WaitFor(PNOperationType.PNDownloadFileOperation, RecordTimeout, mark);
                Assert.That(downloadCall.StatusCode, Is.EqualTo(404),
                    "the download of the sample file id was not refused with 404");
                Assert.That(File.Exists(destination), Is.False, "the sample wrote a file for the fixed id");

                // The live copy downloads the uploaded file with its real id and saves it.
                var uploadedId = await FilesSupport.UploadFixtureAsync(observer, FilesSupport.SampleFileName);
                var live = await observer.DownloadFile()
                    .Channel(Resources.MyChannel)
                    .FileId(uploadedId)
                    .FileName(FilesSupport.SampleFileName)
                    .ExecuteAsync();
                Assertions.NoError(live.Status, "download of the uploaded file");
                Assert.That(live.Result.SaveFileToLocal(destination), Is.True, "the downloaded file was not saved");
                Assert.That(File.ReadAllBytes(destination).SequenceEqual(FilesSupport.FixtureBytes), Is.True,
                    "the saved file does not hold the uploaded bytes");
            }
        }

        [UnityTest]
        public IEnumerator DeleteFileBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var observer = DocsClients.Observer(Role.Open);
                var uploadedId = await FilesSupport.UploadFixtureAsync(observer, FilesSupport.SampleFileName);
                await FilesSupport.WaitListedAsync(observer, uploadedId);
                var mark = recorder.Mark();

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

                // The server answers the delete of an id it never issued with success, and it removes nothing: the uploaded
                // file, which has another id, stays.
                var deleteCall = await recorder.WaitFor(PNOperationType.PNDeleteFileOperation, RecordTimeout, mark);
                Assertions.RecordedOk(deleteCall, "delete_file_basic_usage delete");
                Assertions.NoError(deleteFileResponse.Status, "delete of the sample file id");
                Assert.That(deleteFileResponse.Status.StatusCode, Is.EqualTo(200),
                    "the delete of the sample file id did not answer 200");
                var stillListed = await FilesSupport.ListedIdsAsync(observer);
                Assert.That(stillListed.Contains(uploadedId), Is.True, "the refused delete removed the uploaded file");

                // The live copy deletes the uploaded file with its real id.
                var removed = await observer.DeleteFile()
                    .Channel(Resources.MyChannel)
                    .FileId(uploadedId)
                    .FileName(FilesSupport.SampleFileName)
                    .ExecuteAsync();
                Assertions.NoError(removed.Status, "delete of the uploaded file");
                await Wait.Eventually(
                    () => FilesSupport.ListedIdsAsync(observer),
                    ids => !ids.Contains(uploadedId),
                    "uploaded file removed from the listing",
                    TimeSpan.FromSeconds(30));
            }
        }

        [UnityTest]
        public IEnumerator PublishFileMessageBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var observer = DocsClients.Observer(Role.Open);
                var uploadedId = await FilesSupport.UploadFixtureAsync(observer, FilesSupport.SampleFileName);
                await FilesSupport.WaitListedAsync(observer, uploadedId);
                var mark = recorder.Mark();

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

                // Observed: the server accepts a file message for a file id it never issued. The publish answers HTTP 200 and
                // returns a published message, so the file message is stored and sent to subscribers. The SDK also flags that
                // success as an error (PublishFileMessage.cs:198 and Builder/StatusBuilder.cs:31), so the sample's error flag is
                // true while the message was published.
                var publishCall = await recorder.WaitFor(PNOperationType.PNPublishFileMessageOperation, RecordTimeout, mark);
                Assert.That(publishFileMsgResponse.Status.Error, Is.True,
                    "the publish of the sample file message no longer reports the error flag that the SDK sets on a successful file publish");
                Assert.That(publishFileMsgResponse.Status.Category, Is.EqualTo(PNStatusCategory.PNAcknowledgmentCategory),
                    "the publish of the sample file message did not report the acknowledgment category");
                Assert.That(publishFileMsgResponse.Status.StatusCode, Is.EqualTo(200),
                    "the publish of the sample file message did not answer 200");
                Assert.That(publishFileMsgResponse.Result, Is.Not.Null,
                    "the server did not publish the file message for the sample file id");
                Assertions.Timetoken(publishFileMsgResponse.Result.Timetoken, "publish of the sample file message");
                Assert.That(publishCall.StatusCode, Is.EqualTo(200),
                    "the publish of the sample file message was not answered with 200");

                // The live copy publishes a file message for the uploaded file, and a subscriber receives it.
                var watch = await FilesSupport.FileWatch.StartAsync(observer, Resources.MyChannel);
                var live = await observer.PublishFileMessage()
                    .Channel(Resources.MyChannel)
                    .FileId(uploadedId)
                    .FileName(FilesSupport.SampleFileName)
                    .Message("This is a sample message")
                    .ExecuteAsync();
                // The same SDK flag as the sample's publish: a successful file publish reports an error. When the SDK is fixed,
                // the Error assertion fails: flip it to false, and then this is a plain success check.
                Assert.That(live.Status.Error, Is.True,
                    "the file publish no longer reports the error flag that the SDK sets on a successful file publish");
                Assert.That(live.Status.Category, Is.EqualTo(PNStatusCategory.PNAcknowledgmentCategory),
                    "the file publish did not report the acknowledgment category");
                Assert.That(live.Result, Is.Not.Null, "the file message of the uploaded file was not published");
                Assertions.Timetoken(live.Result.Timetoken, "publish of the file message of the uploaded file");
                var received = await watch.NextFileAsync(file => file.File?.Id == uploadedId);
                Assert.That(received.Channel, Is.EqualTo(Resources.MyChannel),
                    "the file message arrived on another channel");
            }
        }
    }
}
