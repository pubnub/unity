using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.MessageActions {
    /// <summary>
    /// Live test of the whole-file add_message_action_basic_usage sample (Samples/MessageActions/AddMessageActionExample.cs).
    /// The test publishes a message, puts the sample on a GameObject with a PNManagerBehaviour that holds the live open
    /// keys, and points the sample at the published timetoken. It then waits for the sample to log its success and checks
    /// the action on the message with a separate client.
    /// </summary>
    public class AddMessageActionExampleDocsTests : DocsSnippetTest {
        [UnityTest]
        public IEnumerator AddMessageActionBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var keys = Env.KeysOf(Role.Open);
                var reader = DocsClients.Observer(Role.Open);
                var published = await reader.Publish().Channel(Resources.MyChannel).Message("hello").ExecuteAsync();
                Assertions.NoError(published.Status, "publish the message the sample adds an action to");
                Assertions.Timetoken(published.Result.Timetoken, "publish the message the sample adds an action to");
                var messageTimetoken = published.Result.Timetoken;

                var asset = UnityEngine.ScriptableObject.CreateInstance<PNConfigAsset>();
                asset.PublishKey = keys.PublishKey;
                asset.SubscribeKey = keys.SubscribeKey;
                var host = new UnityEngine.GameObject("add_message_action_basic_usage test");
                Cleanup.AfterTest("destroy the add_message_action_basic_usage test objects", () => {
                    UnityEngine.Object.Destroy(host);
                    UnityEngine.Object.Destroy(asset);
                    return Task.CompletedTask;
                });

                // The manager holds the live keys. The sample reads its client from the manager in Start.
                var manager = host.AddComponent<PNManagerBehaviour>();
                manager.pnConfiguration = asset;
                DocsClients.Track(manager.Initialize("docs-snippets-message-action"));

                // The sample's Start runs on the next frame, so the fields are set before the first frame.
                var sample = host.AddComponent<AddMessageActionExample>();
                SetSerializedField(sample, "pubnubManager", manager);
                SetSerializedField(sample, "channelId", Resources.MyChannel);
                SetSerializedField(sample, "messageTimetoken", messageTimetoken);

                await Wait.Eventually(
                    () => Task.FromResult(Log.Contains("Successfully added message action")),
                    logged => logged,
                    "add_message_action_basic_usage logged its success line",
                    TimeSpan.FromSeconds(30));
                Assertions.NoErrorLogged(Log);

                var listed = await Wait.Eventually(
                    () => MessageActionsSupport.ListedActionsAsync(reader),
                    actions => actions.Any(item => item.MessageTimetoken == messageTimetoken
                        && item.Action?.Value == "smiley_face"),
                    "the action the sample added",
                    TimeSpan.FromSeconds(30));
                Assert.That(listed.Any(item => item.MessageTimetoken == messageTimetoken && item.Action?.Value == "smiley_face"),
                    Is.True, "the channel does not list the sample action on the message the test published");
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
