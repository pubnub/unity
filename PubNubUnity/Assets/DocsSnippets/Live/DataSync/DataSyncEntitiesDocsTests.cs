using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi;
using PubnubApi.EndPoint;
using PubnubApi.Unity;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace PubnubApi.Unity.DocsSnippets.Live.DataSync {
    /// <summary>
    /// Live tests of the entity and relationship DataSync docs samples in Assets/Snippets/DataSync/DataSyncSample.cs. The text
    /// between a start marker and its end marker is the published sample. The arrangement is above it and the assertions below
    /// it. The DataSync keyset has Access Manager on, so the sample client gets a token that the server client grants, and the
    /// server client holds the secret key. Each test removes the fixed entity, relationship and seller before it starts, and the
    /// teardown removes them again.
    /// </summary>
    public class DataSyncEntitiesDocsTests : DocsSnippetTest {
        private static readonly TimeSpan RecordTimeout = TimeSpan.FromSeconds(15);
        private static readonly TimeSpan ReceiveTimeout = TimeSpan.FromSeconds(30);

        private static Pubnub pubnub;
        private static Pubnub server;

        [SetUp]
        public void SetUp() {
            pubnub = DocsClients.Recording(Role.DataSync);
            server = MessagingDataSyncSupport.ServerClient();
        }

        // Entities

        [UnityTest]
        public IEnumerator CreateEntityBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncCreateEntity, RecordTimeout, mark);
                Assertions.RecordedOk(call, "create_entity_basic_usage create");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains(Resources.SneakerProduct), Is.True,
                    "create_entity_basic_usage printed no entity id");
                var stored = await DataSyncEntitiesSupport.ReadEntityAsync(server, Resources.SneakerProduct);
                Assert.That(stored.Payload?["name"]?.ToString(), Is.EqualTo("Retro Sneaker"), "the created product has another name");
                Assert.That(DataSyncEntitiesSupport.NumberOf(stored.Payload?["price"]), Is.EqualTo(89.99),
                    "the created product has another price");
            }
        }

        [UnityTest]
        public IEnumerator GetEntityBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedProductAsync(server, 89.99, 12);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetEntity, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_entity_basic_usage get");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains(Resources.SneakerProduct), Is.True,
                    "get_entity_basic_usage printed no entity id");
            }
        }

        [UnityTest]
        public IEnumerator GetEntitiesBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedProductAsync(server, 89.99, 12);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetEntities, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_entities_basic_usage list");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains("1"), Is.True,
                    "get_entities_basic_usage did not print a count of 1");
            }
        }

        [UnityTest]
        public IEnumerator SetEntityBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedProductAsync(server, 89.99, 12);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncUpdateEntity, RecordTimeout, mark);
                Assertions.RecordedOk(call, "set_entity_basic_usage set");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains(Resources.SneakerProduct), Is.True,
                    "set_entity_basic_usage printed no entity id");
                var stored = await DataSyncEntitiesSupport.ReadEntityAsync(server, Resources.SneakerProduct);
                Assert.That(DataSyncEntitiesSupport.NumberOf(stored.Payload?["price"]), Is.EqualTo(79.99),
                    "the set did not change the price");
                Assert.That(DataSyncEntitiesSupport.NumberOf(stored.Payload?["stock"]), Is.EqualTo(8),
                    "the set did not change the stock");
            }
        }

        [UnityTest]
        public IEnumerator UpdateEntityBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedProductAsync(server, 89.99, 12);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncPatchEntity, RecordTimeout, mark);
                Assertions.RecordedOk(call, "update_entity_basic_usage patch");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains(Resources.SneakerProduct), Is.True,
                    "update_entity_basic_usage printed no entity id");
                var stored = await DataSyncEntitiesSupport.ReadEntityAsync(server, Resources.SneakerProduct);
                Assert.That(DataSyncEntitiesSupport.NumberOf(stored.Payload?["price"]), Is.EqualTo(79.99),
                    "the patch did not change the price");
            }
        }

        [UnityTest]
        public IEnumerator RemoveEntityBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedProductAsync(server, 89.99, 12);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncDeleteEntity, RecordTimeout, mark);
                Assertions.RecordedOk(call, "remove_entity_basic_usage delete");
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains("200"), Is.True,
                    "remove_entity_basic_usage did not print the status code 200");
                var gone = await server.DataSync.GetEntity(new GetEntityParameters { Id = Resources.SneakerProduct });
                Assert.That(gone.Status.Error && DataSyncEntitiesSupport.IsGone(gone.Status), Is.True,
                    "the product is still there after the remove");
            }
        }

        // Relationships

        [UnityTest]
        public IEnumerator CreateRelationshipBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedSellerAsync(server);
                await DataSyncEntitiesSupport.SeedProductAsync(server, 89.99, 12);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                // The sample does not pass an id, so the service generates it and the sample prints it. The test reads that
                // line, removes the relationship in its cleanup, and reads it back to check its two entities.
                var createdId = DataSyncEntitiesSupport.PrintedSince(Log, logMark).FirstOrDefault() ?? string.Empty;
                if (createdId.Length > 0) {
                    Cleanup.AfterTest("remove the relationship the sample created",
                        () => DataSyncEntitiesSupport.RemoveCreatedRelationshipAsync(server, createdId));
                }

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncCreateRelationship, RecordTimeout, mark);
                Assertions.RecordedOk(call, "create_relationship_basic_usage create");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                Assert.That(createdId.Length > 0, Is.True, "create_relationship_basic_usage printed no relationship id");
                var stored = await DataSyncEntitiesSupport.ReadRelationshipAsync(server, createdId);
                Assert.That(stored.EntityAId == Resources.ProductSeller, Is.True, "the relationship has another entity A");
                Assert.That(stored.EntityBId == Resources.SneakerProduct, Is.True, "the relationship has another entity B");
            }
        }

        [UnityTest]
        public IEnumerator GetRelationshipBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedOwnershipAsync(server, "gold");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetRelationship, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_relationship_basic_usage get");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains(Resources.ProductOwnerRelationship), Is.True,
                    "get_relationship_basic_usage printed no relationship id");
            }
        }

        [UnityTest]
        public IEnumerator GetRelationshipsBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedOwnershipAsync(server, "gold");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetRelationships, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_relationships_basic_usage list");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains("1"), Is.True,
                    "get_relationships_basic_usage did not print a count of 1");
            }
        }

        [UnityTest]
        public IEnumerator SetRelationshipBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedOwnershipAsync(server, "gold");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncUpdateRelationship, RecordTimeout, mark);
                Assertions.RecordedOk(call, "set_relationship_basic_usage set");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains(Resources.ProductOwnerRelationship), Is.True,
                    "set_relationship_basic_usage printed no relationship id");
                var stored = await DataSyncEntitiesSupport.ReadRelationshipAsync(server, Resources.ProductOwnerRelationship);
                Assert.That(stored.Payload?["tier"]?.ToString(), Is.EqualTo("gold"), "the set did not write the tier");
                Assert.That(stored.Payload?["since"]?.ToString(), Is.EqualTo("2026-07-13"), "the set did not write the since date");
            }
        }

        [UnityTest]
        public IEnumerator UpdateRelationshipBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedOwnershipAsync(server, "gold");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncPatchRelationship, RecordTimeout, mark);
                Assertions.RecordedOk(call, "update_relationship_basic_usage patch");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains(Resources.ProductOwnerRelationship), Is.True,
                    "update_relationship_basic_usage printed no relationship id");
                var stored = await DataSyncEntitiesSupport.ReadRelationshipAsync(server, Resources.ProductOwnerRelationship);
                Assert.That(stored.Payload?["tier"]?.ToString(), Is.EqualTo("platinum"), "the patch did not change the tier");
            }
        }

        [UnityTest]
        public IEnumerator RemoveRelationshipBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedOwnershipAsync(server, "gold");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncDeleteRelationship, RecordTimeout, mark);
                Assertions.RecordedOk(call, "remove_relationship_basic_usage delete");
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains("200"), Is.True,
                    "remove_relationship_basic_usage did not print the status code 200");
                var gone = await server.DataSync.GetRelationship(new GetRelationshipParameters { Id = Resources.ProductOwnerRelationship });
                Assert.That(gone.Status.Error && DataSyncEntitiesSupport.IsGone(gone.Status), Is.True,
                    "the relationship is still there after the remove");
            }
        }

        // Entities - other examples

        [UnityTest]
        public IEnumerator GetEntitiesFilterFast() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedProductAsync(server, 89.99, 12);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetEntities, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_entities_filter_fast list");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains("1"), Is.True,
                    "get_entities_filter_fast did not print a count of 1");
            }
        }

        [UnityTest]
        public IEnumerator GetEntitiesFilter() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedProductAsync(server, 89.99, 12);
                // The filter is answered by an index that can lag behind a write, so the test waits until the same filter, read
                // with the server client, lists the product.
                await Wait.Eventually(
                    async () => (await server.DataSync.GetEntities(new GetEntitiesParameters {
                        EntityClass = "product",
                        Filter = "name LIKE \"*sneaker*\" && !(status == \"discontinued\")",
                    })).Result?.Data.Count ?? 0,
                    count => count >= 1,
                    "the filter index lists the seeded product",
                    ReceiveTimeout);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetEntities, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_entities_filter list");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains("1"), Is.True,
                    "get_entities_filter did not print a count of 1");
            }
        }

        [UnityTest]
        public IEnumerator GetEntitiesPagination() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedProductAsync(server, 89.99, 12);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetEntities, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_entities_pagination list");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                var pages = DataSyncEntitiesSupport.PrintedSince(Log, logMark).Where(text => text.StartsWith("Page ", StringComparison.Ordinal)).ToList();
                Assert.That(pages, Is.EqualTo(new[] { "Page 1: 1" }), "get_entities_pagination did not print one page of one product");
            }
        }

        [UnityTest]
        public IEnumerator UpdateEntityMultipleOperations() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedProductAsync(server, 79.99, 8, withOperationTargets: true);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

                // snippet.update_entity_multiple_operations
                try
                {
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
                        IfMatch = "StUvWxYzAbCdEf",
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

                // The published sample sends a placeholder IfMatch value, which is not the entity tag the service stores. The
                // service answers 412 to a non-matching IfMatch, the sample prints the error, and the product keeps its values.
                // This test pins that behavior until the sample changes. The fix is to pass the entity tag that a read of the
                // product returns.
                var call = await recorder.WaitFor(PNOperationType.PNDataSyncPatchEntity, RecordTimeout, mark);
                Assert.That(call.StatusCode, Is.EqualTo(412), "the patch with the placeholder IfMatch value was not refused with 412");
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Any(text => text.StartsWith("Request can't be executed", StringComparison.Ordinal)),
                    Is.True, "the refused patch printed no error line");
                var stored = await DataSyncEntitiesSupport.ReadEntityAsync(server, Resources.SneakerProduct);
                Assert.That(DataSyncEntitiesSupport.NumberOf(stored.Payload?["price"]), Is.EqualTo(79.99),
                    "the refused patch changed the price");
                var tags = stored.Payload?["tags"] as IEnumerable;
                var tagged = tags != null && tags.Cast<object>().Any(tag => tag?.ToString() == "clearance");
                Assert.That(tagged, Is.False, "the refused patch added the clearance tag");
                Assert.That(stored.Payload?.ContainsKey("displayName") ?? true, Is.False, "the refused patch applied the move");
            }
        }

        // Relationships - other examples

        [UnityTest]
        public IEnumerator GetRelationshipsByEntityBId() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedOwnershipAsync(server, "gold");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetRelationships, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_relationships_by_entity_b_id list");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains("1"), Is.True,
                    "get_relationships_by_entity_b_id did not print a count of 1");
            }
        }

        [UnityTest]
        public IEnumerator GetRelationshipsFilterFast() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedOwnershipAsync(server, "gold");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetRelationships, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_relationships_filter_fast list");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains("1"), Is.True,
                    "get_relationships_filter_fast did not print a count of 1");
            }
        }

        [UnityTest]
        public IEnumerator GetRelationshipsFilter() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedOwnershipAsync(server, "gold");
                // The filter index lags behind writes, so the test waits until the same filter, read with the server client,
                // lists the relationship.
                await Wait.Eventually(
                    async () => (await server.DataSync.GetRelationships(new GetRelationshipsParameters {
                        RelationshipClass = "ProductOwner",
                        Filter = "!(tier == \"platinum\")",
                    })).Result?.Data.Count ?? 0,
                    count => count >= 1,
                    "the filter index lists the seeded relationship",
                    ReceiveTimeout);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetRelationships, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_relationships_filter list");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                Assert.That(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains("1"), Is.True,
                    "get_relationships_filter did not print a count of 1");
            }
        }

        [UnityTest]
        public IEnumerator GetRelationshipsPagination() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedOwnershipAsync(server, "gold");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetRelationships, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_relationships_pagination list");
                DataSyncEntitiesSupport.AssertNoErrorPrinted(Log, logMark);
                var pages = DataSyncEntitiesSupport.PrintedSince(Log, logMark).Where(text => text.StartsWith("Page ", StringComparison.Ordinal)).ToList();
                Assert.That(pages, Is.EqualTo(new[] { "Page 1: 1" }), "get_relationships_pagination did not print one page of one relationship");
            }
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

        [UnityTest]
        public IEnumerator SubscribeToProjectionChannels() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await ArrangeAsync();
                await DataSyncEntitiesSupport.SeedProductAsync(server, 89.99, 12);
                var watch = MessagingWatch.Listen(pubnub);
                var connected = watch.NextConnected(new[] { Resources.SneakerProduct, Resources.SneakerAdminProjection });
                var logMark = Log.Entries.Count;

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

                var connectedStatus = await connected;
                Assert.That(connectedStatus.Error, Is.False, "the projection subscriptions reported an error status");

                // Both projections receive the update, and the listener logs the channel of each event.
                await DataSyncEntitiesSupport.SetProductPriceAsync(server, 999);
                await Wait.Eventually(
                    () => Task.FromResult(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains("update on " + Resources.SneakerProduct)),
                    found => found,
                    "the base projection line",
                    ReceiveTimeout);
                await Wait.Eventually(
                    () => Task.FromResult(DataSyncEntitiesSupport.PrintedSince(Log, logMark).Contains("update on " + Resources.SneakerAdminProjection)),
                    found => found,
                    "the admin projection line",
                    ReceiveTimeout);
            }
        }

        /// <summary>Clears the fixed objects, registers their removal for the teardown, and gives the sample client its token.</summary>
        private static async Task ArrangeAsync() {
            var token = await DataSyncEntitiesSupport.ArrangeAsync(server);
            pubnub.SetAuthToken(token);
        }
    }
}
