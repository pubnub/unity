using System.Collections.Generic;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Every fixed name the live docs snippet tests touch. Data only.
    /// The janitor cleans exactly the names listed here, and never lists objects to find more. The marker lint (rule R1)
    /// fails on a literal channel or channel group name in a snippet region when that literal is not written in this file.
    /// Add a name here in the same change that adds the test that uses it.
    /// </summary>
    public static class Resources {
        // Shared by several areas, so each name has one definition here.

        /// <summary>The user id of the recording and observer clients. The App Context, Presence, Publish and DataSync tests use it.</summary>
        public const string DefaultUser = "docs-snippets-user";

        /// <summary>The channel of the message actions, file, history, presence and publish docs samples.</summary>
        public const string MyChannel = "my_channel";

        /// <summary>The user id the docs samples put in their own configuration. The message action, file, history, presence and publish tests use it.</summary>
        public const string SampleUser = "myUniqueUserId";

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

        // App Context (Entities) samples.

        /// <summary>The user the App Context samples write and read, with its memberships and channel members.</summary>
        public const string SampleMyUuid = "my-uuid";

        /// <summary>The user the remove channel members sample removes from a channel.</summary>
        public const string SampleYourUuid = "your-uuid";

        /// <summary>The user the remove memberships sample removes channels from.</summary>
        public const string SamplePlainUuid = "uuid";

        /// <summary>The channel the App Context samples write, read and remove members from.</summary>
        public const string SampleMyChannel = "my-channel";

        /// <summary>The channel the remove channel metadata sample removes. It is not the channel the other samples write.</summary>
        public const string SampleMyChannelNoDash = "mychannel";

        /// <summary>The channel the remove memberships sample removes from a user's memberships.</summary>
        public const string SampleYourChannel = "your-channel";

        /// <summary>The channel the iterative update sample writes. The test reads it back from the open keyset.</summary>
        public const string SampleTeamChannel = "team.red";

        /// <summary>The fourth channel of the manage memberships sample, which the sample removes.</summary>
        public const string SampleCh4 = "ch4";

        /// <summary>The channels whose metadata the janitor removes.</summary>
        public static readonly IReadOnlyList<string> AppContextChannels = new[] { SampleMyChannel, SampleMyChannelNoDash, SampleTeamChannel };

        /// <summary>The users whose metadata and memberships the janitor removes.</summary>
        public static readonly IReadOnlyList<string> AppContextUsers = new[] { DefaultUser, SampleMyUuid, SampleYourUuid, SamplePlainUuid };

        /// <summary>The channels whose memberships of a listed user the janitor removes.</summary>
        public static readonly IReadOnlyList<string> AppContextMembershipChannels = new[] { SampleMyChannel, SampleYourChannel, Ch1, Ch2, Ch3, SampleCh4 };

        // Storage, MessageActions and Files: the channels and user id of the history, message action and file docs samples.

        /// <summary>The channel the history and delete docs samples read and delete from.</summary>
        public const string HistoryChannel = "history_channel";

        /// <summary>The first channel of the message count docs samples.</summary>
        public const string MessageCountChannel = "message_count_channel";

        /// <summary>The second channel of the multiple channel message count docs sample.</summary>
        public const string MessageCountChannel2 = "message_count_channel2";

        /// <summary>The action owner the remove message action sample passes.</summary>
        public const string MyTestUuid = "mytestuuid";

        /// <summary>The channels whose history the janitor deletes: the channels the storage, message action and file tests store messages on.</summary>
        public static readonly IReadOnlyList<string> HistoryChannels = new[] { MyChannel, HistoryChannel, MessageCountChannel, MessageCountChannel2 };

        // Push and Misc area (push-misc group).

        /// <summary>The FCM device the push docs samples register, list and remove.</summary>
        public const string GoogleDevice = "googleDevice";

        /// <summary>The APNs device the push docs samples register, list and remove. Its id is not a device token.</summary>
        public const string AppleDevice = "appleDevice";

        /// <summary>The APNs2 topic the push docs samples use.</summary>
        public const string PushTopic = "myapptopic";

        /// <summary>The FCM devices the janitor removes the push registrations of.</summary>
        public static readonly IReadOnlyList<string> PushFcmDevices = new[] { GoogleDevice };

        /// <summary>The channel the Misc subscription samples subscribe to.</summary>
        public const string MiscChannel = "misc-channel";

        // Messaging docs tests: the Publish and Presence samples.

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

        // DataSync entities and relationships (Live/DataSync/DataSyncEntitiesDocsTests). The product is SneakerProduct, defined
        // with the messaging names. The janitor removes that product, the relationship and the seller.

        /// <summary>The admin projection channel of the product, which the projection docs sample subscribes to.</summary>
        public const string SneakerAdminProjection = "__admin__product-sneaker-42";

        /// <summary>The seller user the relationship samples use as entity A of the ProductOwner relationship.</summary>
        public const string ProductSeller = "seller-bob";

        /// <summary>The ProductOwner relationship between the seller and the product that the relationship samples read and change.</summary>
        public const string ProductOwnerRelationship = "rel-bob-owns-sneaker-42";

        // DataSync users, channels and memberships (datasync-objects group).

        /// <summary>The DataSync user the user and membership samples create, read, change and remove.</summary>
        public const string SneakerUser = "user-alice";

        /// <summary>The second DataSync user. The tests remove it so the user count of the keyset is exact.</summary>
        public const string SneakerSeller = "seller-bob";

        /// <summary>The DataSync channel the channel and membership samples create, read, change and remove.</summary>
        public const string SummerChannel = "channel-summer-sale";

        /// <summary>The DataSync membership of the sample user in the sample channel.</summary>
        public const string AliceMembership = "membership-alice-summer-sale";

        /// <summary>The DataSync users the janitor removes.</summary>
        public static readonly IReadOnlyList<string> DataSyncUserIds = new[] { SneakerUser, SneakerSeller };

        /// <summary>The DataSync channels the janitor removes.</summary>
        public static readonly IReadOnlyList<string> DataSyncChannelIds = new[] { SummerChannel };

        /// <summary>The DataSync memberships the janitor removes.</summary>
        public static readonly IReadOnlyList<string> DataSyncMembershipIds = new[] { AliceMembership };

        // Getting started and configuration docs tests (getting-started-config group).

        /// <summary>The channel the getting started samples publish to and subscribe to.</summary>
        public const string GettingStartedChannel = "TestChannel";

        /// <summary>The channels whose history the janitor deletes for the getting started docs tests.</summary>
        public static readonly IReadOnlyList<string> GettingStartedChannels = new[] { GettingStartedChannel };
    }
}
