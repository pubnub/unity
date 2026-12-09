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
                var reader = DocsClients.Observer(Role.Open);
                var occupantClient = DocsClients.Observer(Role.Open, Resources.PresenceOccupant);
                var presence = await MessagingSupport.JoinAsync(occupantClient, Resources.CoolChannel);
                await MessagingSupport.WaitForOccupantAsync(reader, Resources.CoolChannel, Resources.PresenceOccupant);

                // The manager holds the live keys. The sample reads its client from the manager in Start.
                var host = SampleHost.Create("here_now_basic_usage test").WithKeys(Role.Open, "docs-snippets-here-now");

                var sample = host.AddSample<HereNowExample>();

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
