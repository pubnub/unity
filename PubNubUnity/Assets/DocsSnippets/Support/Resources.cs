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
