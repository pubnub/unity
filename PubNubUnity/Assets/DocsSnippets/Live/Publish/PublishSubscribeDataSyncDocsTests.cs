using System;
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
    /// Live tests of the DataSync samples in Assets/Snippets/Publish/PublishSubscribeSample.cs. They need the DataSync role
    /// (a secret key, provided by the test environment) and a grant of the sample's sneaker entity, so they run in their own
    /// class and group, messaging-datasync. The arrangement creates the product entity and the teardown removes it.
    /// </summary>
    public class PublishSubscribeDataSyncDocsTests : DocsSnippetTest {
        private static Pubnub pubnub;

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

        [UnityTest]
        public IEnumerator DataSyncLocalCopySync() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var server = MessagingDataSyncSupport.ServerClient();
                var token = await MessagingDataSyncSupport.GrantSneakerTokenAsync(server);
                pubnub.SetAuthToken(token);
                await MessagingDataSyncSupport.ArrangeSneakerAsync(server);
                var observer = DocsClients.Observer(Role.DataSync, Resources.DefaultUser);
                observer.SetAuthToken(token);
                var watch = await MessagingWatch.Start(observer, new[] { Resources.SneakerProduct });
                var recorder = DocsClients.RecorderOf(pubnub);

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

                // A refresh with a token the service did not grant is refused, so the local copy stays empty. The sample
                // prints no refresh failure line, so the test reads the refused GetEntity call from the recorder.
                pubnub.SetAuthToken("not-a-granted-token");
                var refusedMark = recorder.Mark();
                RefreshLocalCopy();
                var refused = await recorder.WaitFor(PNOperationType.PNDataSyncGetEntity, MessagingSupport.RecordTimeout,
                    refusedMark, call => call.StatusCode >= 400);
                Assert.That(refused.StatusCode, Is.GreaterThanOrEqualTo(400), "the refused refresh was not refused");
                Assert.That(localCopy, Is.Null, "the refused refresh changed the local copy");
                pubnub.SetAuthToken(token);

                RefreshLocalCopy();
                var initial = await Wait.Eventually(
                    () => Task.FromResult(localCopy),
                    copy => copy != null,
                    "the local copy after the first refresh",
                    timeout: MessagingSupport.ReceiveTimeout);
                Assert.That(initial.Id, Is.EqualTo(Resources.SneakerProduct), "the local copy holds another entity");
                Assert.That(initial.Payload?["price"]?.ToString(), Is.EqualTo("100"), "the local copy has the wrong price");

                await MessagingDataSyncSupport.SetSneakerPriceAsync(server, 555);
                var change = await watch.NextDataSyncEvent(evt =>
                    evt.Event == "update" && evt.EntityData?.Id == Resources.SneakerProduct
                    && evt.EntityData?.Payload?["price"]?.ToString() == "555");
                ApplyEvent(change);
                Assert.That(localCopy?.Payload?["price"]?.ToString(), Is.EqualTo("555"),
                    "the local copy did not apply the update event");
                watch.Stop();
            }
        }
    }
}
