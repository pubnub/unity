using System.Collections.Generic;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Every fixed name the live docs snippet tests touch. Data only.
    /// The janitor cleans exactly the names listed here, and never lists objects to find more. The marker lint (rule R1)
    /// fails on a literal channel or channel group name in a snippet region when that literal is not written in this file.
    /// Add a name here in the same change that adds the test that uses it.
    /// </summary>
    internal static class Resources {
        // Shared by several test classes, so each name has one definition here.

        /// <summary>The user id of the recording and observer clients. The App Context, Presence, Publish and DataSync tests use it.</summary>
        internal const string DefaultUser = "docs-snippets-user";

        /// <summary>The channel of the message actions, file, history, presence and publish docs samples.</summary>
        internal const string MyChannel = "my_channel";

        /// <summary>The user id the docs samples put in their own configuration. The message action, file, history, presence and publish tests use it.</summary>
        internal const string SampleUser = "myUniqueUserId";

        /// <summary>The channel group of the channel group docs samples.</summary>
        internal const string Cg1 = "cg1";

        /// <summary>A channel of the channel group docs samples.</summary>
        internal const string Ch1 = "ch1";

        /// <summary>A channel of the channel group docs samples.</summary>
        internal const string Ch2 = "ch2";

        /// <summary>A channel of the channel group docs samples.</summary>
        internal const string Ch3 = "ch3";

        /// <summary>The channel groups the janitor deletes on the open keyset.</summary>
        public static readonly IReadOnlyList<string> ChannelGroups = new[] { Cg1 };

        // App Context (Entities) samples. The metadata sample seeds the default user and removes it in its teardown.

        /// <summary>The users whose metadata the janitor removes.</summary>
        public static readonly IReadOnlyList<string> AppContextUsers = new[] { DefaultUser };

        /// <summary>The channel the fire docs sample publishes to. The fire test watches it to prove that no subscriber receives the fire.</summary>
        internal const string SampleMyChannel = "my-channel";

        /// <summary>The action owner the remove message action sample passes. The request fails before it is sent, so nothing is cleaned.</summary>
        internal const string MyTestUuid = "mytestuuid";

        /// <summary>The channels whose history the janitor deletes: the channel the message action tests publish to.</summary>
        public static readonly IReadOnlyList<string> HistoryChannels = new[] { MyChannel };

        // Push docs tests (push-misc group).

        /// <summary>The FCM device the push docs samples register, list and remove.</summary>
        internal const string GoogleDevice = "googleDevice";

        /// <summary>The APNs device the push docs samples register, list and remove. Its id is not a device token.</summary>
        internal const string AppleDevice = "appleDevice";

        /// <summary>The APNs2 topic the push docs samples use.</summary>
        internal const string PushTopic = "myapptopic";

        /// <summary>The FCM devices the janitor removes the push registrations of.</summary>
        public static readonly IReadOnlyList<string> PushFcmDevices = new[] { GoogleDevice };

        // Messaging docs tests: the Publish and Presence samples.

        /// <summary>A second channel of the subscribe samples.</summary>
        internal const string MyChannel1 = "my_channel1";

        /// <summary>A third channel of the subscribe samples.</summary>
        internal const string MyChannel2 = "my_channel2";

        /// <summary>The channel of the publish with metadata sample, whose history the test reads.</summary>
        internal const string SuchChannel = "suchChannel";

        /// <summary>The channel of the publish and here now samples.</summary>
        internal const string CoolChannel = "coolChannel";

        /// <summary>The second channel of the here now samples.</summary>
        internal const string CoolChannel2 = "coolChannel2";

        /// <summary>The channel of the signal sample.</summary>
        internal const string SignalChannel = "foo";

        /// <summary>The channel of the subscribe and entity samples.</summary>
        internal const string ChannelName = "channelName";

        /// <summary>The first channel of the subscription set samples.</summary>
        internal const string Channel1 = "channel1";

        /// <summary>The second channel of the subscription set samples.</summary>
        internal const string Channel2 = "channel2";

        /// <summary>The channel of the listener sample that subscribes to it second.</summary>
        internal const string First = "first";

        /// <summary>The channel of the awesome state sample.</summary>
        internal const string AwesomeChannel = "awesomeChannel";

        /// <summary>The channel the where now samples subscribe to.</summary>
        internal const string WhereNowChannel = "docs-snippets-where-now";

        /// <summary>The wildcard subscription of the wildcard sample.</summary>
        internal const string WildcardChannel = "foo.*";

        /// <summary>A channel the wildcard sample's subscription matches.</summary>
        internal const string WildcardMember = "foo.bar";

        /// <summary>The product channel and entity of the DataSync samples.</summary>
        internal const string SneakerProduct = "product-sneaker-42";

        /// <summary>A channel of the channel group of the create channel group sample.</summary>
        internal const string ChannelGroupMember = "channelGroupMember";

        /// <summary>The channel of the channel metadata sample.</summary>
        internal const string ChannelMetadataId = "channelMetadata";

        /// <summary>The user of the user metadata sample.</summary>
        internal const string UserMetadataId = "userMetadata";

        /// <summary>The first channel group of the subscription set and listener samples.</summary>
        internal const string ChannelGroup1 = "channel_group_1";

        /// <summary>The second channel group of the subscription set and listener samples.</summary>
        internal const string ChannelGroup2 = "channel_group_2";

        /// <summary>The channel group of the create channel group and subscription set samples.</summary>
        internal const string ChannelGroupName = "channelGroupName";

        /// <summary>The channel group of the awesome state sample. The sample sets presence state on it, and the janitor removes it.</summary>
        internal const string AwesomeChannelGroup = "awesomeChannelGroup";

        /// <summary>The second channel group of the unsubscribe and subscribe samples.</summary>
        internal const string Cg2 = "cg2";

        /// <summary>The third channel group of the unsubscribe and presence samples.</summary>
        internal const string Cg3 = "cg3";

        /// <summary>The user that joins a channel in the presence tests.</summary>
        internal const string PresenceOccupant = "docs-snippets-occupant";

        /// <summary>The user id of the get and set presence state samples.</summary>
        internal const string SuchUuid = "suchUUID";

        /// <summary>The channel groups the messaging tests create or subscribe to, which the janitor deletes.</summary>
        public static readonly IReadOnlyList<string> MessagingChannelGroups = new[] {
            Cg2, Cg3, ChannelGroup1, ChannelGroup2, AwesomeChannelGroup, ChannelGroupName,
        };

        /// <summary>The channel metadata the messaging tests set, which the janitor removes.</summary>
        public static readonly IReadOnlyList<string> MessagingChannelMetadata = new[] { ChannelMetadataId };

        /// <summary>The user metadata the messaging tests set, which the janitor removes.</summary>
        public static readonly IReadOnlyList<string> MessagingUuidMetadata = new[] { UserMetadataId };

        // DataSync entities and relationships (Live/DataSync/DataSyncEntitiesDocsTests). The product is SneakerProduct, defined
        // with the messaging names. The janitor removes that product, the relationship and the seller.

        /// <summary>The admin projection channel of the product, which the projection docs sample subscribes to.</summary>
        internal const string SneakerAdminProjection = "__admin__product-sneaker-42";

        /// <summary>The seller user the relationship samples use as entity A of the ProductOwner relationship. The janitor removes it with the product.</summary>
        internal const string ProductSeller = "seller-bob";

        /// <summary>The ProductOwner relationship between the seller and the product that the relationship samples read and change.</summary>
        internal const string ProductOwnerRelationship = "rel-bob-owns-sneaker-42";

        // Getting started and configuration docs tests (getting-started-config group).

        /// <summary>The channel the getting started samples publish to and subscribe to.</summary>
        internal const string GettingStartedChannel = "TestChannel";

        /// <summary>The channels whose history the janitor deletes for the getting started docs tests.</summary>
        public static readonly IReadOnlyList<string> GettingStartedChannels = new[] { GettingStartedChannel };
    }
}
