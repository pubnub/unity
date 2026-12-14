using System;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Removal of the DataSync users, channels and memberships that the docs samples create. The janitor uses these removals to
    /// clean up the fixed names. A missing object counts as removed.
    /// </summary>
    public static class DataSyncObjectsSupport {
        private const int Attempts = 3;

        /// <summary>Removes a user. A missing user counts as removed, so the status is free of errors or "already gone".</summary>
        public static Task<PNStatus> RemoveUserAsync(Pubnub client, string id) {
            return RemoveWithAsync(() => client.DataSync.DeleteUser(new DeleteUserParameters { Id = id }));
        }

        /// <summary>Removes a channel. The status is free of errors or "already gone".</summary>
        public static Task<PNStatus> RemoveChannelAsync(Pubnub client, string id) {
            return RemoveWithAsync(() => client.DataSync.DeleteChannel(new DeleteChannelParameters { Id = id }));
        }

        /// <summary>Removes a membership. The status is free of errors or "already gone".</summary>
        public static Task<PNStatus> RemoveMembershipAsync(Pubnub client, string id) {
            return RemoveWithAsync(() => client.DataSync.DeleteMembership(new DeleteMembershipParameters { Id = id }));
        }

        /// <summary>The status to report for a cleanup or a reset: null when the object is removed or was already gone.</summary>
        public static PNStatus Reportable(PNStatus status) {
            if (!status.Error || IsGone(status)) {
                return null;
            }

            return status;
        }

        /// <summary>True when the object is already gone: a 404, or the DataSync "Entity not found" answer (HTTP 500, DS-0100).</summary>
        public static bool IsGone(PNStatus status) {
            if (status.StatusCode == 404) {
                return true;
            }

            var information = status.ErrorData?.Information ?? string.Empty;
            return information.Contains("DS-0100") && information.IndexOf("not found", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>One line that names the status, with the redacted error text.</summary>
        public static string Describe(PNStatus status) {
            if (status == null) {
                return "no status";
            }

            return "category " + status.Category + ", status " + status.StatusCode + ", " + Redact.Text(status.ErrorData?.Information);
        }

        /// <summary>
        /// Runs a remove once, and again for a transient failure, at most three times in all. An object that is already gone is
        /// not retried, because the service answers a missing DataSync object with HTTP 500.
        /// </summary>
        private static async Task<PNStatus> RemoveWithAsync<T>(Func<Task<PNResult<T>>> remove) {
            var result = await remove();
            for (var attempt = 1; attempt < Attempts && result.Status.Error && !IsGone(result.Status) && Retry.IsTransient(result.Status); attempt++) {
                await Task.Delay(TimeSpan.FromMilliseconds(500 * attempt));
                result = await remove();
            }

            return result.Status;
        }
    }
}
