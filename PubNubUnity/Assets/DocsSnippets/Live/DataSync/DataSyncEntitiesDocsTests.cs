using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace PubnubApi.Unity.DocsSnippets.Live.DataSync {
    /// <summary>
    /// Live test of the DataSync docs sample that listens for entity changes with SubscribeCallbackListener. The text
    /// between a start marker and its end marker is the published sample. The arrangement is above it and the assertions below
    /// it. The DataSync keyset has Access Manager on, so the sample client gets a token that the server client grants, and the
    /// server client holds the secret key. The test removes the fixed entity, relationship and seller before it starts, and the
    /// teardown removes them again. The entity, relationship and projection samples of the same docs page are compiled but not
    /// run, because the C# SDK docs tests cover the same calls.
    /// </summary>
    public class DataSyncEntitiesDocsTests : DocsSnippetTest {
        private static readonly TimeSpan ReceiveTimeout = TimeSpan.FromSeconds(30);

        private Pubnub pubnub;
        private Pubnub server;

        [SetUp]
        public void SetUp() {
            pubnub = DocsClients.Recording(Role.DataSync);
            server = MessagingDataSyncSupport.ServerClient();
        }

        // Entities

        private async Task CreateEntityBasicUsage(Pubnub pubnub) {
            // snippet.create_entity_basic_usage
            try
            {
                PNResult<PNDataSyncEntityResult> response = await pubnub.DataSync.CreateEntity(new CreateEntityParameters
                {
                    Id = "product-sneaker-42",
                    EntityClass = "product",
                    EntityClassVersion = 1,
                    Payload = new Dictionary<string, object>
                    {
                        { "name", "Retro Sneaker" },
                        { "price", 89.99 },
                        { "stock", 12 },
                    },
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetEntityBasicUsage(Pubnub pubnub) {
            // snippet.get_entity_basic_usage
            try
            {
                PNResult<PNDataSyncEntityResult> response = await pubnub.DataSync.GetEntity(new GetEntityParameters
                {
                    Id = "product-sneaker-42",
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetEntitiesBasicUsage(Pubnub pubnub) {
            // snippet.get_entities_basic_usage
            try
            {
                PNResult<PNDataSyncEntitiesListResult> response = await pubnub.DataSync.GetEntities(new GetEntitiesParameters
                {
                    EntityClass = "product",
                    Sort = "price:desc",
                    Limit = 20,
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task SetEntityBasicUsage(Pubnub pubnub) {
            // snippet.set_entity_basic_usage
            try
            {
                PNResult<PNDataSyncEntityResult> response = await pubnub.DataSync.SetEntity(new SetEntityParameters
                {
                    Id = "product-sneaker-42",
                    EntityClassVersion = 1,
                    Payload = new Dictionary<string, object>
                    {
                        { "name", "Retro Sneaker" },
                        { "price", 79.99 },
                        { "stock", 8 },
                    },
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task UpdateEntityBasicUsage(Pubnub pubnub) {
            // snippet.update_entity_basic_usage
            try
            {
                PNResult<PNDataSyncEntityResult> response = await pubnub.DataSync.UpdateEntity(new UpdateEntityParameters
                {
                    Id = "product-sneaker-42",
                    Operations = new List<JsonPatchOperation>
                    {
                        new JsonPatchOperation { Op = JsonPatchOperationType.Replace, Path = "/payload/price", Value = 79.99 },
                    },
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task RemoveEntityBasicUsage(Pubnub pubnub) {
            // snippet.remove_entity_basic_usage
            try
            {
                PNResult<PNDataSyncDeleteEntityResult> response = await pubnub.DataSync.DeleteEntity(new DeleteEntityParameters
                {
                    Id = "product-sneaker-42",
                });

                Debug.Log(response.Status.StatusCode);
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        // Relationships

        private async Task CreateRelationshipBasicUsage(Pubnub pubnub) {
            // snippet.create_relationship_basic_usage
            try
            {
                PNResult<PNDataSyncRelationshipResult> response = await pubnub.DataSync.CreateRelationship(new CreateRelationshipParameters
                {
                    EntityAId = "seller-bob",
                    EntityBId = "product-sneaker-42",
                    RelationshipClass = "ProductOwner",
                    RelationshipClassVersion = 1,
                    Payload = new Dictionary<string, object>
                    {
                        { "since", "2026-07-13" },
                    },
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetRelationshipBasicUsage(Pubnub pubnub) {
            // snippet.get_relationship_basic_usage
            try
            {
                PNResult<PNDataSyncRelationshipResult> response = await pubnub.DataSync.GetRelationship(new GetRelationshipParameters
                {
                    Id = "rel-bob-owns-sneaker-42",
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetRelationshipsBasicUsage(Pubnub pubnub) {
            // snippet.get_relationships_basic_usage
            try
            {
                PNResult<PNDataSyncRelationshipsListResult> response = await pubnub.DataSync.GetRelationships(new GetRelationshipsParameters
                {
                    RelationshipClass = "ProductOwner",
                    EntityAId = "seller-bob",
                    Limit = 20,
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task SetRelationshipBasicUsage(Pubnub pubnub) {
            // snippet.set_relationship_basic_usage
            try
            {
                PNResult<PNDataSyncRelationshipResult> response = await pubnub.DataSync.SetRelationship(new SetRelationshipParameters
                {
                    Id = "rel-bob-owns-sneaker-42",
                    RelationshipClassVersion = 1,
                    Payload = new Dictionary<string, object>
                    {
                        { "since", "2026-07-13" },
                        { "tier", "gold" },
                    },
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task UpdateRelationshipBasicUsage(Pubnub pubnub) {
            // snippet.update_relationship_basic_usage
            try
            {
                PNResult<PNDataSyncRelationshipResult> response = await pubnub.DataSync.UpdateRelationship(new UpdateRelationshipParameters
                {
                    Id = "rel-bob-owns-sneaker-42",
                    Operations = new List<JsonPatchOperation>
                    {
                        new JsonPatchOperation { Op = JsonPatchOperationType.Replace, Path = "/payload/tier", Value = "platinum" },
                    },
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task RemoveRelationshipBasicUsage(Pubnub pubnub) {
            // snippet.remove_relationship_basic_usage
            try
            {
                PNResult<PNDataSyncDeleteRelationshipResult> response = await pubnub.DataSync.DeleteRelationship(new DeleteRelationshipParameters
                {
                    Id = "rel-bob-owns-sneaker-42",
                });

                Debug.Log(response.Status.StatusCode);
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        // Entities - other examples

        private async Task GetEntitiesFilterFast(Pubnub pubnub) {
            // snippet.get_entities_filter_fast
            try
            {
                PNResult<PNDataSyncEntitiesListResult> response = await pubnub.DataSync.GetEntities(new GetEntitiesParameters
                {
                    EntityClass = "product",
                    FilterFast = "price < 100 && stock > 0",
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetEntitiesFilter(Pubnub pubnub) {
            // snippet.get_entities_filter
            try
            {
                PNResult<PNDataSyncEntitiesListResult> response = await pubnub.DataSync.GetEntities(new GetEntitiesParameters
                {
                    EntityClass = "product",
                    Filter = "name LIKE \"*sneaker*\" && !(status == \"discontinued\")",
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetEntitiesPagination(Pubnub pubnub) {
            // snippet.get_entities_pagination
            try
            {
                string cursor = null;
                bool hasNext = true;
                int page = 0;

                while (hasNext)
                {
                    PNResult<PNDataSyncEntitiesListResult> response = await pubnub.DataSync.GetEntities(new GetEntitiesParameters
                    {
                        EntityClass = "product",
                        FilterFast = "price < 100",
                        Limit = 20,
                        Cursor = cursor,
                    });

                    if (!response.Status.Error)
                    {
                        Debug.Log($"Page {++page}: {response.Result.Data.Count}");
                        cursor = response.Result.Meta.NextCursor;
                        hasNext = response.Result.Meta.HasNext;
                    }
                    else
                    {
                        Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                        hasNext = false;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task UpdateEntityMultipleOperations(Pubnub pubnub) {
            // snippet.update_entity_multiple_operations
            try
            {
                // Read the product first, so that the eTag in IfMatch is the one the service stores.
                PNResult<PNDataSyncEntityResult> current = await pubnub.DataSync.GetEntity(new GetEntityParameters
                {
                    Id = "product-sneaker-42",
                });

                PNResult<PNDataSyncEntityResult> response = await pubnub.DataSync.UpdateEntity(new UpdateEntityParameters
                {
                    Id = "product-sneaker-42",
                    Operations = new List<JsonPatchOperation>
                    {
                        new JsonPatchOperation { Op = JsonPatchOperationType.Test, Path = "/payload/stock", Value = 8 },
                        new JsonPatchOperation { Op = JsonPatchOperationType.Replace, Path = "/payload/price", Value = 74.99 },
                        new JsonPatchOperation { Op = JsonPatchOperationType.Add, Path = "/payload/tags/-", Value = "clearance" },
                        new JsonPatchOperation { Op = JsonPatchOperationType.Remove, Path = "/payload/legacy/field" },
                        new JsonPatchOperation { Op = JsonPatchOperationType.Move, Path = "/payload/displayName", From = "/payload/legacyName" },
                        new JsonPatchOperation { Op = JsonPatchOperationType.Copy, Path = "/payload/previousName", From = "/payload/displayName" },
                    },
                    IfMatch = current.Result.ETag,
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        // Relationships - other examples

        private async Task GetRelationshipsByEntityBId(Pubnub pubnub) {
            // snippet.get_relationships_by_entity_b_id
            try
            {
                PNResult<PNDataSyncRelationshipsListResult> response = await pubnub.DataSync.GetRelationships(new GetRelationshipsParameters
                {
                    RelationshipClass = "ProductOwner",
                    EntityBId = "product-sneaker-42",
                    Limit = 20,
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetRelationshipsFilterFast(Pubnub pubnub) {
            // snippet.get_relationships_filter_fast
            try
            {
                PNResult<PNDataSyncRelationshipsListResult> response = await pubnub.DataSync.GetRelationships(new GetRelationshipsParameters
                {
                    RelationshipClass = "ProductOwner",
                    FilterFast = "tier == \"gold\"",
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetRelationshipsFilter(Pubnub pubnub) {
            // snippet.get_relationships_filter
            try
            {
                PNResult<PNDataSyncRelationshipsListResult> response = await pubnub.DataSync.GetRelationships(new GetRelationshipsParameters
                {
                    RelationshipClass = "ProductOwner",
                    Filter = "!(tier == \"platinum\")",
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetRelationshipsPagination(Pubnub pubnub) {
            // snippet.get_relationships_pagination
            try
            {
                string cursor = null;
                bool hasNext = true;
                int page = 0;

                while (hasNext)
                {
                    PNResult<PNDataSyncRelationshipsListResult> response = await pubnub.DataSync.GetRelationships(new GetRelationshipsParameters
                    {
                        RelationshipClass = "ProductOwner",
                        EntityAId = "seller-bob",
                        Limit = 20,
                        Cursor = cursor,
                    });

                    if (!response.Status.Error)
                    {
                        Debug.Log($"Page {++page}: {response.Result.Data.Count}");
                        cursor = response.Result.Meta.NextCursor;
                        hasNext = response.Result.Meta.HasNext;
                    }
                    else
                    {
                        Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                        hasNext = false;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        // Real-time updates

        [UnityTest]
        public IEnumerator DataSyncEventListener() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedProductAsync(server, 89.99, 12);
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(new[] { Resources.SneakerProduct });
                var logMark = Log.Entries.Count;

                // snippet.data_sync_event_listener
                SubscribeCallbackListener listener = new SubscribeCallbackListener();
                listener.onDataSync += (pn, dataSyncEvent) =>
                {
                    string changedId = dataSyncEvent.EntityData?.Id
                        ?? dataSyncEvent.RelationshipData?.Id
                        ?? dataSyncEvent.Id;
                    Debug.Log($"{dataSyncEvent.Event} {changedId}");
                };

                Subscription subscription = pubnub.Channel("product-sneaker-42").Subscription();
                subscription.AddListener(listener);
                subscription.Subscribe<object>();
                // snippet.end

                var connectedStatus = await connected;
                Assert.That(connectedStatus.Error, Is.False, "the product subscription reported an error status");

                // The subscription is active, so a price change of the product reaches the listener, which logs the event.
                await DataSyncEntitiesSupport.SetProductPriceAsync(server, 999);
                await Wait.Eventually(
                    () => Task.FromResult(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains("update " + Resources.SneakerProduct)),
                    found => found,
                    "data_sync_event_listener update line",
                    ReceiveTimeout);
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains("update " + Resources.SneakerProduct), Is.True,
                    "the update event did not print the product id");
            }
        }

        private async Task SubscribeToProjectionChannels(Pubnub pubnub) {
            // snippet.subscribe_to_projection_channels
            // Base projection: the __default__ view of the payload.
            Subscription baseSubscription = pubnub.Channel("product-sneaker-42").Subscription();

            // admin projection: the admin view of the payload.
            Subscription adminSubscription = pubnub.Channel("__admin__product-sneaker-42").Subscription();

            // Attach a listener to each subscription, then activate both.
            var listener = new SubscribeCallbackExt(
                (Pubnub pn, PNDataSyncEventResult dataSyncEvent) =>
                {
                    Debug.Log($"{dataSyncEvent.Event} on {dataSyncEvent.Channel}");
                },
                (Pubnub pn, PNStatus status) => { });

            baseSubscription.AddListener(listener);
            adminSubscription.AddListener(listener);

            baseSubscription.Subscribe<object>();
            adminSubscription.Subscribe<object>();
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        /// <summary>Clears the fixed objects, registers their removal for the teardown, and gives the sample client its token.</summary>
        private async Task ArrangeAsync() {
            var token = await DataSyncEntitiesSupport.ArrangeAsync(server);
            pubnub.SetAuthToken(token);
        }
    }
}
