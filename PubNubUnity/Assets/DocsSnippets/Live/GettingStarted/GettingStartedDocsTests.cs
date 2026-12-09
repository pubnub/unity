// snippet.using
using PubnubApi;
using PubnubApi.Unity;
using UnityEngine;

// snippet.end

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
    /// Live tests of the getting started docs samples (Assets/Snippets/GettingStarted/GettingStartedSample.cs). The text between
    /// a start marker and its end marker is the published sample. The arrangement is above it and the assertions below it.
    /// The static pubnub field is the recording client of the open keyset, assigned in SetUp, so the samples that use the
    /// shared client send their requests with the live keys.
    /// </summary>
    public class GettingStartedDocsTests : DocsSnippetTest {
        private static readonly TimeSpan RecordTimeout = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan EventTimeout = TimeSpan.FromSeconds(30);

        private static Pubnub pubnub;

        [SetUp]
        public void SetUp() {
            pubnub = DocsClients.Recording(Role.Open);
        }

        [UnityTest]
        public IEnumerator InitCode() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // snippet.init_code
                // Initialize PubNub using the configuration
                PNConfiguration pnConfiguration = new PNConfiguration(new UserId("myUniqueUserId"))
                {
                	SubscribeKey = "demo",
                	PublishKey = "demo",
                	Secure = true
                };

                // Create the PubNub instance with the configuration
                Pubnub pubnub = PubnubUnityUtils.NewUnityPubnub(pnConfiguration);

                // You can also initializa a "raw" pubnub instance but would have to then setup all Unity-specific functionality by yourself
                Pubnub rawPubnub = new Pubnub(pnConfiguration);
                // snippet.end

                // The region only builds the clients, so the test pins the configuration they are built from.
                DocsClients.Track(pubnub);
                DocsClients.Track(rawPubnub);
                Assert.That(pnConfiguration.SubscribeKey, Is.EqualTo("demo"), "init_code subscribe key is not demo");
                Assert.That(pnConfiguration.PublishKey, Is.EqualTo("demo"), "init_code publish key is not demo");
                Assert.That(pnConfiguration.Secure, Is.True, "init_code does not use TLS");
                Assert.That(pnConfiguration.UserId.ToString(), Is.EqualTo(Resources.SampleUser),
                    "init_code user id is not the documented one");
                Assert.That(pubnub.GetCurrentUserId().ToString(), Is.EqualTo(Resources.SampleUser),
                    "the client from PubnubUnityUtils does not carry the documented user id");
                Assert.That(rawPubnub.GetCurrentUserId().ToString(), Is.EqualTo(Resources.SampleUser),
                    "the raw client does not carry the documented user id");
            }
        }

        [UnityTest]
        public IEnumerator AddListeners() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // The manager holds the live open keys, and its client is the one the listener of the sample belongs to.
                var host = SampleHost.Create("add_listeners test").WithKeys(Role.Open, "docs-snippets-getting-started-listeners");
                PNManagerBehaviour pnManagerBehaviour = host.Manager;

                // snippet.add_listeners
                // Get the listener from a PNManagerBehaviour:
                var listener = pnManagerBehaviour.listener;
                // Alternatively, create your own and add it to the Pubnub instance:
                var createdListener = new SubscribeCallbackListener();
                pubnub.AddListener(createdListener);

                // Add callbacks
                listener.onStatus += OnPnStatus;
                listener.onMessage += OnPnMessage;

                // Status event handler
                void OnPnStatus(Pubnub pn, PNStatus status) {
                	Debug.Log(status.Category == PNStatusCategory.PNConnectedCategory ? "Connected" : "Not connected");
                }

                // Message event handler
                void OnPnMessage(Pubnub pn, PNMessageResult<object> result) {
                	Debug.Log($"Message received: {result.Message}");
                }
                // snippet.end

                // The handlers of the region sit on the manager's listener, so they run only for the events of the manager's
                // client. The test subscribes that client, waits for its connected status, and publishes one message to it.
                var channel = Resources.GettingStartedChannel;
                var reader = DocsClients.Observer(Role.Open);
                host.Manager.pubnub.Channel(channel).Subscription().Subscribe<object>();
                await Wait.Eventually(
                    () => Task.FromResult(Log.Contains("Connected")),
                    connected => connected,
                    "add_listeners status handler logged Connected",
                    EventTimeout);

                const string marker = "docs-snippets-listener";
                await MessagingSupport.PublishAsync(reader, channel, marker);
                await Wait.Eventually(
                    () => Task.FromResult(Log.Contains("Message received: " + marker)),
                    received => received,
                    "add_listeners message handler logged the message",
                    EventTimeout);
                Assertions.NoErrorLogged(Log);
            }
        }

        [UnityTest]
        public IEnumerator CreateSubscription() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.create_subscription
                // Subscribe to a channel using modern API
                Channel channel = pubnub.Channel("TestChannel");
                Subscription subscription = channel.Subscription();
                subscription.Subscribe<object>();

                // Or using the legacy API
                pubnub.Subscribe<string>().Channels(new[] { "TestChannel" }).Execute();
                // snippet.end

                var subscribe = await recorder.WaitFor(
                    PNOperationType.PNSubscribeOperation,
                    RecordTimeout,
                    mark,
                    call => call.Path.Contains("/" + Resources.GettingStartedChannel + "/"));
                Assertions.RecordedOk(subscribe, "create_subscription subscribe to TestChannel");
            }
        }

        [UnityTest]
        public IEnumerator PublishMessages() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var reader = DocsClients.Observer(Role.Open);
                var since = (await reader.Time().ExecuteAsync()).Result.Timetoken;
                var mark = recorder.Mark();

                // The sample reads transform.position while transform is null, so the second publish throws, and the
                // callback publish at the end of the region never runs. The test pins that behavior.
                Transform transform = null;
                Exception failure = null;
                try {
                    // snippet.publish_messages
                    // Publish a simple message
                    await pubnub.Publish().Channel("TestChannel").Message("Hello World from Unity!").ExecuteAsync();

                    // Publish a Unity object using the GetJsonSafe extension method for handling circular references
                    await pubnub.Publish().Channel("TestChannel").Message(transform.position.GetJsonSafe()).ExecuteAsync();

                    // Using a callback instead of async/await
                    pubnub.Publish()
                    	.Channel("TestChannel")
                    	.Message("Hello World from Unity!")
                    	.Execute((result, status) => {
                    		if (!status.Error) {
                    			Debug.Log("Message sent successfully!");
                    		} else {
                    			Debug.LogError("Failed to send message: " + status.ErrorData.Information);
                    		}
                    	});
                    // snippet.end
                } catch (NullReferenceException ex) {
                    failure = ex;
                }

                Assert.That(failure, Is.InstanceOf<NullReferenceException>(),
                    "publish_messages did not stop at transform.position with a NullReferenceException");
                var publishes = recorder.Calls
                    .Where(call => call.Index >= mark && call.Operation == PNOperationType.PNPublishOperation)
                    .ToList();
                Assert.That(publishes.Count, Is.EqualTo(1),
                    "publish_messages sent other than the first publish, which the sample should not reach");
                Assertions.RecordedOk(publishes[0], "publish_messages first publish to TestChannel");

                var stored = await Wait.Eventually(
                    () => MessagingSupport.HistorySinceAsync(reader, Resources.GettingStartedChannel, since),
                    items => items.Any(item => StorageSupport.EntryHas(reader, item, "Hello World from Unity!")),
                    "publish_messages first message stored on TestChannel",
                    EventTimeout);
                Assert.That(stored.Any(item => StorageSupport.EntryHas(reader, item, "Hello World from Unity!")), Is.True,
                    "the first publish of publish_messages is not in the history of TestChannel");
            }
        }
    }
}
