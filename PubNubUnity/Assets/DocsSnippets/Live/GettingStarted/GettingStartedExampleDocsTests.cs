using System;
using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;
using Resources = PubnubApi.Unity.DocsSnippets.Support.Resources;

namespace PubnubApi.Unity.DocsSnippets.Live.GettingStarted {
    /// <summary>
    /// Live test of the whole-file getting_started_full sample (Samples/GettingStarted/GettingStartedExample.cs). The sample
    /// initializes in Awake, so the test builds its GameObject inactive, sets the config asset that holds the live open keys,
    /// and activates the GameObject. The test then waits for the sample's connected status and checks that its publish is
    /// stored on the channel the sample subscribes to.
    /// </summary>
    public class GettingStartedExampleDocsTests : DocsSnippetTest {
        private static readonly TimeSpan EventTimeout = TimeSpan.FromSeconds(30);

        [UnityTest]
        public IEnumerator GettingStartedFull() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var reader = DocsClients.Observer(Role.Open);
                var since = (await reader.Time().ExecuteAsync()).Result.Timetoken;
                var asset = GettingStartedConfigSupport.ConfigAssetWithKeys(Role.Open);

                // Awake runs when the GameObject is activated, so the fields are set before the sample reads them.
                var host = SampleHost.Create("getting_started_full test");
                host.Host.SetActive(false);
                var sample = host.Host.AddComponent<PNManager>();
                sample.pnConfiguration = asset;
                host.Host.SetActive(true);
                DocsClients.Track(sample.pubnub);

                await Wait.Eventually(
                    () => Task.FromResult(Log.Contains("Connected")),
                    connected => connected,
                    "getting_started_full logged its connected status",
                    EventTimeout);
                Assertions.NoErrorLogged(Log);

                var stored = await Wait.Eventually(
                    () => MessagingSupport.HistorySinceAsync(reader, Resources.GettingStartedChannel, since),
                    items => items.Any(item => StorageSupport.EntryHas(reader, item, "Hello World from Unity!")),
                    "getting_started_full publish stored on TestChannel",
                    EventTimeout);
                Assert.That(stored.Any(item => StorageSupport.EntryHas(reader, item, "Hello World from Unity!")), Is.True,
                    "the publish of getting_started_full is not in the history of TestChannel");
            }
        }
    }
}
