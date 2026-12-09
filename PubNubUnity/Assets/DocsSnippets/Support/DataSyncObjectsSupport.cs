using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Setup, cleanup and checks of the DataSync users, channels and memberships docs tests. The keyset has Access Manager on.
    /// The server client holds the secret key and reads and writes every object. The sample client gets a token that grants
    /// it the objects of the samples only, so the samples run with the access they document.
    /// </summary>
    public static class DataSyncObjectsSupport {
        private const int Attempts = 3;
        private const string RequestErrorPrefix = "Request can't be executed due to error:";
        private static readonly TimeSpan Backoff = TimeSpan.FromMilliseconds(500);

        /// <summary>
        /// Removes the fixed objects, then grants the sample client a token for them. Every removal of the test goes into the
        /// teardown, so the next test starts from the same state.
        /// </summary>
        /// <param name="server">The client with the secret key.</param>
        /// <param name="client">The sample client. It receives the token.</param>
        public static async Task ArrangeAsync(Pubnub server, Pubnub client) {
            var failed = await RemoveFixedObjectsAsync(server);
            Assert.That(failed == null, Is.True, "remove the DataSync objects before the test failed: " + Describe(failed));
            Cleanup.AfterTest("remove the DataSync objects of the test", () => RemoveFixedObjectsAsync(server));
            client.SetAuthToken(await GrantSampleTokenAsync(server));
        }

        /// <summary>
        /// Removes the fixed memberships, users and channels, memberships first. Returns the first failure that is not "already
        /// gone", or null.
        /// </summary>
        public static async Task<PNStatus> RemoveFixedObjectsAsync(Pubnub server) {
            var removals = new List<PNStatus> {
                await RemoveMembershipAsync(server, Resources.AliceMembership),
                await RemoveUserAsync(server, Resources.SneakerUser),
                await RemoveUserAsync(server, Resources.SneakerSeller),
                await RemoveChannelAsync(server, Resources.SummerChannel),
            };
            return removals.Select(Reportable).FirstOrDefault(status => status != null);
        }

        /// <summary>Creates the user Alice, or reads it back when an earlier try of the same create reached the service.</summary>
        public static async Task SeedUserAsync(Pubnub server, string id, string name, string type) {
            var created = await CreateWithRunUniqueIdAsync(
                () => server.DataSync.CreateUser(new CreateUserParameters {
                    Id = id,
                    EntityClassVersion = 1,
                    Payload = new Dictionary<string, object> {
                        { "name", name },
                        { "type", type },
                    },
                }),
                () => server.DataSync.GetUser(new GetUserParameters { Id = id }),
                "seed the user " + id);
            Assertions.NoError(created.Status, "seed the user " + id);
        }

        /// <summary>Creates the channel of the samples, or reads it back when an earlier try of the same create reached the service.</summary>
        public static async Task SeedChannelAsync(Pubnub server) {
            var created = await CreateWithRunUniqueIdAsync(
                () => server.DataSync.CreateChannel(new CreateChannelParameters {
                    Id = Resources.SummerChannel,
                    EntityClassVersion = 1,
                    Payload = new Dictionary<string, object> {
                        { "name", "Summer Sale" },
                        { "type", "promotion" },
                    },
                }),
                () => server.DataSync.GetChannel(new GetChannelParameters { Id = Resources.SummerChannel }),
                "seed the channel " + Resources.SummerChannel);
            Assertions.NoError(created.Status, "seed the channel " + Resources.SummerChannel);
        }

        /// <summary>Seeds the user and the channel of the membership, then the membership of the user in the channel with the given role.</summary>
        public static async Task SeedMembershipAsync(Pubnub server, string role) {
            await SeedUserAsync(server, Resources.SneakerUser, "Alice", "shopper");
            await SeedChannelAsync(server);
            var created = await CreateWithRunUniqueIdAsync(
                () => server.DataSync.CreateMembership(new CreateMembershipParameters {
                    Id = Resources.AliceMembership,
                    ChannelId = Resources.SummerChannel,
                    UserId = Resources.SneakerUser,
                    MembershipClassVersion = 1,
                    Payload = new Dictionary<string, object> { { "role", role } },
                }),
                () => server.DataSync.GetMembership(new GetMembershipParameters { Id = Resources.AliceMembership }),
                "seed the membership " + Resources.AliceMembership);
            Assertions.NoError(created.Status, "seed the membership " + Resources.AliceMembership);
        }

        /// <summary>Reads a user with the server client. The status must be free of errors.</summary>
        public static async Task<PNDataSyncUserResult> ReadUserAsync(Pubnub server, string id) {
            var result = await server.DataSync.GetUser(new GetUserParameters { Id = id });
            Assertions.NoError(result.Status, "read the user " + id);
            return result.Result;
        }

        /// <summary>Reads a channel with the server client. The status must be free of errors.</summary>
        public static async Task<PNDataSyncChannelResult> ReadChannelAsync(Pubnub server, string id) {
            var result = await server.DataSync.GetChannel(new GetChannelParameters { Id = id });
            Assertions.NoError(result.Status, "read the channel " + id);
            return result.Result;
        }

        /// <summary>Reads a membership with the server client. The status must be free of errors.</summary>
        public static async Task<PNDataSyncMembershipResult> ReadMembershipAsync(Pubnub server, string id) {
            var result = await server.DataSync.GetMembership(new GetMembershipParameters { Id = id });
            Assertions.NoError(result.Status, "read the membership " + id);
            return result.Result;
        }

        /// <summary>The number of users a list call returns. Zero when the answer holds no result.</summary>
        public static async Task<int> CountUsersAsync(Pubnub server, GetUsersParameters parameters) {
            var listed = await server.DataSync.GetUsers(parameters);
            return listed.Result?.Data.Count ?? 0;
        }

        /// <summary>The number of channels a list call returns. Zero when the answer holds no result.</summary>
        public static async Task<int> CountChannelsAsync(Pubnub server, GetChannelsParameters parameters) {
            var listed = await server.DataSync.GetChannels(parameters);
            return listed.Result?.Data.Count ?? 0;
        }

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

        /// <summary>The console lines the sample printed since the mark. Pass the entry count taken before the sample ran.</summary>
        public static List<string> PrintedSince(LogCapture log, int mark) {
            return log.Entries.Skip(mark).Select(entry => entry.Message).ToList();
        }

        /// <summary>Waits until the console holds lines that the accept check takes, then returns the lines printed since the mark.</summary>
        public static Task<List<string>> AwaitPrintedAsync(LogCapture log, int mark, Func<List<string>, bool> accept, string label) {
            return Wait.Eventually(() => Task.FromResult(PrintedSince(log, mark)), accept, label);
        }

        /// <summary>True when the lines hold a request error that a sample printed.</summary>
        public static bool RequestErrorPrinted(IEnumerable<string> lines) {
            return lines.Any(line => line.StartsWith(RequestErrorPrefix, StringComparison.Ordinal));
        }

        /// <summary>Asserts that the sample printed no request error since the mark.</summary>
        public static void AssertNoRequestError(LogCapture log, int mark) {
            var printed = RequestErrorPrinted(PrintedSince(log, mark));
            Assert.That(printed, Is.False, "the sample printed a request error");
        }

        /// <summary>The lines of a page sample since the mark, one per page.</summary>
        public static List<string> PageLines(IEnumerable<string> lines) {
            return lines.Where(line => line.StartsWith("Page ", StringComparison.Ordinal)).ToList();
        }

        private static async Task<string> GrantSampleTokenAsync(Pubnub server) {
            var resources = new PNTokenResources {
                Channels = new Dictionary<string, PNTokenAuthValues> {
                    { Resources.SneakerUser, new PNTokenAuthValues { Read = true } },
                    { Resources.SummerChannel, DataSyncAccess() },
                },
                Users = new Dictionary<string, PNTokenAuthValues> {
                    { Resources.SneakerUser, DataSyncAccess() },
                },
                DataSync = new PNDataSyncTokenScopes {
                    Entities = new Dictionary<string, PNTokenAuthValues>(),
                    Relationships = new Dictionary<string, PNTokenAuthValues>(),
                    Memberships = new Dictionary<string, PNTokenAuthValues> {
                        { Resources.AliceMembership, DataSyncAccess() },
                    },
                },
            };
            var granted = await Retry.Transient(
                () => server.GrantToken().TTL(15).AuthorizedUuid(Resources.DefaultUser).Resources(resources).ExecuteAsync(),
                "grant the DataSync objects token");
            Assertions.NoError(granted.Status, "grant the DataSync objects token");
            return granted.Result.Token;
        }

        private static PNTokenAuthValues DataSyncAccess() {
            return new PNTokenAuthValues { Get = true, Create = true, Update = true, Delete = true };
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

        /// <summary>
        /// Creates an object with a fixed id. When an earlier try (after a transient failure) answered with a conflict, the object
        /// already exists, so the read-back answers instead. The helpers never throw for an error status.
        /// </summary>
        private static async Task<PNResult<T>> CreateWithRunUniqueIdAsync<T>(
            Func<Task<PNResult<T>>> create,
            Func<Task<PNResult<T>>> readBack,
            string label) {
            for (var attempt = 1; ; attempt++) {
                PNResult<T> result;
                try {
                    result = await create();
                } catch (Exception ex) when (Retry.IsTransient(ex) && attempt < Attempts) {
                    Progress(label, attempt, "exception " + ex.GetType().Name);
                    await Task.Delay(BackoffFor(attempt));
                    continue;
                }

                if (attempt > 1 && result.Status.Error && result.Status.StatusCode == 409) {
                    return await readBack();
                }

                if (Retry.IsTransient(result.Status) && attempt < Attempts) {
                    Progress(label, attempt, result.Status.Category + " " + result.Status.StatusCode);
                    await Task.Delay(BackoffFor(attempt));
                    continue;
                }

                return result;
            }
        }

        private static TimeSpan BackoffFor(int attempt) {
            return TimeSpan.FromTicks(Backoff.Ticks * (1L << (attempt - 1)));
        }

        private static void Progress(string label, int attempt, string after) {
            UnityEngine.Debug.Log(Redact.Text("retryTransient: " + label + ": attempt " + attempt + " of " + Attempts + " after " + after));
        }
    }
}
