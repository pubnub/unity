using System.Collections.Generic;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Every fixed name the live docs snippet tests touch. Data only.
    /// The janitor cleans exactly the names listed here, and never lists objects to find more. The marker lint (rule R1)
    /// fails on a literal channel or channel group name in a snippet region when that literal is not written in this file.
    /// Add a name here in the same change that adds the test that uses it.
    /// </summary>
    public static class Resources {
        /// <summary>The channel group of the channel group docs samples.</summary>
        public const string Cg1 = "cg1";

        /// <summary>The channel group of the remove and delete docs samples.</summary>
        public const string Family = "family";

        /// <summary>A channel of the channel group docs samples.</summary>
        public const string Ch1 = "ch1";

        /// <summary>A channel of the channel group docs samples.</summary>
        public const string Ch2 = "ch2";

        /// <summary>A channel of the channel group docs samples.</summary>
        public const string Ch3 = "ch3";

        /// <summary>The channel the remove sample removes from the family group.</summary>
        public const string Son = "son";

        /// <summary>The channel that stays in the family group after the remove sample runs.</summary>
        public const string Daughter = "daughter";

        /// <summary>The channel groups the janitor deletes on the open keyset.</summary>
        public static readonly IReadOnlyList<string> ChannelGroups = new[] { Cg1, Family };

        // Messaging docs tests: the Publish and Presence samples.

        /// <summary>The channel of the publish, subscribe and presence samples.</summary>
        public const string MyChannel = "my_channel";

        /// <summary>A second channel of the subscribe samples.</summary>
        public const string MyChannel1 = "my_channel1";

        /// <summary>A third channel of the subscribe samples.</summary>
        public const string MyChannel2 = "my_channel2";

        /// <summary>The second channel of the here now channel group sample.</summary>
        public const string HereNowChannel2 = "my_channel_2";

        /// <summary>The channel of the publish with metadata sample, whose history the test reads.</summary>
        public const string SuchChannel = "suchChannel";

        /// <summary>The channel of the publish and here now samples.</summary>
        public const string CoolChannel = "coolChannel";

        /// <summary>The second channel of the here now samples.</summary>
        public const string CoolChannel2 = "coolChannel2";

        /// <summary>The channel of the fire sample.</summary>
        public const string FireChannel = "my-channel";

        /// <summary>The channel of the signal sample.</summary>
        public const string SignalChannel = "foo";

        /// <summary>The channel of the subscribe and entity samples.</summary>
        public const string ChannelName = "channelName";

        /// <summary>The first channel of the subscription set samples.</summary>
        public const string Channel1 = "channel1";

        /// <summary>The second channel of the subscription set samples.</summary>
        public const string Channel2 = "channel2";

        /// <summary>The channel of the listener sample that subscribes to it second.</summary>
        public const string First = "first";

        /// <summary>The channel of the awesome state sample.</summary>
        public const string AwesomeChannel = "awesomeChannel";

        /// <summary>The channel the where now samples subscribe to.</summary>
        public const string WhereNowChannel = "docs-snippets-where-now";

        /// <summary>The wildcard subscription of the wildcard sample.</summary>
        public const string WildcardChannel = "foo.*";

        /// <summary>A channel the wildcard sample's subscription matches.</summary>
        public const string WildcardMember = "foo.bar";

        /// <summary>The product channel and entity of the DataSync samples.</summary>
        public const string SneakerProduct = "product-sneaker-42";

        /// <summary>A channel of the channel group of the create channel group sample.</summary>
        public const string ChannelGroupMember = "channelGroupMember";

        /// <summary>The channel of the channel metadata sample.</summary>
        public const string ChannelMetadataId = "channelMetadata";

        /// <summary>The user of the user metadata sample.</summary>
        public const string UserMetadataId = "userMetadata";

        /// <summary>The first channel group of the subscription set and listener samples.</summary>
        public const string ChannelGroup1 = "channel_group_1";

        /// <summary>The second channel group of the subscription set and listener samples.</summary>
        public const string ChannelGroup2 = "channel_group_2";

        /// <summary>The channel group of the awesome state sample.</summary>
        public const string AwesomeChannelGroup = "awesomeChannelGroup";

        /// <summary>The channel group of the create channel group and subscription set samples.</summary>
        public const string ChannelGroupName = "channelGroupName";

        /// <summary>The second channel group of the unsubscribe and subscribe samples.</summary>
        public const string Cg2 = "cg2";

        /// <summary>The third channel group of the unsubscribe and presence samples.</summary>
        public const string Cg3 = "cg3";

        /// <summary>The channel group of the here now channel group sample.</summary>
        public const string HereNowGroup = "my_group";

        /// <summary>The user id the publish and presence samples use for their client.</summary>
        public const string SampleUser = "myUniqueUserId";

        /// <summary>The user id of the client the docs tests build by default.</summary>
        public const string DefaultUser = "docs-snippets-user";

        /// <summary>The user that joins a channel in the presence tests.</summary>
        public const string PresenceOccupant = "docs-snippets-occupant";

        /// <summary>The user id of the get and set presence state samples.</summary>
        public const string SuchUuid = "suchUUID";

        /// <summary>The user id the where now sample watches.</summary>
        public const string SomeOtherUuid = "some-other-uuid";

        /// <summary>The channel groups the messaging tests create or subscribe to, which the janitor deletes.</summary>
        public static readonly IReadOnlyList<string> MessagingChannelGroups = new[] {
            Cg2, Cg3, ChannelGroup1, ChannelGroup2, AwesomeChannelGroup, ChannelGroupName, HereNowGroup,
        };

        /// <summary>The channel metadata the messaging tests set, which the janitor removes.</summary>
        public static readonly IReadOnlyList<string> MessagingChannelMetadata = new[] { ChannelMetadataId };

        /// <summary>The user metadata the messaging tests set, which the janitor removes.</summary>
        public static readonly IReadOnlyList<string> MessagingUuidMetadata = new[] { UserMetadataId };
    }
}
