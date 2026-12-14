using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Helpers of the Access Manager docs tests. A client with the secret key can grant and revoke tokens, but a request it
    /// signs bypasses Access Manager, so a test that checks a refusal uses a client built without the secret key.
    /// </summary>
    public static class AccessManagerSupport {
        /// <summary>
        /// A tracked client of the role with its secret key, so it can grant and revoke tokens. Its requests are recorded.
        /// The default user id is the one of the support clients.
        /// </summary>
        public static Pubnub Server(Role role, string userId = Resources.DefaultUser) {
            return DocsClients.Recording(role, userId, config => config.SecretKey = Env.KeysOf(role).SecretKey);
        }

        /// <summary>
        /// Adds a PNManagerBehaviour with the keys and the secret key of the role to the host, and initializes it under the
        /// name. The config asset is destroyed after the test. The manager's client is tracked, so the teardown destroys it.
        /// </summary>
        public static PNManagerBehaviour AddServerManager(SampleHost host, Role role, string managerName) {
            var keys = Env.KeysOf(role);
            var asset = UnityEngine.ScriptableObject.CreateInstance<PNConfigAsset>();
            asset.PublishKey = keys.PublishKey;
            asset.SubscribeKey = keys.SubscribeKey;
            asset.SecretKey = keys.SecretKey;
            Cleanup.AfterTest("destroy the " + managerName + " config asset", () => {
                UnityEngine.Object.Destroy(asset);
                return Task.CompletedTask;
            });

            var manager = host.Host.AddComponent<PNManagerBehaviour>();
            manager.pnConfiguration = asset;
            DocsClients.Track(manager.Initialize(managerName));
            return manager;
        }

        /// <summary>
        /// Registers the revoke of a token the test granted, when the token is not empty. The token is never logged by the
        /// helper.
        /// </summary>
        public static void RevokeAfter(Pubnub server, string label, string token) {
            if (string.IsNullOrEmpty(token)) {
                return;
            }

            var value = token;
            Cleanup.AfterTest(label, async () => {
                var revoked = await server.RevokeToken().Token(value).ExecuteAsync();
                return revoked.Status;
            });
        }
    }
}
