using System;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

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

        /// <summary>
        /// The token of the JSON result that a sample logged, read from the capture. Returns null when no logged JSON object
        /// has a string Token property.
        /// </summary>
        public static string TokenOfLoggedJson(LogCapture log) {
            foreach (var entry in log.Entries) {
                if (!entry.Message.StartsWith("{", StringComparison.Ordinal)) {
                    continue;
                }

                try {
                    var token = JObject.Parse(entry.Message)["Token"];
                    if (token != null && token.Type == JTokenType.String) {
                        return token.Value<string>();
                    }
                } catch (JsonException) {
                    // Not the result line of the sample.
                }
            }

            return null;
        }

        /// <summary>The last non-empty plain log message of the capture, or null. A sample that logs its token alone uses it.</summary>
        public static string LastPlainLine(LogCapture log) {
            return log.Entries
                .Where(entry => entry.Type == UnityEngine.LogType.Log && entry.Message.Length > 0)
                .Select(entry => entry.Message)
                .LastOrDefault();
        }
    }
}
