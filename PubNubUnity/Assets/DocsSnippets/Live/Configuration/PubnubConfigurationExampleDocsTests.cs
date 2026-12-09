using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.Configuration {
    /// <summary>
    /// Live test of the whole-file configuration_basic_usage sample (Samples/Configuration/PubnubConfigurationExample.cs). The
    /// sample builds its configuration from its serialized fields in Start, and the test puts the sample on a GameObject with a
    /// config asset that holds the live open keys. The sample's second client takes its user id from the asset, which the
    /// sample never sets, so that client throws. The test pins the throw and the lines the sample logs before it.
    /// </summary>
    public class PubnubConfigurationExampleDocsTests : DocsSnippetTest {
        private static readonly TimeSpan EventTimeout = TimeSpan.FromSeconds(30);

        [UnityTest]
        public IEnumerator ConfigurationBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var asset = GettingStartedConfigSupport.ConfigAssetWithKeys(Role.Open);

                // The sample's exception reaches the console as an error entry. The test checks that entry below, so the Unity
                // test runner does not fail the test on it.
                LogAssert.ignoreFailingMessages = true;
                Cleanup.AfterTest("reset the log assert", () => {
                    LogAssert.ignoreFailingMessages = false;
                    return Task.CompletedTask;
                });

                var host = SampleHost.Create("configuration_basic_usage test");
                var sample = host.AddSample<PubnubConfigurationExample>();

                // Start runs on the next frame, so the asset is set before the sample reads it.
                SampleHost.SetSerializedField(sample, "configAsset", asset);

                await Wait.Eventually(
                    () => Task.FromResult(Log.Entries.Any(entry =>
                        entry.Message.Contains("You need to set the UserId before passing configuration"))),
                    thrown => thrown,
                    "configuration_basic_usage stopped at the second client",
                    EventTimeout);

                Assert.That(Log.Contains("PubNub configured and ready to use."), Is.False,
                    "configuration_basic_usage logged its ready line although its second client threw");

                // The values the sample builds its first configuration from, read from its serialized fields.
                Assert.That(FieldOf(sample, "subscribeKey"), Is.EqualTo("demo"), "the sample subscribe key field differs");
                Assert.That(FieldOf(sample, "publishKey"), Is.EqualTo("demo"), "the sample publish key field differs");
                Assert.That(FieldOf(sample, "filterExpression"), Is.EqualTo("such=wow"), "the sample filter field differs");
                Assert.That(FieldOf(sample, "useSSL"), Is.EqualTo(true), "the sample TLS field differs");
            }
        }

        private static object FieldOf(object target, string name) {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            return field?.GetValue(target);
        }
    }
}
