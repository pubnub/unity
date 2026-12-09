using System;
using System.Collections;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace PubnubApi.Unity.DocsSnippets.Live.Presence {
    /// <summary>
    /// Live test of the whole-file here_now_basic_usage sample (Samples/Presence/HereNowExample.cs). The test puts the sample on
    /// a GameObject with a PNManagerBehaviour that holds the live open keys, with an occupant joined on coolChannel, and checks
    /// the lines the sample logs.
    /// </summary>
    public class HereNowExampleDocsTests : DocsSnippetTest {
        [UnityTest]
        public IEnumerator HereNowExampleRuns() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var keys = Env.KeysOf(Role.Open);
                var reader = DocsClients.Observer(Role.Open);
                var occupantClient = DocsClients.Observer(Role.Open, Resources.PresenceOccupant);
                var presence = await MessagingSupport.JoinAsync(occupantClient, Resources.CoolChannel);
                await MessagingSupport.WaitForOccupantAsync(reader, Resources.CoolChannel, Resources.PresenceOccupant);

                var asset = UnityEngine.ScriptableObject.CreateInstance<PNConfigAsset>();
                asset.PublishKey = keys.PublishKey;
                asset.SubscribeKey = keys.SubscribeKey;
                var host = new UnityEngine.GameObject("here_now_basic_usage test");
                Cleanup.AfterTest("destroy the here_now_basic_usage test objects", () => {
                    UnityEngine.Object.Destroy(host);
                    UnityEngine.Object.Destroy(asset);
                    return Task.CompletedTask;
                });

                // The manager holds the live keys. The sample reads its client from the manager in Start.
                var manager = host.AddComponent<PNManagerBehaviour>();
                manager.pnConfiguration = asset;
                DocsClients.Track(manager.Initialize("docs-snippets-here-now"));

                var sample = host.AddComponent<HereNowExample>();
                MessagingSupport.SetSerializedField(sample, "pubnubManager", manager);

                // The sample walks a dictionary, so the order of the channel lines is not fixed. The test checks for the line only.
                await Wait.Eventually(
                    () => Task.FromResult(Log.Contains("channel: " + Resources.CoolChannel)),
                    found => found,
                    "here_now_basic_usage channel line",
                    timeout: MessagingSupport.ReceiveTimeout);
                await Wait.Eventually(
                    () => Task.FromResult(Log.Contains("uuid: " + Resources.PresenceOccupant)),
                    found => found,
                    "here_now_basic_usage uuid line",
                    timeout: MessagingSupport.ReceiveTimeout);
                Assertions.NoErrorLogged(Log);
                presence.Stop();
            }
        }
    }
}
