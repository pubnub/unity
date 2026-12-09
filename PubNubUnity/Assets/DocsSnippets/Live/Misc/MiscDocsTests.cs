// snippet.using
using PubnubApi;
using PubnubApi.Unity;

// snippet.end
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.Misc {
    /// <summary>
    /// Live tests of the miscellaneous docs samples (Assets/Snippets/Misc/MiscSample.cs). The text between a start marker and
    /// its end marker is the published sample. The arrangement is above it and the assertions below it. The static pubnub field
    /// is the recording client of the open keyset, assigned in SetUp. The file samples read and write files in the working
    /// folder, so the tests create the files they read and delete every file they create.
    /// </summary>
    public class MiscDocsTests : DocsSnippetTest {
        private static readonly TimeSpan EntryTimeout = TimeSpan.FromSeconds(30);

        private const string CatPicture = "cat_picture.jpg";
        private const string EncryptedCatPicture = "encrypted_cat_pic.jpg";
        private const string DestinationCatPicture = "destination_cat_pic.jpg";
        private const string CatPicOriginal = "cat_pic_original.jpg";
        private const string RoundTripCatPicture = "round_trip_cat_pic.jpg";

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
                // Configuration
                PNConfiguration pnConfiguration = new PNConfiguration(new UserId("myUniqueUserId"))
                {
                    SubscribeKey = "demo",
                    PublishKey = "demo",
                    Secure = true
                };

                // Initialize PubNub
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
                Assert.That(pnConfiguration.UserId.ToString(), Is.EqualTo("myUniqueUserId"),
                    "the documented user id is not myUniqueUserId");
                DocsClients.Track(pubnub);

                // The same user id on the live open keyset. Only the keys differ from the documented client.
                var live = DocsClients.Recording(Role.Open, pnConfiguration.UserId.ToString());
                var time = await live.Time().ExecuteAsync();
                Assertions.NoError(time.Status, "time with the live open keys");
                Assertions.Timetoken(time.Result.Timetoken, "time with the live open keys");
            }
        }

        [UnityTest]
        public IEnumerator EncryptBasicUsage() {
            yield return RunAsync().AsCoroutine();

            Task RunAsync() {
                // snippet.encrypt_basic_usage
                string stringToEncrypt = "hello world";
                var crypto = PubnubApi.Security.Crypto.CryptoModule.CreateAesCbcCryptor("test");
                crypto.Encrypt(stringToEncrypt);
                // snippet.end
                // The sample discards the cipher text, so the test encrypts the same string again with the same cryptor and checks
                // that the cipher text decrypts to the input. The cipher key is a documented sample value.
                var cipherText = crypto.Encrypt(stringToEncrypt);
                Assert.That(string.IsNullOrEmpty(cipherText), Is.False, "encrypt_basic_usage produced an empty cipher text");
                Assert.That(cipherText == stringToEncrypt, Is.False, "encrypt_basic_usage returned the input unchanged");
                Assert.That(crypto.Decrypt(cipherText), Is.EqualTo(stringToEncrypt),
                    "the cipher text of encrypt_basic_usage does not decrypt to its input");
                return Task.CompletedTask;
            }
        }

        [UnityTest]
        public IEnumerator EncryptFileBasicUsage() {
            yield return RunAsync().AsCoroutine();

            Task RunAsync() {
                var source = CatPictureBytes();
                System.IO.File.WriteAllBytes(CatPicture, source);
                DeleteFile(DestinationCatPicture);
                Cleanup.AfterTest("encrypt_file_basic_usage files",
                    () => DeleteFiles(CatPicture, DestinationCatPicture, RoundTripCatPicture));

                // snippet.encrypt_file_basic_usage
                string source_file = "cat_picture.jpg"; // checks bin folder if no path is provided
                string destination_file = "destination_cat_pic.jpg"; // checks bin folder if no path is provided
                var crypto = PubnubApi.Security.Crypto.CryptoModule.CreateAesCbcCryptor("test");
                crypto.EncryptFile(source_file, destination_file);
                // snippet.end
                Assert.That(System.IO.File.Exists(DestinationCatPicture), Is.True,
                    "encrypt_file_basic_usage wrote no destination file");
                Assert.That(System.IO.File.ReadAllBytes(DestinationCatPicture).SequenceEqual(source), Is.False,
                    "encrypt_file_basic_usage wrote the picture unencrypted");
                // The sample writes destination_cat_pic.jpg, and decrypt_file_basic_usage reads encrypted_cat_pic.jpg. No sample
                // writes that name, so the two samples do not chain as published. The test pins that the name is absent.
                Assert.That(System.IO.File.Exists(EncryptedCatPicture), Is.False,
                    "encrypt_file_basic_usage wrote encrypted_cat_pic.jpg, so the names of the two samples now match");
                crypto.DecryptFile(DestinationCatPicture, RoundTripCatPicture);
                Assert.That(System.IO.File.ReadAllBytes(RoundTripCatPicture).SequenceEqual(source), Is.True,
                    "the destination file of encrypt_file_basic_usage does not decrypt to the picture");
                return Task.CompletedTask;
            }
        }

        [UnityTest]
        public IEnumerator EncryptFileBytesBasicUsage() {
            yield return RunAsync().AsCoroutine();

            Task RunAsync() {
                var source = CatPictureBytes();
                System.IO.File.WriteAllBytes(CatPicture, source);
                DeleteFile(DestinationCatPicture);
                Cleanup.AfterTest("encrypt_file_bytes_basic_usage files", () => DeleteFiles(CatPicture, DestinationCatPicture));

                // snippet.encrypt_file_bytes_basic_usage
                byte[] sourceBytes = System.IO.File.ReadAllBytes("cat_picture.jpg"); // checks bin folder if no path is provided
                var crypto = PubnubApi.Security.Crypto.CryptoModule.CreateAesCbcCryptor("test");
                byte[] outputBytes = crypto.Encrypt(sourceBytes);
                System.IO.File.WriteAllBytes("destination_cat_pic.jpg", outputBytes); // checks bin folder if no path is provided
                // snippet.end
                Assert.That(sourceBytes.SequenceEqual(source), Is.True, "the sample read other bytes than the picture");
                Assert.That(System.IO.File.ReadAllBytes(DestinationCatPicture).SequenceEqual(outputBytes), Is.True,
                    "the destination file does not hold the encrypted bytes the sample returned");
                Assert.That(outputBytes.SequenceEqual(source), Is.False,
                    "encrypt_file_bytes_basic_usage returned the picture unencrypted");
                Assert.That(crypto.Decrypt(outputBytes).SequenceEqual(source), Is.True,
                    "the bytes of encrypt_file_bytes_basic_usage do not decrypt to the picture");
                return Task.CompletedTask;
            }
        }

        [UnityTest]
        public IEnumerator DecryptBasicUsage() {
            yield return RunAsync().AsCoroutine();

            Task RunAsync() {
                // The sample passes the placeholder text "encryptedString", which is not cipher text, so the decrypt throws. The
                // test pins the exception: a PNException with the generic decrypt message of the cryptor.
                var thrown = Assert.Throws<PNException>(() => {
                    // snippet.decrypt_basic_usage
                    var crypto = PubnubApi.Security.Crypto.CryptoModule.CreateAesCbcCryptor("test");
                    crypto.Decrypt("encryptedString");
                    // snippet.end
                });
                Assert.That(thrown.Message, Is.EqualTo("Decrypt Error"),
                    "decrypt_basic_usage did not fail with the documented placeholder error");
                return Task.CompletedTask;
            }
        }

        [UnityTest]
        public IEnumerator DecryptFileBasicUsage() {
            yield return RunAsync().AsCoroutine();

            Task RunAsync() {
                // The decrypt sample reads encrypted_cat_pic.jpg, which no published encrypt sample writes. The test writes that file
                // with the same key, so the decrypt sample has its input.
                var picture = CatPictureBytes();
                System.IO.File.WriteAllBytes(CatPicture, picture);
                DeleteFile(EncryptedCatPicture);
                DeleteFile(CatPicOriginal);
                Cleanup.AfterTest("decrypt_file_basic_usage files",
                    () => DeleteFiles(CatPicture, EncryptedCatPicture, CatPicOriginal));
                PubnubApi.Security.Crypto.CryptoModule.CreateAesCbcCryptor("test").EncryptFile(CatPicture, EncryptedCatPicture);

                // snippet.decrypt_file_basic_usage
                string source_file = "encrypted_cat_pic.jpg"; // checks bin folder if no path is provided
                string destination_file = "cat_pic_original.jpg"; // checks bin folder if no path is provided
                var crypto = PubnubApi.Security.Crypto.CryptoModule.CreateAesCbcCryptor("test");
                crypto.DecryptFile(source_file, destination_file);
                // snippet.end
                Assert.That(System.IO.File.ReadAllBytes(EncryptedCatPicture).SequenceEqual(picture), Is.False,
                    "the file the decrypt sample reads holds the picture unencrypted");
                Assert.That(System.IO.File.ReadAllBytes(CatPicOriginal).SequenceEqual(picture), Is.True,
                    "decrypt_file_basic_usage did not restore the picture from destination_cat_pic.jpg");
                return Task.CompletedTask;
            }
        }

        [UnityTest]
        public IEnumerator DecryptFileBytesBasicUsage() {
            yield return RunAsync().AsCoroutine();

            Task RunAsync() {
                // The decrypt sample reads encrypted_cat_pic.jpg, which no published encrypt sample writes. The test writes that file
                // with the same key, so the decrypt sample has its input.
                var picture = CatPictureBytes();
                System.IO.File.WriteAllBytes(CatPicture, picture);
                DeleteFile(EncryptedCatPicture);
                DeleteFile(CatPicOriginal);
                Cleanup.AfterTest("decrypt_file_bytes_basic_usage files",
                    () => DeleteFiles(CatPicture, EncryptedCatPicture, CatPicOriginal));
                PubnubApi.Security.Crypto.CryptoModule.CreateAesCbcCryptor("test").EncryptFile(CatPicture, EncryptedCatPicture);

                // snippet.decrypt_file_bytes_basic_usage
                byte[] sourceBytes = System.IO.File.ReadAllBytes("encrypted_cat_pic.jpg"); // checks bin folder if no path is provided
                var crypto = PubnubApi.Security.Crypto.CryptoModule.CreateAesCbcCryptor("test");
                byte[] outputBytes = crypto.Decrypt(sourceBytes);
                System.IO.File.WriteAllBytes("cat_pic_original.jpg", outputBytes); // checks bin folder if no path is provided
                // snippet.end
                Assert.That(sourceBytes.SequenceEqual(picture), Is.False,
                    "the file the decrypt sample reads holds the picture unencrypted");
                Assert.That(System.IO.File.ReadAllBytes(CatPicOriginal).SequenceEqual(picture), Is.True,
                    "decrypt_file_bytes_basic_usage did not restore the picture from destination_cat_pic.jpg");
                return Task.CompletedTask;
            }
        }

        [UnityTest]
        public IEnumerator DisconnectBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await MiscSubscriptions.SubscribeAsync(pubnub, new[] { Resources.MiscChannel }, Array.Empty<string>());
                var disconnected = MiscSubscriptions.Expect(
                    pubnub,
                    status => status.Category == PNStatusCategory.PNDisconnectedCategory,
                    EntryTimeout);

#pragma warning disable CS4014
                // snippet.disconnect_basic_usage
                pubnub.Disconnect<string>();
                // snippet.end
#pragma warning restore CS4014

                var status = await disconnected;
                Assert.That(status.Category, Is.EqualTo(PNStatusCategory.PNDisconnectedCategory),
                    "disconnect_basic_usage did not report the disconnected status");
            }
        }

        [UnityTest]
        public IEnumerator GetSubscribedChannelGroupsBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // The client also subscribes to a channel. A subscription to a channel group alone reports no connected status on
                // a fresh client, so the expectation covers the channel and the group.
                await MiscSubscriptions.SubscribeAsync(pubnub, new[] { Resources.MiscChannel }, new[] { Resources.Cg1 });

                // snippet.get_subscribed_channel_groups_basic_usage
                List<string> groups = pubnub.GetSubscribedChannelGroups();
                // snippet.end
                Assert.That(groups.Contains(Resources.Cg1), Is.True,
                    "get_subscribed_channel_groups_basic_usage did not list the subscribed channel group");
            }
        }

        [UnityTest]
        public IEnumerator GetSubscribedChannelsBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await MiscSubscriptions.SubscribeAsync(pubnub, new[] { Resources.MiscChannel }, Array.Empty<string>());

                // snippet.get_subscribed_channels_basic_usage
                List<string> channels = pubnub.GetSubscribedChannels();
                // snippet.end
                Assert.That(channels.Contains(Resources.MiscChannel), Is.True,
                    "get_subscribed_channels_basic_usage did not list the subscribed channel");
            }
        }

        [UnityTest]
        public IEnumerator ReconnectBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await MiscSubscriptions.SubscribeAsync(pubnub, new[] { Resources.MiscChannel }, Array.Empty<string>());
                await pubnub.Disconnect<string>();
                var connected = MiscSubscriptions.ExpectConnected(
                    pubnub,
                    new[] { Resources.MiscChannel },
                    Array.Empty<string>(),
                    EntryTimeout);

#pragma warning disable CS4014
                // snippet.reconnect_basic_usage
                pubnub.Reconnect<string>();
                // snippet.end
#pragma warning restore CS4014

                var status = await connected;
                Assert.That(status.Error, Is.False, "reconnect_basic_usage reported an error status");
                Assert.That(MiscSubscriptions.IsConnectedLike(status), Is.True,
                    "reconnect_basic_usage did not reconnect the channel");
            }
        }

        [UnityTest]
        public IEnumerator CreatePushPayloadBasicUsage() {
            yield return RunAsync().AsCoroutine();

            Task RunAsync() {
                // snippet.create_push_payload_basic_usage
                // APNS2 specific delivery settings
                Apns2Data apns2Data = new Apns2Data
                {
                    collapseId = "invitations",
                    targets = new List<PushTarget>
                    {
                        new PushTarget
                        {
                            topic = "com.meetings.chat.app",
                            environment = PubnubApi.Environment.Development
                        }
                    }
                };

                // Extra data for each push type
                Dictionary<PNPushType, Dictionary<string, object>> customData = new Dictionary<PNPushType, Dictionary<string, object>>
                {
                    { PNPushType.APNS2, new Dictionary<string, object> { { "score", new int[] { 7, 0 } } } },
                    { PNPushType.FCM, new Dictionary<string, object> { { "score", new int[] { 7, 0 } } } }
                };

                Dictionary<string, object> payload = new MobilePushHelper()
                    .PushTypeSupport(new PNPushType[] { PNPushType.APNS2, PNPushType.FCM })
                    .Title("Game update 49ers touchdown")
                    .Body("The 49ers scored a touchdown")
                    .Badge(2)
                    .Apns2Data(new List<Apns2Data> { apns2Data })
                    .Custom(customData)
                    .GetPayload();
                // snippet.end
                // The payload carries the title, the body and the APNS2 topic of the sample. The sample sends no request.
                var json = pubnub.JsonPluggableLibrary.SerializeToJsonString(payload);
                Assert.That(json.Contains("Game update 49ers touchdown"), Is.True,
                    "create_push_payload_basic_usage did not carry the title");
                Assert.That(json.Contains("The 49ers scored a touchdown"), Is.True,
                    "create_push_payload_basic_usage did not carry the body");
                Assert.That(json.Contains("com.meetings.chat.app"), Is.True,
                    "create_push_payload_basic_usage did not carry the APNS2 topic");
                return Task.CompletedTask;
            }
        }

        private static byte[] CatPictureBytes() {
            // A fixed pattern stands in for the picture. The samples encrypt any bytes, so the content only has to be the same
            // on both sides of the round trip.
            var bytes = new byte[4096];
            for (var i = 0; i < bytes.Length; i++) {
                bytes[i] = (byte)(i * 31 + 7);
            }

            return bytes;
        }

        private static void DeleteFile(string name) {
            if (System.IO.File.Exists(name)) {
                System.IO.File.Delete(name);
            }
        }

        private static Task DeleteFiles(params string[] names) {
            foreach (var name in names) {
                DeleteFile(name);
            }

            return Task.CompletedTask;
        }
    }
}
