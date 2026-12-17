namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>The keysets the docs snippet tests run against.</summary>
    public enum Role {
        Open,
        Pam,
        DataSync
    }

    /// <summary>Publish, subscribe and optional secret key of one keyset.</summary>
    public sealed class Keys {
        /// <summary>Creates the keys of one keyset. The secret key is null when the keyset has none.</summary>
        public Keys(string publishKey, string subscribeKey, string secretKey) {
            PublishKey = publishKey;
            SubscribeKey = subscribeKey;
            SecretKey = secretKey;
        }

        /// <summary>The publish key.</summary>
        public string PublishKey { get; }

        /// <summary>The subscribe key.</summary>
        public string SubscribeKey { get; }

        /// <summary>The secret key, or null.</summary>
        public string SecretKey { get; }
    }
}
