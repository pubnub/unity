using System;
using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace PubnubApi.Unity.DocsSnippets.Live.Push {
    /// <summary>
    /// Live tests of the push docs samples (Assets/Snippets/Push/PushSample.cs). The text between a start marker and its end
    /// marker is the published sample. The arrangement is above it and the assertions below it. The static pubnub field is the
    /// recording client of the open keyset, assigned in SetUp, so the samples that use the shared client send their requests
    /// with the live keys. The samples print each result with Debug.Log, so the tests read the console for the results.
    /// </summary>
    public class PushDocsTests : DocsSnippetTest {
        private static readonly TimeSpan EntryTimeout = TimeSpan.FromSeconds(30);

        private static Pubnub pubnub;

        [SetUp]
        public void SetUp() {
            pubnub = DocsClients.Recording(Role.Open);
        }

        [UnityTest]
        public IEnumerator PubnubInit() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // snippet.pubnub_init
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
        public IEnumerator ListChannelsForDeviceBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var reader = DocsClients.Observer(Role.Open);
                await PushSupport.AddFcmAsync(pubnub, Resources.GoogleDevice, Resources.Ch1, Resources.Ch2, Resources.Ch3);
                await Wait.Eventually(
                    () => PushSupport.FcmChannelsAsync(reader, Resources.GoogleDevice),
                    listed => listed.Contains(Resources.Ch1) && listed.Contains(Resources.Ch2) && listed.Contains(Resources.Ch3),
                    "the FCM device before the list sample",
                    EntryTimeout);

                // snippet.list_channels_for_device_basic_usage
                // for FCM/GCM
                pubnub.AuditPushChannelProvisions()
                    .DeviceId("googleDevice")
                    .PushType(PNPushType.FCM)
                    .Execute(new PNPushListProvisionsResultExt((r, s) =>
                    {
                        Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(r));
                    }));

                // for APNS2
                pubnub.AuditPushChannelProvisions()
                    .DeviceId("appleDevice")
                    .PushType(PNPushType.APNS2)
                    .Topic("myapptopic")
                    .Environment(PushEnvironment.Development)
                    .Execute(new PNPushListProvisionsResultExt((r, s) =>
                    {
                        Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(r));
                    }));
                // snippet.end
                // The two callbacks print one result each, and the FCM result lists the three channels that were added.
                await Wait.Eventually(
                    () => Task.FromResult(CallbackLines()),
                    count => count >= 2,
                    "the two list callbacks of the sample",
                    EntryTimeout);
                Assert.That(
                    Log.Entries.Any(entry => entry.Message.Contains("\"ch1\"") && entry.Message.Contains("\"ch2\"")
                        && entry.Message.Contains("\"ch3\"")),
                    Is.True,
                    "the list sample did not print the FCM device with its three channels");
            }
        }

        [UnityTest]
        public IEnumerator RemoveDeviceFromChannelBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var reader = DocsClients.Observer(Role.Open);
                await PushSupport.AddFcmAsync(pubnub, Resources.GoogleDevice, Resources.Ch1, Resources.Ch2, Resources.Ch3);
                await Wait.Eventually(
                    () => PushSupport.FcmChannelsAsync(reader, Resources.GoogleDevice),
                    listed => listed.Contains(Resources.Ch1) && listed.Contains(Resources.Ch2) && listed.Contains(Resources.Ch3),
                    "the FCM device before the remove sample",
                    EntryTimeout);

                // snippet.remove_device_from_channel_basic_usage
                // for FCM/GCM
                pubnub.RemovePushNotificationsFromChannels()
                    .DeviceId("googleDevice")
                    .Channels(new string[] {
                        "ch1",
                        "ch2",
                        "ch3"
                    })
                    .PushType(PNPushType.FCM)
                    .Execute(new PNPushRemoveChannelResultExt((r, s) =>
                    {
                        Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(r));
                    }));

                // for APNS2
                pubnub.RemovePushNotificationsFromChannels()
                    .DeviceId("appleDevice")
                    .Channels(new string[] {
                        "ch1",
                        "ch2",
                        "ch3"
                    })
                    .PushType(PNPushType.APNS2)
                    .Topic("myapptopic")
                    .Environment(PushEnvironment.Development)
                    .Execute(new PNPushRemoveChannelResultExt((r, s) =>
                    {
                        Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(r));
                    }));
                // snippet.end
                await Wait.Eventually(
                    () => Task.FromResult(CallbackLines()),
                    count => count >= 2,
                    "the two remove callbacks of the sample",
                    EntryTimeout);
                var fcmChannels = await Wait.Eventually(
                    () => PushSupport.FcmChannelsAsync(reader, Resources.GoogleDevice),
                    channels => channels.Length == 0,
                    "the FCM device after the remove sample",
                    EntryTimeout);
                Assert.That(fcmChannels, Is.Empty, "the FCM device still lists channels after the remove sample");
            }
        }

        [UnityTest]
        public IEnumerator RemoveAllPushNotificationsBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var reader = DocsClients.Observer(Role.Open);
                await PushSupport.AddFcmAsync(pubnub, Resources.GoogleDevice, Resources.Ch1, Resources.Ch2, Resources.Ch3);
                await Wait.Eventually(
                    () => PushSupport.FcmChannelsAsync(reader, Resources.GoogleDevice),
                    listed => listed.Contains(Resources.Ch1) && listed.Contains(Resources.Ch2) && listed.Contains(Resources.Ch3),
                    "the FCM device before the remove all sample",
                    EntryTimeout);

                // snippet.remove_all_push_notifications_basic_usage
                // for FCM/GCM
                pubnub.RemoveAllPushNotificationsFromDeviceWithPushToken()
                    .DeviceId("googleDevice")
                    .PushType(PNPushType.FCM)
                    .Execute(new PNPushRemoveAllChannelsResultExt((r, s) => {
                        Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(r));
                    }));

                // for APNS2
                pubnub.RemoveAllPushNotificationsFromDeviceWithPushToken()
                    .DeviceId("appleDevice")
                    .PushType(PNPushType.APNS2)
                    .Topic("myapptopic")
                    .Environment(PushEnvironment.Development)
                    .Execute(new PNPushRemoveAllChannelsResultExt((r, s) => {
                        Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(r));
                    }));
                // snippet.end
                await Wait.Eventually(
                    () => Task.FromResult(CallbackLines()),
                    count => count >= 2,
                    "the two remove all callbacks of the sample",
                    EntryTimeout);
                var fcmChannels = await Wait.Eventually(
                    () => PushSupport.FcmChannelsAsync(reader, Resources.GoogleDevice),
                    channels => channels.Length == 0,
                    "the FCM device after the remove all sample",
                    EntryTimeout);
                Assert.That(fcmChannels, Is.Empty, "the FCM device still lists channels after the remove all sample");
            }
        }

        /// <summary>
        /// Counts the console lines that hold a serialized result of a sample callback: a JSON object, or null when the result is
        /// missing. Other lines, such as the janitor summary, do not count.
        /// </summary>
        private int CallbackLines() {
            return Log.Entries.Count(entry => entry.Message.StartsWith("{", StringComparison.Ordinal) || entry.Message == "null");
        }
    }
}
