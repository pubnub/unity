using System;
using System.Linq;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Device registration helpers for the push docs tests. The samples use the device ids of Resources, so the tests arrange
    /// and read the same registrations under the same ids.
    /// </summary>
    public static class PushSupport {
        /// <summary>
        /// Adds channels to an FCM device on the client, then checks that the add succeeded. The device's FCM registrations are
        /// removed at the end of the test.
        /// </summary>
        public static async Task AddFcmAsync(Pubnub client, string device, params string[] channels) {
            RemoveFcmAfterTest(device);
            var added = await Retry.Transient(
                () => client.AddPushNotificationsOnChannels()
                    .PushType(PNPushType.FCM)
                    .Channels(channels)
                    .DeviceId(device)
                    .ExecuteAsync(),
                "add push channels to " + device);
            Assertions.NoError(added.Status, "arrange the FCM registration of " + device);
        }

        /// <summary>Registers the removal of the FCM registrations of a device for the end of the test.</summary>
        public static void RemoveFcmAfterTest(string device) {
            var admin = DocsClients.Observer(Role.Open);
            Cleanup.AfterTest("remove the FCM registrations of " + device, async () => {
                var removed = await admin.RemoveAllPushNotificationsFromDeviceWithPushToken()
                    .PushType(PNPushType.FCM)
                    .DeviceId(device)
                    .ExecuteAsync();
                return removed.Status;
            });
        }

        /// <summary>Registers the removal of the APNs2 registrations of a device, in the development environment of PushTopic, for the end of the test.</summary>
        public static void RemoveApnsAfterTest(string device) {
            var admin = DocsClients.Observer(Role.Open);
            Cleanup.AfterTest("remove the APNs2 registrations of " + device, async () => {
                var removed = await admin.RemoveAllPushNotificationsFromDeviceWithPushToken()
                    .PushType(PNPushType.APNS2)
                    .DeviceId(device)
                    .Topic(Resources.PushTopic)
                    .Environment(PushEnvironment.Development)
                    .ExecuteAsync();
                return removed.Status;
            });
        }

        /// <summary>The channels an FCM device is registered on. Throws when the request fails.</summary>
        public static async Task<string[]> FcmChannelsAsync(Pubnub reader, string device) {
            var result = await reader.AuditPushChannelProvisions()
                .DeviceId(device)
                .PushType(PNPushType.FCM)
                .ExecuteAsync();
            if (result.Status.Error) {
                throw new InvalidOperationException(
                    "audit push channels of " + device + " failed: category " + result.Status.Category
                        + ", status " + result.Status.StatusCode);
            }

            return result.Result?.Channels?.ToArray() ?? Array.Empty<string>();
        }
    }
}
