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

        // App Context (Entities) samples.

        /// <summary>The user id of the recording and observer clients. The App Context tests seed and remove its metadata.</summary>
        public const string DefaultUser = "docs-snippets-user";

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

        /// <summary>The channel of the message actions, file and publish docs samples.</summary>
        public const string MyChannel = "my_channel";

        /// <summary>The channel the history and delete docs samples read and delete from.</summary>
        public const string HistoryChannel = "history_channel";

        /// <summary>The first channel of the message count docs samples.</summary>
        public const string MessageCountChannel = "message_count_channel";

        /// <summary>The second channel of the multiple channel message count docs sample.</summary>
        public const string MessageCountChannel2 = "message_count_channel2";

        /// <summary>The user id the docs samples put in their own configuration.</summary>
        public const string SampleUser = "myUniqueUserId";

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
    }
}
