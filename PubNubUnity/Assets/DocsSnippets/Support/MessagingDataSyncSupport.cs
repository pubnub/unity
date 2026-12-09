using System.Collections.Generic;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Setup of the DataSync docs samples of the messaging group. The DataSync keyset has Access Manager on, so the sample's
    /// client gets a token that the server client grants. The server client holds the secret key and writes the product.
    /// </summary>
    public static class MessagingDataSyncSupport {
        /// <summary>A client with the DataSync keys and the secret key. Tracked, so teardown destroys it.</summary>
        public static Pubnub ServerClient() {
            var keys = Env.KeysOf(Role.DataSync);
            var config = new PNConfiguration(new UserId("docs-snippets-server")) {
                PublishKey = keys.PublishKey,
                SubscribeKey = keys.SubscribeKey,
                SecretKey = keys.SecretKey,
            };
            return DocsClients.Track(PubnubApi.Unity.PubnubUnityUtils.NewUnityPubnub(config));
        }

        /// <summary>Grants a token for the product channel and entity to the sample's user. Returns the token.</summary>
        public static async Task<string> GrantSneakerTokenAsync(Pubnub grantor) {
            var resources = new PNTokenResources {
                Channels = new Dictionary<string, PNTokenAuthValues> {
                    { Resources.SneakerProduct, new PNTokenAuthValues { Read = true, Write = true } },
                },
                DataSync = new PNDataSyncTokenScopes {
                    Entities = new Dictionary<string, PNTokenAuthValues> {
                        { Resources.SneakerProduct, new PNTokenAuthValues { Get = true } },
                    },
                    Relationships = new Dictionary<string, PNTokenAuthValues>(),
                    Memberships = new Dictionary<string, PNTokenAuthValues>(),
                },
            };
            var granted = await Retry.Transient(
                () => grantor.GrantToken().TTL(15).AuthorizedUuid(Resources.DefaultUser).Resources(resources).ExecuteAsync(),
                "grant the sneaker token");
            Assertions.NoError(granted.Status, "grant the sneaker token");
            return granted.Result.Token;
        }

        /// <summary>
        /// Creates the product, or reads it back when an earlier run left it behind, sets its baseline price of 100, and
        /// registers its deletion for the end of the test.
        /// </summary>
        public static async Task ArrangeSneakerAsync(Pubnub server) {
            var created = await Retry.Transient(
                () => server.DataSync.CreateEntity(new CreateEntityParameters {
                    Id = Resources.SneakerProduct,
                    EntityClass = "product",
                    EntityClassVersion = 1,
                    Payload = SneakerPayload(100),
                }),
                "create the sneaker product");
            if (created.Status.Error) {
                var existing = await server.DataSync.GetEntity(new GetEntityParameters { Id = Resources.SneakerProduct });
                Assertions.NoError(existing.Status, "create the sneaker product");
            }

            Cleanup.AfterTest("delete the sneaker product", () => DeleteSneakerAsync(server));
            await SetSneakerPriceAsync(server, 100);
        }

        /// <summary>Sets the price of the product and asserts the status.</summary>
        public static async Task SetSneakerPriceAsync(Pubnub server, int price) {
            var set = await server.DataSync.SetEntity(new SetEntityParameters {
                Id = Resources.SneakerProduct,
                EntityClass = "product",
                EntityClassVersion = 1,
                Payload = SneakerPayload(price),
            });
            Assertions.NoError(set.Status, "set the sneaker price");
        }

        /// <summary>Deletes the product and returns its status, for the cleanup.</summary>
        public static async Task<PNStatus> DeleteSneakerAsync(Pubnub admin) {
            var deleted = await admin.DataSync.DeleteEntity(new DeleteEntityParameters { Id = Resources.SneakerProduct });
            return deleted.Status;
        }

        private static Dictionary<string, object> SneakerPayload(int price) {
            return new Dictionary<string, object> {
                { "name", "Sneaker" },
                { "price", price },
                { "stock", 3 },
            };
        }
    }
}
