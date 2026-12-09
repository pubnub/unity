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

        /// <summary>A tracked client with the role's publish and subscribe keys, no secret key, and a recorder.</summary>
        public static Pubnub Recording(Role role, string userId = "docs-snippets-user") {
            return Build(role, userId);
        }

        /// <summary>A new tracked client, for observing a channel or a group from another client.</summary>
        public static Pubnub Observer(Role role, string userId = "docs-snippets-observer") {
            return Build(role, userId);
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

        private static Pubnub Build(Role role, string userId) {
            var keys = Env.KeysOf(role);
            var config = new PNConfiguration(new UserId(userId)) {
                PublishKey = keys.PublishKey,
                SubscribeKey = keys.SubscribeKey,
            };

            var recorder = new RecordingHttpClientService(config);
            var pubnub = PubnubUnityUtils.NewUnityPubnub(config, customIHttpClientService: recorder);
            recorders.Add(pubnub, recorder);
            return Track(pubnub);
        }
    }
}
