using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace PubnubApi.Unity.DocsSnippets.Live.Publish {
    /// <summary>
    /// Live tests of the DataSync samples in Publish/PublishSubscribeSample.cs. They need the DataSync role
    /// (a secret key, provided by the test environment) and a grant of the sample's sneaker entity, so they run in their own
    /// class and group, messaging-datasync. The arrangement creates the product entity and the teardown removes it.
    /// </summary>
    public class PublishSubscribeDataSyncDocsTests : DocsSnippetTest {
        private Pubnub pubnub;

        [SetUp]
        public void SetUp() {
            // The DataSync entities, their events and the tokens the samples use all belong to the DataSync keyset, so the
            // sample's client is on that keyset too. A client on the open keyset never receives the events.
            pubnub = DocsClients.Recording(Role.DataSync);
        }

        [UnityTest]
        public IEnumerator AddDataSyncListener() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var server = MessagingDataSyncSupport.ServerClient();
                pubnub.SetAuthToken(await MessagingDataSyncSupport.GrantSneakerTokenAsync(server));
                await MessagingDataSyncSupport.ArrangeSneakerAsync(server);
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(new[] { Resources.SneakerProduct });

                // snippet.add_datasync_listener
                Subscription subscription = pubnub.Channel("product-sneaker-42").Subscription();

                SubscribeCallbackListener listener = new SubscribeCallbackListener();
                listener.onDataSync += (pn, dataSyncEvent) => { /* handle event */ };
                listener.onStatus += (pn, status) => { /* handle status */ };

                subscription.AddListener(listener);
                // snippet.end

                subscription.Subscribe<object>();
                var status = await connected;
                Assert.That(status.Error, Is.False, "the product subscription reported an error status");
                Assert.That(pubnub.GetSubscribedChannels(), Does.Contain(Resources.SneakerProduct),
                    "the product channel is not subscribed");
            }
        }

        [UnityTest]
        public IEnumerator HandleDataSyncEvent() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var server = MessagingDataSyncSupport.ServerClient();
                pubnub.SetAuthToken(await MessagingDataSyncSupport.GrantSneakerTokenAsync(server));
                await MessagingDataSyncSupport.ArrangeSneakerAsync(server);
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(new[] { Resources.SneakerProduct });

                // snippet.handle_datasync_event
                // Subscribe to the object's id channel and attach the listener
                const string objectId = "product-sneaker-42";
                Subscription subscription = pubnub.Channel(objectId).Subscription();

                SubscribeCallbackListener listener = new SubscribeCallbackListener();
                listener.onDataSync += (pn, dataSyncEvent) =>
                {
                    // This channel can also receive relationship events and events about
                    // connected entities. Only handle events for the observed product.
                    string changedId = dataSyncEvent.Event == "delete"
                        ? dataSyncEvent.Id
                        : dataSyncEvent.EntityData?.Id;

                    if (dataSyncEvent.Type != "entity" || changedId != objectId)
                    {
                        return;
                    }

                    switch (dataSyncEvent.Event)
                    {
                        case "create":
                            Debug.Log("Product created: " + changedId);
                            break;
                        case "update":
                            Dictionary<string, object> payload = dataSyncEvent.EntityData?.Payload;
                            if (payload != null && payload.TryGetValue("price", out object price))
                            {
                                Debug.Log("New price: " + price);
                            }
                            break;
                        case "delete":
                            Debug.Log("Product deleted: " + changedId);
                            break;
                    }
                };

                subscription.AddListener(listener);
                subscription.Subscribe<object>();
                // snippet.end

                var status = await connected;
                Assert.That(status.Error, Is.False, "the product subscription reported an error status");

                await MessagingDataSyncSupport.SetSneakerPriceAsync(server, 999);
                // The baseline price of the arrangement can still arrive, so the wait matches the price this test set.
                var priceLine = await Wait.Eventually(
                    () => Task.FromResult(Log.Entries.Select(entry => entry.Message)
                        .FirstOrDefault(text => text == "New price: 999")),
                    line => line != null,
                    "handle_datasync_event price line",
                    timeout: MessagingSupport.ReceiveTimeout);
                Assert.That(priceLine, Is.EqualTo("New price: 999"), "the price update was not handled");

                var deleted = await MessagingDataSyncSupport.DeleteSneakerAsync(server);
                Assertions.NoError(deleted, "delete the sneaker product");
                var deletedLine = await Wait.Eventually(
                    () => Task.FromResult(MessagingSupport.FirstLine(Log, "Product deleted: ")),
                    line => line != null,
                    "handle_datasync_event delete line",
                    timeout: MessagingSupport.ReceiveTimeout);
                Assert.That(deletedLine, Is.EqualTo("Product deleted: " + Resources.SneakerProduct),
                    "the deletion was not handled");
            }
        }

        // The region declares two local functions that nothing calls, because the test that called them is gone. The region
        // is compiled, not run, so the unused-local-function warning does not apply to it.
#pragma warning disable CS8321
        private void DataSyncLocalCopySync() {
            // snippet.datasync_local_copy_sync
            PNDataSyncEntityResult localCopy = null;

            async void RefreshLocalCopy()
            {
                PNResult<PNDataSyncEntityResult> response = await pubnub.DataSync.GetEntity(new GetEntityParameters
                {
                    Id = "product-sneaker-42",
                });

                if (!response.Status.Error)
                {
                    localCopy = response.Result;
                }
                else
                {
                    Debug.Log("refresh failed: " + response.Status.ErrorData?.Information);
                }
            }

            void ApplyEvent(PNDataSyncEventResult dataSyncEvent)
            {
                const string objectId = "product-sneaker-42";

                // This channel can also receive relationship events and events about
                // connected entities. Only apply events for the fetched entity.
                // `Product` is a class of your own, so its events report Type "entity".
                // A built-in user, channel, or membership reports "user", "channel", or "membership".
                if (dataSyncEvent.Type != "entity")
                {
                    return;
                }

                if (dataSyncEvent.Event == "delete")
                {
                    if (dataSyncEvent.Id != objectId)
                    {
                        return;
                    }

                    localCopy = null;
                    return;
                }

                PNDataSyncEntityResult changedEntity = dataSyncEvent.EntityData;
                if (changedEntity == null || changedEntity.Id != objectId)
                {
                    return;
                }

                // Skip events that are older than what you already have.
                if (localCopy != null && string.CompareOrdinal(changedEntity.UpdatedAt, localCopy.UpdatedAt) <= 0)
                {
                    return;
                }

                localCopy = changedEntity;
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }
#pragma warning restore CS8321
    }
}
