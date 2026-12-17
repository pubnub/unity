// snippet.using
using PubnubApi;
using PubnubApi.Unity;

// snippet.end
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.Misc {
    /// <summary>
    /// Live tests of the miscellaneous docs samples (Misc/MiscSample.cs). The live tests keep the Unity client setup of the init
    /// sample and the push payload sample, which makes no request, so its test pins the payload it builds. The encryption and
    /// subscription samples are compiled only, because the C# SDK docs tests run them against the live service.
    /// </summary>
    public class MiscDocsTests : DocsSnippetTest {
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

        private void EncryptBasicUsage() {
                // snippet.encrypt_basic_usage
                string stringToEncrypt = "hello world";
                var crypto = PubnubApi.Security.Crypto.CryptoModule.CreateAesCbcCryptor("test");
                crypto.Encrypt(stringToEncrypt);
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private void EncryptFileBasicUsage() {
                // snippet.encrypt_file_basic_usage
                string source_file = "cat_picture.jpg"; // checks bin folder if no path is provided
                string destination_file = "destination_cat_pic.jpg"; // checks bin folder if no path is provided
                var crypto = PubnubApi.Security.Crypto.CryptoModule.CreateAesCbcCryptor("test");
                crypto.EncryptFile(source_file, destination_file);
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private void EncryptFileBytesBasicUsage() {
                // snippet.encrypt_file_bytes_basic_usage
                byte[] sourceBytes = System.IO.File.ReadAllBytes("cat_picture.jpg"); // checks bin folder if no path is provided
                var crypto = PubnubApi.Security.Crypto.CryptoModule.CreateAesCbcCryptor("test");
                byte[] outputBytes = crypto.Encrypt(sourceBytes);
                System.IO.File.WriteAllBytes("destination_cat_pic.jpg", outputBytes); // checks bin folder if no path is provided
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private void DecryptBasicUsage() {
                    // snippet.decrypt_basic_usage
                    var crypto = PubnubApi.Security.Crypto.CryptoModule.CreateAesCbcCryptor("test");
                    crypto.Decrypt("encryptedString");
                    // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private void DecryptFileBasicUsage() {
                // snippet.decrypt_file_basic_usage
                string source_file = "encrypted_cat_pic.jpg"; // checks bin folder if no path is provided
                string destination_file = "cat_pic_original.jpg"; // checks bin folder if no path is provided
                var crypto = PubnubApi.Security.Crypto.CryptoModule.CreateAesCbcCryptor("test");
                crypto.DecryptFile(source_file, destination_file);
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private void DecryptFileBytesBasicUsage() {
                // snippet.decrypt_file_bytes_basic_usage
                byte[] sourceBytes = System.IO.File.ReadAllBytes("encrypted_cat_pic.jpg"); // checks bin folder if no path is provided
                var crypto = PubnubApi.Security.Crypto.CryptoModule.CreateAesCbcCryptor("test");
                byte[] outputBytes = crypto.Decrypt(sourceBytes);
                System.IO.File.WriteAllBytes("cat_pic_original.jpg", outputBytes); // checks bin folder if no path is provided
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private void DisconnectBasicUsage(Pubnub pubnub) {
                // snippet.disconnect_basic_usage
                pubnub.Disconnect<string>();
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private void GetSubscribedChannelGroupsBasicUsage(Pubnub pubnub) {
                // snippet.get_subscribed_channel_groups_basic_usage
                List<string> groups = pubnub.GetSubscribedChannelGroups();
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private void GetSubscribedChannelsBasicUsage(Pubnub pubnub) {
                // snippet.get_subscribed_channels_basic_usage
                List<string> channels = pubnub.GetSubscribedChannels();
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private void ReconnectBasicUsage(Pubnub pubnub) {
                // snippet.reconnect_basic_usage
                pubnub.Reconnect<string>();
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        [UnityTest]
        public IEnumerator CreatePushPayloadBasicUsage() {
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

                // The sample builds the payload without a request. The payload has one entry for APNS2 and one for FCM.
                Assert.That(payload.Count, Is.EqualTo(2), "the push payload does not have one entry for each push type");
                Assert.That(payload.ContainsKey("pn_apns") && payload.ContainsKey("pn_fcm"), Is.True,
                    "the push payload does not have the pn_apns and pn_fcm entries");

                var apns = (Dictionary<string, object>)payload["pn_apns"];
                var aps = (Dictionary<string, object>)apns["aps"];
                var alert = (Dictionary<string, object>)aps["alert"];
                Assert.That(alert["title"], Is.EqualTo("Game update 49ers touchdown"), "the APNS title is not the documented title");
                Assert.That(alert["body"], Is.EqualTo("The 49ers scored a touchdown"), "the APNS body is not the documented body");
                Assert.That(aps["badge"], Is.EqualTo(2), "the APNS badge is not the documented badge");
                Assert.That((int[])apns["score"], Is.EqualTo(new[] { 7, 0 }), "the APNS custom data is not the documented data");

                var pushSettings = (List<Apns2Data>)apns["pn_push"];
                Assert.That(pushSettings.Count, Is.EqualTo(1), "the APNS2 delivery settings do not hold one entry");
                Assert.That(pushSettings[0].collapseId, Is.EqualTo("invitations"), "the APNS2 collapse id is not the documented id");
                Assert.That(pushSettings[0].targets[0].topic, Is.EqualTo("com.meetings.chat.app"),
                    "the APNS2 target topic is not the documented topic");
                Assert.That(pushSettings[0].targets[0].environment, Is.EqualTo(PubnubApi.Environment.Development),
                    "the APNS2 target environment is not development");

                var fcm = (Dictionary<string, object>)payload["pn_fcm"];
                var fcmData = (Dictionary<string, object>)fcm["data"];
                Assert.That(fcmData["summary"], Is.EqualTo("Game update 49ers touchdown"), "the FCM summary is not the documented title");
                Assert.That((int[])fcmData["score"], Is.EqualTo(new[] { 7, 0 }), "the FCM custom data is not the documented data");
                yield return null;
        }
    }
}
