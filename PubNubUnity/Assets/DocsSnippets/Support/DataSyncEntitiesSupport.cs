using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Setup, cleanup and checks of the DataSync entity and relationship docs tests. The DataSync keyset has Access Manager on,
    /// so the sample client needs a token, and the server client (secret key) grants it. The service answers a missing DataSync
    /// object with HTTP 500 and the DS-0100 "not found" error, so a removal treats that answer as done. The janitor uses the
    /// same removal.
    /// </summary>
    public static class DataSyncEntitiesSupport {
        /// <summary>
        /// Removes the fixed objects of the entity and relationship tests, then registers the same removal for the teardown and
        /// returns the token that grants the sample client access. A failed removal before the test fails the test.
        /// </summary>
        public static async Task<string> ArrangeAsync(Pubnub server) {
            var failed = await RemoveFixedAsync(server);
            Assert.That(failed == null, Is.True,
                "remove the DataSync entities and relationships before the test failed: " + Describe(failed));
            Cleanup.AfterTest("remove the DataSync entities and relationships of the test", () => RemoveFixedAsync(server));
            return await GrantAsync(server);
        }

        /// <summary>Grants the sample client a token for the product, its admin projection, the seller and the relationship.</summary>
        public static async Task<string> GrantAsync(Pubnub server) {
            var resources = new PNTokenResources {
                Channels = new Dictionary<string, PNTokenAuthValues> {
                    { Resources.SneakerProduct, new PNTokenAuthValues { Read = true } },
                    { Resources.SneakerAdminProjection, new PNTokenAuthValues { Read = true } },
                },
                Users = new Dictionary<string, PNTokenAuthValues> {
                    { Resources.ProductSeller, DataSyncAccess() },
                },
                DataSync = new PNDataSyncTokenScopes {
                    Entities = new Dictionary<string, PNTokenAuthValues> {
                        { Resources.SneakerProduct, DataSyncAccess() },
                    },
                    Relationships = new Dictionary<string, PNTokenAuthValues> {
                        { Resources.ProductOwnerRelationship, DataSyncAccess() },
                    },
                },
            };
            var granted = await Retry.Transient(
                () => server.GrantToken().TTL(15).AuthorizedUuid(Resources.DefaultUser).Resources(resources).ExecuteAsync(),
                "grant the entity and relationship sample token");
            Assertions.NoError(granted.Status, "grant the entity and relationship sample token");
            return granted.Result.Token;
        }

        /// <summary>
        /// Removes the relationship, the product and the seller, relationships first. Returns the first failure that is not
        /// "already gone", or null when every object is removed or was missing.
        /// </summary>
        public static async Task<PNStatus> RemoveFixedAsync(Pubnub server) {
            var failures = new List<PNStatus> {
                await RemoveWithAsync(() => server.DataSync.DeleteRelationship(new DeleteRelationshipParameters {
                    Id = Resources.ProductOwnerRelationship,
                })),
                await RemoveWithAsync(() => server.DataSync.DeleteEntity(new DeleteEntityParameters {
                    Id = Resources.SneakerProduct,
                })),
                await RemoveWithAsync(() => server.DataSync.DeleteUser(new DeleteUserParameters {
                    Id = Resources.ProductSeller,
                })),
            };
            return failures.FirstOrDefault(status => status != null);
        }

        /// <summary>Creates the product with the given price and stock.</summary>
        public static async Task SeedProductAsync(Pubnub server, double price, int stock) {
            var payload = ProductPayload(price, stock);

            var created = await Retry.Transient(
                () => server.DataSync.CreateEntity(new CreateEntityParameters {
                    Id = Resources.SneakerProduct,
                    EntityClass = "product",
                    EntityClassVersion = 1,
                    Payload = payload,
                }),
                "seed the product " + Resources.SneakerProduct);
            Assertions.NoError(created.Status, "seed the product " + Resources.SneakerProduct);
        }

        /// <summary>Sets the price of the product through the server client, with the stock the other samples expect.</summary>
        public static async Task SetProductPriceAsync(Pubnub server, double price) {
            var set = await server.DataSync.SetEntity(new SetEntityParameters {
                Id = Resources.SneakerProduct,
                EntityClassVersion = 1,
                Payload = ProductPayload(price, 12),
            });
            Assertions.NoError(set.Status, "set the product price");
        }

        /// <summary>True when the object is already gone: a 404, or the DataSync "Entity not found" answer (HTTP 500, DS-0100).</summary>
        public static bool IsGone(PNStatus status) {
            if (status.StatusCode == 404) {
                return true;
            }

            var information = status.ErrorData?.Information ?? string.Empty;
            return information.Contains("DS-0100") && information.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>The console messages written after the given count of entries, without the retry progress lines.</summary>
        public static List<string> PrintedSince(LogCapture log, int since) {
            return log.Entries.Skip(since)
                .Select(entry => entry.Message)
                .Where(text => !text.StartsWith("retryTransient:", StringComparison.Ordinal))
                .ToList();
        }

        private static Dictionary<string, object> ProductPayload(double price, int stock) {
            return new Dictionary<string, object> {
                { "name", "Retro Sneaker" },
                { "price", price },
                { "stock", stock },
            };
        }

        private static PNTokenAuthValues DataSyncAccess() {
            return new PNTokenAuthValues { Get = true, Create = true, Update = true, Delete = true };
        }

        /// <summary>
        /// Runs a removal once, and again only for a transient failure, at most three times in all. An object that is already gone
        /// is not retried. Returns the status to report, or null when the object is removed or was missing.
        /// </summary>
        private static async Task<PNStatus> RemoveWithAsync<T>(Func<Task<PNResult<T>>> remove) {
            var result = await remove();
            for (var attempt = 1; attempt < 3 && result.Status.Error && !IsGone(result.Status) && Retry.IsTransient(result.Status); attempt++) {
                await Task.Delay(TimeSpan.FromMilliseconds(500 * attempt));
                result = await remove();
            }

            return result.Status.Error && !IsGone(result.Status) ? result.Status : null;
        }

        private static string Describe(PNStatus status) {
            if (status == null) {
                return "no status";
            }

            return "category " + status.Category + ", status " + status.StatusCode + ", " + Redact.Text(status.ErrorData?.Information);
        }
    }
}
