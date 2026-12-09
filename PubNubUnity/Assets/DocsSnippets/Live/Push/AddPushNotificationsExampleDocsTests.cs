using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.Push {
    /// <summary>
    /// Live test of the whole-file add_device_to_channel sample (Samples/Push/AddPushNotificationsExample.cs). The test puts the
    /// sample on a GameObject with a PNManagerBehaviour that holds the live open keys, waits for both callbacks of the sample,
    /// and checks the FCM device with a separate client.
    /// </summary>
    public class AddPushNotificationsExampleDocsTests : DocsSnippetTest {
        private static readonly TimeSpan EntryTimeout = TimeSpan.FromSeconds(30);

        [UnityTest]
        public IEnumerator AddDeviceToChannelBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // The APNs half of the sample registers the device id of the sample, which is not a device token. The sample logs
                // the outcome of that call with Debug.Log or Debug.LogError, and the test accepts either one as the sample's own
                // output. The error entry is checked below, so the Unity test runner does not fail the test on it.
                LogAssert.ignoreFailingMessages = true;
                Cleanup.AfterTest("reset the log assert", () => {
                    LogAssert.ignoreFailingMessages = false;
                    return Task.CompletedTask;
                });

                var keys = Env.KeysOf(Role.Open);
                var reader = DocsClients.Observer(Role.Open);
                PushSupport.RemoveFcmAfterTest(Resources.GoogleDevice);
                PushSupport.RemoveApnsAfterTest(Resources.AppleDevice);

                var asset = UnityEngine.ScriptableObject.CreateInstance<PNConfigAsset>();
                asset.PublishKey = keys.PublishKey;
                asset.SubscribeKey = keys.SubscribeKey;
                var host = new UnityEngine.GameObject("add_device_to_channel test");
                Cleanup.AfterTest("destroy the add_device_to_channel test objects", () => {
                    UnityEngine.Object.Destroy(host);
                    UnityEngine.Object.Destroy(asset);
                    return Task.CompletedTask;
                });

                // The manager holds the live keys. The sample reads its client from the manager in Start.
                var manager = host.AddComponent<PNManagerBehaviour>();
                manager.pnConfiguration = asset;
                DocsClients.Track(manager.Initialize("docs-snippets-add-push"));

                // The sample's Start runs on the next frame, so the manager is set before the first frame.
                var sample = host.AddComponent<AddPushNotificationsExample>();
                SetSerializedField(sample, "pubnubManager", manager);

                await Wait.Eventually(
                    () => Task.FromResult(Log.Contains("Successfully added FCM notifications.")),
                    logged => logged,
                    "add_device_to_channel logged its FCM success line",
                    EntryTimeout);
                await Wait.Eventually(
                    () => Task.FromResult(Log.Entries.Count(entry => entry.Message.Contains("APNS2 notifications"))),
                    count => count >= 1,
                    "add_device_to_channel reached its APNS2 callback",
                    EntryTimeout);
                Assert.That(Log.Contains("Error adding FCM notifications"), Is.False,
                    "add_device_to_channel logged an FCM error");

                var listed = await Wait.Eventually(
                    () => PushSupport.FcmChannelsAsync(reader, Resources.GoogleDevice),
                    channels => channels.Contains(Resources.Ch1) && channels.Contains(Resources.Ch2)
                        && channels.Contains(Resources.Ch3),
                    "the FCM device after the add_device_to_channel sample",
                    EntryTimeout);
                Assert.That(listed, Is.EquivalentTo(new[] { Resources.Ch1, Resources.Ch2, Resources.Ch3 }),
                    "the FCM device lists channels the sample did not add");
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
