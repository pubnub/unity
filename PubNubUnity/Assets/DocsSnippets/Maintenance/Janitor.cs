using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using PubnubApi.Unity.DocsSnippets.Support;

namespace PubnubApi.Unity.DocsSnippets.Maintenance {
    /// <summary>
    /// Removes the test objects named in Support/Resources.cs on the keysets of the roles that have keys. It cleans exactly
    /// the listed names, and never lists objects to find more. A missing object (404) is not a failure, so a second pass
    /// makes the same calls. Each role prints one summary line with its call, removal and failure counts.
    /// </summary>
    public static class Janitor {
        private const string JanitorUser = "docs-snippets-janitor";

        /// <summary>Cleans the listed names on every role with keys, prints one summary line per role, and throws when a call failed.</summary>
        /// <param name="roles">The roles to clean. A role without keys is skipped with a line in the log.</param>
        public static async Task RunAsync(IReadOnlyCollection<Role> roles) {
            var failed = new List<string>();
            foreach (var role in roles) {
                if (!Env.HasRole(role)) {
                    Say("janitor: " + RoleName(role) + " skipped, no keys");
                    continue;
                }

                var report = new Report(role);
                try {
                    await CleanRoleAsync(role, report);
                } catch (Exception ex) {
                    report.Failed("the role run", ex.Message);
                }

                Say(report.Summary());
                if (report.Failures > 0) {
                    failed.Add(RoleName(role) + " " + report.Failures + " failed call(s)");
                }
            }

            if (failed.Count > 0) {
                throw new InvalidOperationException("janitor: " + string.Join("; ", failed) + ". The lines above name them.");
            }
        }

        private static async Task CleanRoleAsync(Role role, Report report) {
            // DataSync keyset: the fixed relationship, product and seller of the entity docs tests.
            if (role == Role.DataSync) {
                await CleanDataSyncEntitiesAsync(report);
                return;
            }

            // Access Manager keyset: only its application level grant is revoked.
            if (role == Role.Pam) {
                await RevokeApplicationGrantAsync(report);
                return;
            }

            // Open keyset: the channel groups, App Context, history, push, messaging and getting started tests.
            var client = NewClient(role, JanitorUser);
            try {
                foreach (var group in Support.Resources.ChannelGroups) {
                    await report.CallAsync(
                        "delete channel group " + group,
                        () => client.DeleteChannelGroup().ChannelGroup(group).ExecuteAsync());
                }

                await CleanAppContextAsync(client, report);

                // Storage and MessageActions: the history of the channel the message action tests publish to.
                foreach (var channel in Support.Resources.HistoryChannels) {
                    await report.CallAsync(
                        "delete history of " + channel,
                        () => client.DeleteMessages().Channel(channel).ExecuteAsync());
                }

                // Push docs tests: the FCM registrations of the push docs tests. The APNs device id of the samples is not a device
                // token, so the tests remove its registrations in their own teardown and the janitor does not list it.
                foreach (var device in Support.Resources.PushFcmDevices) {
                    await report.CallAsync(
                        "remove the FCM registrations of " + device,
                        () => client.RemoveAllPushNotificationsFromDeviceWithPushToken()
                            .PushType(PNPushType.FCM)
                            .DeviceId(device)
                            .ExecuteAsync());
                }

                // Messaging docs tests (Publish and Presence samples).
                foreach (var group in Support.Resources.MessagingChannelGroups) {
                    await report.CallAsync(
                        "delete channel group " + group,
                        () => client.DeleteChannelGroup().ChannelGroup(group).ExecuteAsync());
                }

                foreach (var channel in Support.Resources.MessagingChannelMetadata) {
                    await report.CallAsync(
                        "remove channel metadata " + channel,
                        () => client.RemoveChannelMetadata().Channel(channel).ExecuteAsync());
                }

                foreach (var uuid in Support.Resources.MessagingUuidMetadata) {
                    await report.CallAsync(
                        "remove user metadata " + uuid,
                        () => client.RemoveUuidMetadata().Uuid(uuid).ExecuteAsync());
                }

                // Getting started docs tests: the history of the channel the getting started samples publish to.
                foreach (var channel in Support.Resources.GettingStartedChannels) {
                    await report.CallAsync(
                        "delete history of " + channel,
                        () => client.DeleteMessages().Channel(channel).ExecuteAsync());
                }
            } finally {
                client.Destroy();
            }
        }

        // DataSync entities and relationships: the fixed relationship, product and seller of the entity docs tests.
        private static async Task CleanDataSyncEntitiesAsync(Report report) {
            var server = NewSecretClient(Role.DataSync, JanitorUser);
            try {
                var failure = await Support.DataSyncEntitiesSupport.RemoveFixedAsync(server);
                if (failure != null) {
                    report.Failed("remove the DataSync entities and relationships", failure.Category + " status " + failure.StatusCode + " " + failure.ErrorData?.Information);
                }
            } finally {
                server.Destroy();
            }
        }

        // App Context (Entities) samples: the metadata of the user that the metadata sample seeds. The test removes it in its
        // teardown too, so this pass only cleans up after a run that stopped early.
        private static async Task CleanAppContextAsync(Pubnub client, Report report) {
            foreach (var user in Support.Resources.AppContextUsers) {
                await report.CallAsync(
                    "remove the metadata of " + user,
                    () => client.RemoveUuidMetadata().Uuid(user).ExecuteAsync());
            }
        }

        // Access Manager (access-manager group): the pam keyset revokes its application level grant before the tests run, so a
        // client without a token is refused as the tests expect. The grant call needs the secret key.
        private static async Task RevokeApplicationGrantAsync(Report report) {
            var server = NewSecretClient(Role.Pam, JanitorUser);
            try {
                await report.CallAsync(
                    "revoke the application level grant",
                    () => server.Grant().Read(false).Write(false).Manage(false).Delete(false).TTL(1).ExecuteAsync());
            } finally {
                server.Destroy();
            }
        }

        private static Pubnub NewClient(Role role, string userId) {
            var keys = Env.KeysOf(role);
            var config = new PNConfiguration(new UserId(userId)) {
                PublishKey = keys.PublishKey,
                SubscribeKey = keys.SubscribeKey,
            };
            return PubnubApi.Unity.PubnubUnityUtils.NewUnityPubnub(config);
        }

        private static Pubnub NewSecretClient(Role role, string userId) {
            var keys = Env.KeysOf(role);
            var config = new PNConfiguration(new UserId(userId)) {
                PublishKey = keys.PublishKey,
                SubscribeKey = keys.SubscribeKey,
                SecretKey = keys.SecretKey,
            };
            return PubnubApi.Unity.PubnubUnityUtils.NewUnityPubnub(config);
        }

        private static string RoleName(Role role) => role.ToString().ToLowerInvariant();

        private static void Say(string line) {
            UnityEngine.Debug.Log(Redact.Text(line));
        }

        /// <summary>Counts the calls, removals and failures of one role.</summary>
        private sealed class Report {
            private readonly Role role;

            public Report(Role role) {
                this.role = role;
            }

            public int Calls { get; private set; }

            public int Removals { get; private set; }

            public int Failures { get; private set; }

            /// <summary>
            /// Runs a call with transient retries. Returns the result when the call succeeded, otherwise null. A 404 is
            /// returned as null without a failure, because the object is already gone.
            /// </summary>
            public async Task<PNResult<T>> CallAsync<T>(string label, Func<Task<PNResult<T>>> call) {
                Calls++;
                PNResult<T> result;
                try {
                    result = await Retry.Transient(call, label);
                } catch (Exception ex) {
                    Failed(label, ex.Message);
                    return null;
                }

                if (!result.Status.Error) {
                    Removals++;
                    return result;
                }

                if (result.Status.StatusCode != 404) {
                    Failed(label, result.Status.Category + " status " + result.Status.StatusCode + " " + result.Status.ErrorData?.Information);
                }

                return null;
            }

            public void Failed(string label, string message) {
                Failures++;
                Say("janitor: FAILED " + label + ": " + Redact.Text(message).Replace('\r', ' ').Replace('\n', ' '));
            }

            public string Summary() {
                return "janitor: " + RoleName(role) + " calls " + Calls + ", removed " + Removals + ", failures " + Failures;
            }
        }
    }
}
