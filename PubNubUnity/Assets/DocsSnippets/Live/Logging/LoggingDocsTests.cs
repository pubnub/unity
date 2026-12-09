// snippet.using
using PubnubApi;

// snippet.end
using System;
using System.Collections;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.Logging {
    /// <summary>
    /// Live tests of the logging docs samples (Assets/Snippets/Logging/LoggingSample.cs). The text between a start marker and
    /// its end marker is the published sample. The arrangement is above it and the assertions below it. The samples use
    /// placeholder keys, so the tests that need a request build a client with the live open keys. The loggers write to the
    /// Unity console, so the tests read the console capture of the test.
    /// </summary>
    public class LoggingDocsTests : DocsSnippetTest {
        private static readonly TimeSpan EntryTimeout = TimeSpan.FromSeconds(30);

        // snippet.custom_logger
        // A custom logger that logs information on Unity console.
        // Use can implement logger that can log information using log4Net or file etc.
        // You can find a default Unity-specific logger in UnityPubNubLogger.cs
        public class PubnubUnityConsoleLoggerExample : IPubnubLogger {
    	    public void Trace(string traceLog) =>
    		    UnityEngine.Debug.Log($"[{DateTime.Now.ToString(CultureInfo.InvariantCulture)}] [TRACE] {traceLog}");

    	    public void Debug(string debugLog) =>
    	        UnityEngine.Debug.Log($"[{DateTime.Now.ToString(CultureInfo.InvariantCulture)}] [DEBUG] {debugLog}");

    	    public void Info(string infoLog) =>
    		    UnityEngine.Debug.Log($"[{DateTime.Now.ToString(CultureInfo.InvariantCulture)}] [INFO] {infoLog}");

    	    public void Warn(string warningLog) =>
    		    UnityEngine.Debug.LogWarning($"[{DateTime.Now.ToString(CultureInfo.InvariantCulture)}] [WARN] {warningLog}");

    	    public void Error(string errorLog) =>
    		    UnityEngine.Debug.LogError($"[{DateTime.Now.ToString(CultureInfo.InvariantCulture)}] [ERROR] {errorLog}");
        }
        // snippet.end
// lint: used-by CustomLogger

        // The loggers of the multiple_loggers sample. The sample declares them after its methods, so the test does the same.
        //Dummy loggers for snippet
        class PubnubFileLogger : IPubnubLogger {
    	    public void Trace(string logMessage) {
    		    throw new NotImplementedException();
    	    }

    	    public void Debug(string logMessage) {
    		    throw new NotImplementedException();
    	    }

    	    public void Info(string logMessage) {
    		    throw new NotImplementedException();
    	    }

    	    public void Warn(string logMessage) {
    		    throw new NotImplementedException();
    	    }

    	    public void Error(string logMessage) {
    		    throw new NotImplementedException();
    	    }
        }

        class PubnubAnalyticsLogger : IPubnubLogger {
    	    public void Trace(string logMessage) {
    		    throw new NotImplementedException();
    	    }

    	    public void Debug(string logMessage) {
    		    throw new NotImplementedException();
    	    }

    	    public void Info(string logMessage) {
    		    throw new NotImplementedException();
    	    }

    	    public void Warn(string logMessage) {
    		    throw new NotImplementedException();
    	    }

    	    public void Error(string logMessage) {
    		    throw new NotImplementedException();
    	    }
        }

        [UnityTest]
        public IEnumerator CustomLogger() {
            yield return RunAsync().AsCoroutine();

            Task RunAsync() {
                // The logger writes an error entry on purpose. The Unity test runner would fail the test on that entry, so the
                // test takes the entry as its own check below.
                LogAssert.ignoreFailingMessages = true;
                Cleanup.AfterTest("reset the log assert", () => {
                    LogAssert.ignoreFailingMessages = false;
                    return Task.CompletedTask;
                });

                var logger = new PubnubUnityConsoleLoggerExample();
                logger.Trace("docs probe trace");
                logger.Debug("docs probe debug");
                logger.Info("docs probe info");
                logger.Warn("docs probe warn");
                logger.Error("docs probe error");

                var format = new Regex(@"^\[[^\]]+\] \[(TRACE|DEBUG|INFO|WARN|ERROR)\] docs probe (\w+)$");
                var probes = Log.Entries.Where(entry => entry.Message.Contains("docs probe")).ToList();
                Assert.That(probes.Count, Is.EqualTo(5), "the logger did not write one entry per level");
                foreach (var entry in probes) {
                    Assert.That(format.IsMatch(entry.Message), Is.True, "a logger entry does not have the documented format");
                }

                Assert.That(probes.Select(entry => entry.Type).ToArray(),
                    Is.EqualTo(new[] {
                        UnityEngine.LogType.Log,
                        UnityEngine.LogType.Log,
                        UnityEngine.LogType.Log,
                        UnityEngine.LogType.Warning,
                        UnityEngine.LogType.Error,
                    }),
                    "the logger did not write its levels to the Unity console types of the documented log calls");
                return Task.CompletedTask;
            }
        }

        [UnityTest]
        public IEnumerator EnableLogging() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // snippet.enable_logging
                var pubnubConfiguration = new PNConfiguration(new UserId("uniqueUserId"))
                {
                    SubscribeKey = "[yourSubscribeKey]",
                    PublishKey = "[yourPublishKey]",
                    LogLevel = PubnubLogLevel.Debug,
                };
                var pubnub = new Pubnub(pubnubConfiguration);

                // If you're using Unity Editor setup you can get the Pubnub instance from PNManagerBehaviour
                // For more details, see https://www.pubnub.com/docs/sdks/unity#configure-pubnub
                /*
                [SerializeField] private PNManagerBehaviour pubnubManager;
                Pubnub pubnub = pubnubManager.pubnub;
                */

                var customLogger = new PubnubUnityConsoleLoggerExample();
                pubnub.SetLogger(customLogger);

                // To remove the custom logger. Use RemoveLogger().
                pubnub.RemoveLogger(customLogger);
                // snippet.end
                // The sample's configuration carries the documented placeholders and debug logging. The client makes no request
                // in the sample, so the live copy below shows that the logger works.
                Assert.That(pubnubConfiguration.LogLevel, Is.EqualTo(PubnubLogLevel.Debug),
                    "the documented log level is not debug");
                Assert.That(pubnubConfiguration.UserId.ToString(), Is.EqualTo("uniqueUserId"),
                    "the documented user id is not uniqueUserId");
                DocsClients.Track(pubnub);

                var keys = Env.KeysOf(Role.Open);
                var liveConfiguration = new PNConfiguration(new UserId("uniqueUserId")) {
                    PublishKey = keys.PublishKey,
                    SubscribeKey = keys.SubscribeKey,
                    LogLevel = PubnubLogLevel.Debug,
                };
                var live = DocsClients.Track(PubnubUnityUtils.NewUnityPubnub(liveConfiguration));
                var liveLogger = new PubnubUnityConsoleLoggerExample();
                live.SetLogger(liveLogger);
                var before = DebugEntries();
                var first = await live.Time().ExecuteAsync();
                Assertions.NoError(first.Status, "time with the live open keys and the logger attached");
                await Wait.Eventually(
                    () => Task.FromResult(DebugEntries()),
                    count => count > before,
                    "the attached logger wrote debug entries for the request",
                    EntryTimeout);

                live.RemoveLogger(liveLogger);
                var mark = DebugEntries();
                var second = await live.Time().ExecuteAsync();
                Assertions.NoError(second.Status, "time with the live open keys after the logger was removed");
                await Task.Delay(TimeSpan.FromSeconds(1));
                Assert.That(DebugEntries(), Is.EqualTo(mark), "the logger still wrote debug entries after RemoveLogger");
            }
        }

        [UnityTest]
        public IEnumerator MultipleLoggers() {
            yield return RunAsync().AsCoroutine();

            Task RunAsync() {
                // The sample reads pnConfiguration, a static field that the sample never assigns, so the field is null as published.
                // The region passes it to new Pubnub, which throws before any logger is attached. The test pins that.
                PNConfiguration pnConfiguration = null;
                var thrown = Assert.Throws<ArgumentNullException>(() => {
            	    // snippet.multiple_loggers
            	    var pubnub = new Pubnub(pnConfiguration);

            		// Add multiple loggers
            	    var unityLogger = new UnityPubNubLogger(pubnub.InstanceId);
            	    var fileLogger = new PubnubFileLogger();
            	    var analyticsLogger = new PubnubAnalyticsLogger();

            	    pubnub.SetLogger(unityLogger);
            	    pubnub.SetLogger(fileLogger);
            	    pubnub.SetLogger(analyticsLogger);

            		// To remove a custom logger
            	    pubnub.RemoveLogger(fileLogger);
            	    // snippet.end
                });
                Assert.That(thrown.ParamName, Is.EqualTo("config"),
                    "multiple_loggers did not fail on the missing configuration of the new client");
                return Task.CompletedTask;
            }
        }

        [UnityTest]
        public IEnumerator DisableLogging() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
        	    // snippet.disable_logging
        	    var pubnubConfiguration = new PNConfiguration(new UserId("uniqueUserId"))
                {
                    SubscribeKey = "[yourSubscribeKey]",
                    PublishKey = "[yourPublishKey]",
        			// To explicitly disable logging
                    LogLevel = PubnubLogLevel.None,
                };
                var pubnub = new Pubnub(pubnubConfiguration);
        	    // snippet.end
                DocsClients.Track(pubnub);
                Assert.That(pubnubConfiguration.LogLevel, Is.EqualTo(PubnubLogLevel.None),
                    "the documented log level is not none");

                // A client with the live open keys and log level none, with a logger attached. No entry of any level may appear.
                var keys = Env.KeysOf(Role.Open);
                var liveConfiguration = new PNConfiguration(new UserId("uniqueUserId")) {
                    PublishKey = keys.PublishKey,
                    SubscribeKey = keys.SubscribeKey,
                    LogLevel = PubnubLogLevel.None,
                };
                var live = DocsClients.Track(PubnubUnityUtils.NewUnityPubnub(liveConfiguration));
                live.SetLogger(new PubnubUnityConsoleLoggerExample());
                var result = await live.Time().ExecuteAsync();
                Assertions.NoError(result.Status, "time with the live open keys and log level none");
                await Task.Delay(TimeSpan.FromSeconds(1));
                Assert.That(Log.Entries.Any(entry => IsLoggerLine(entry.Message)), Is.False,
                    "a client with log level none wrote a logger entry");
            }
        }

        /// <summary>The console entries of the Debug level, written by the custom logger or the SDK at that level.</summary>
        private int DebugEntries() {
            return Log.Entries.Count(entry => entry.Message.Contains("[DEBUG]"));
        }

        private static bool IsLoggerLine(string message) {
            return message.Contains("[TRACE]") || message.Contains("[DEBUG]") || message.Contains("[INFO]")
                || message.Contains("[WARN]") || message.Contains("[ERROR]");
        }
    }
}
