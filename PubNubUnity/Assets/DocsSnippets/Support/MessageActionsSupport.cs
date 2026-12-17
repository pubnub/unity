using System;
using System.Linq;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>Recorded requests and reads shared by the message action docs tests.</summary>
    public static class MessageActionsSupport {
        /// <summary>The message actions of the sample channel, from a get message actions of the client. Throws when the request fails.</summary>
        public static async Task<PNMessageActionItem[]> ListedActionsAsync(Pubnub client) {
            var result = await client.GetMessageActions()
                .Channel(Resources.MyChannel)
                .ExecuteAsync();
            if (result.Status.Error) {
                throw new InvalidOperationException(
                    "get message actions failed: category " + result.Status.Category + ", status " + result.Status.StatusCode);
            }

            return result.Result?.MessageActions.ToArray() ?? Array.Empty<PNMessageActionItem>();
        }

        /// <summary>The action timetokens on the sample channel, from a get message actions of the client.</summary>
        public static async Task<long[]> ActionTimetokensAsync(Pubnub client) {
            var actions = await ListedActionsAsync(client);
            return actions.Select(item => item.ActionTimetoken).ToArray();
        }
    }
}
