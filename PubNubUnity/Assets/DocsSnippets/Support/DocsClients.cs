using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Builds the clients the docs snippet tests use, through PubnubUnityUtils.NewUnityPubnub, and keeps track of them so
    /// teardown can destroy them. Every client has a recording transport.
    /// </summary>
    public static class DocsClients {
        private static readonly object gate = new object();
        private static readonly List<Pubnub> tracked = new List<Pubnub>();
        private static readonly ConditionalWeakTable<Pubnub, RecordingHttpClientService> recorders =
            new ConditionalWeakTable<Pubnub, RecordingHttpClientService>();

        /// <summary>
        /// A tracked client with the role's publish and subscribe keys, no secret key, and a recorder. The configure action,
        /// when given, changes the configuration before the client is built, such as its log level.
        /// </summary>
        public static Pubnub Recording(Role role, string userId = "docs-snippets-user", Action<PNConfiguration> configure = null) {
            return Build(role, userId, configure);
        }

        /// <summary>A new tracked client, for observing a channel or a group from another client.</summary>
        public static Pubnub Observer(Role role, string userId = "docs-snippets-observer") {
            return Build(role, userId, configure: null);
        }

        /// <summary>Tracks a client that a sample or a test built itself, and returns it.</summary>
        public static T Track<T>(T client) where T : Pubnub {
            lock (gate) {
                tracked.Add(client);
            }

            return client;
        }

        /// <summary>The recorder of a client built here. Throws for a client without one.</summary>
        public static RecordingHttpClientService RecorderOf(Pubnub client) {
            if (recorders.TryGetValue(client, out var recorder)) {
                return recorder;
            }

            throw new InvalidOperationException("the client was not built by DocsClients, it has no recorder");
        }

        /// <summary>
        /// Unsubscribes every tracked client, newest first, so the service sees each user leave before the clients are destroyed.
        /// A failure prints one line and never throws.
        /// </summary>
        internal static void UnsubscribeAll() {
            foreach (var client in NewestFirst()) {
                try {
                    client.UnsubscribeAll<object>();
                } catch (Exception ex) {
                    UnityEngine.Debug.Log("docs snippets: leave failed for a tracked client: " + Redact.Text(ex.Message));
                }
            }
        }

        /// <summary>Destroys every tracked client, newest first, then clears the list. A failure prints one line and never throws.</summary>
        internal static void DestroyAll() {
            List<Pubnub> clients;
            lock (gate) {
                clients = new List<Pubnub>(tracked);
                clients.Reverse();
                tracked.Clear();
            }

            foreach (var client in clients) {
                try {
                    client.Destroy();
                } catch (Exception ex) {
                    UnityEngine.Debug.Log("docs snippets: destroy failed for a tracked client: " + Redact.Text(ex.Message));
                }
            }
        }

        private static List<Pubnub> NewestFirst() {
            lock (gate) {
                var newest = new List<Pubnub>(tracked);
                newest.Reverse();
                return newest;
            }
        }

        private static Pubnub Build(Role role, string userId, Action<PNConfiguration> configure) {
            var keys = Env.KeysOf(role);
            var config = new PNConfiguration(new UserId(userId)) {
                PublishKey = keys.PublishKey,
                SubscribeKey = keys.SubscribeKey,
            };
            configure?.Invoke(config);

            var recorder = new RecordingHttpClientService(config);
            var pubnub = PubnubUnityUtils.NewUnityPubnub(config, customIHttpClientService: recorder);
            recorders.Add(pubnub, recorder);
            return Track(pubnub);
        }
    }
}
