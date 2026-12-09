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
        /// <param name="roles">The roles to clean.</param>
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
            if (role == Role.DataSync) {
                await CleanDataSyncObjectsAsync(report);
                return;
            }

            var client = NewClient(role, JanitorUser);
            try {
                // Access Manager (access-manager group): the pam keyset revokes its application level grant before the tests
                // run, so a client without a token is refused as the tests expect.
                if (role == Role.Pam) {
                    await RevokeApplicationGrantAsync(role, report);
                }

                foreach (var group in Support.Resources.ChannelGroups) {
                    await report.CallAsync(
                        "delete channel group " + group,
                        () => client.DeleteChannelGroup().ChannelGroup(group).ExecuteAsync());
                }

                await CleanAppContextAsync(client, report);

                // Storage, MessageActions and Files: the history of the channels the tests store messages on.
                foreach (var channel in Support.Resources.HistoryChannels) {
                    await report.CallAsync(
                        "delete history of " + channel,
                        () => client.DeleteMessages().Channel(channel).ExecuteAsync());
                }

                // Push area: the FCM registrations of the push docs tests. The APNs device id of the samples is not a device
                // token, so the tests remove its registrations in their own teardown and the janitor does not list it.
                foreach (var device in Support.Resources.PushFcmDevices) {
                    await report.CallAsync(
                        "remove the FCM registrations of " + device,
                        () => client.RemoveAllPushNotificationsFromDeviceWithPushToken()
                            .PushType(PNPushType.FCM)
                            .DeviceId(device)
                            .ExecuteAsync());
                }

                // The messaging docs tests (Publish and Presence samples) use the open keyset only.
                if (role == Role.Open) {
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
                }

                // DataSync entities and relationships (Live/DataSync/DataSyncEntitiesDocsTests). The DataSync keyset has Access
                // Manager on, so the removals use a client with the secret key.
                if (role == Role.DataSync) {
                    await CleanDataSyncEntitiesAsync(report);

                // Getting started docs tests: the history of the channel the getting started samples publish to.
                if (role == Role.Open) {
                    foreach (var channel in Support.Resources.GettingStartedChannels) {
                        await report.CallAsync(
                            "delete history of " + channel,
                            () => client.DeleteMessages().Channel(channel).ExecuteAsync());
                    }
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

        // App Context (Entities) samples: the memberships, channel members and metadata the samples write.
        private static async Task CleanAppContextAsync(Pubnub client, Report report) {
            foreach (var user in Support.Resources.AppContextUsers) {
                await report.CallAsync(
                    "remove the memberships of " + user,
                    () => client.RemoveMemberships().Uuid(user)
                        .Channels(new List<string>(Support.Resources.AppContextMembershipChannels))
                        .ExecuteAsync());
                await report.CallAsync(
                    "remove the metadata of " + user,
                    () => client.RemoveUuidMetadata().Uuid(user).ExecuteAsync());
            }

            await report.CallAsync(
                "remove the members of " + Support.Resources.SampleMyChannel,
                () => client.RemoveChannelMembers().Channel(Support.Resources.SampleMyChannel)
                    .Uuids(new List<string> { Support.Resources.SampleMyUuid, Support.Resources.SampleYourUuid })
                    .ExecuteAsync());

            foreach (var channel in Support.Resources.AppContextChannels) {
                await report.CallAsync(
                    "remove the metadata of " + channel,
                    () => client.RemoveChannelMetadata().Channel(channel).ExecuteAsync());
            }
        }

        // Access Manager (access-manager group): the grant call needs the secret key, so it runs on its own client.
        private static async Task RevokeApplicationGrantAsync(Role role, Report report) {
            var keys = Env.KeysOf(role);

        // DataSync users, channels and memberships (datasync-objects group). The DataSync keyset has Access Manager on, so the
        // janitor removes them with a client that holds the secret key. The memberships go first, then the users and channels.
        private static async Task CleanDataSyncObjectsAsync(Report report) {
            var keys = Env.KeysOf(Role.DataSync);
            var config = new PNConfiguration(new UserId(JanitorUser)) {
                PublishKey = keys.PublishKey,
                SubscribeKey = keys.SubscribeKey,
                SecretKey = keys.SecretKey,
            };
            var server = PubnubApi.Unity.PubnubUnityUtils.NewUnityPubnub(config);
            try {
                await report.CallAsync(
                    "revoke the application level grant",
                    () => server.Grant().Read(false).Write(false).Manage(false).Delete(false).TTL(1).ExecuteAsync());
            } finally {
                server.Destroy();

            var client = PubnubApi.Unity.PubnubUnityUtils.NewUnityPubnub(config);
            try {
                foreach (var id in Support.Resources.DataSyncMembershipIds) {
                    await report.StatusAsync(
                        "delete membership " + id,
                        () => DataSyncObjectsSupport.RemoveMembershipAsync(client, id));
                }

                foreach (var id in Support.Resources.DataSyncUserIds) {
                    await report.StatusAsync(
                        "delete user " + id,
                        () => DataSyncObjectsSupport.RemoveUserAsync(client, id));
                }

                foreach (var id in Support.Resources.DataSyncChannelIds) {
                    await report.StatusAsync(
                        "delete channel " + id,
                        () => DataSyncObjectsSupport.RemoveChannelAsync(client, id));
                }
            } finally {
                client.Destroy();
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

            /// <summary>Runs a DataSync removal. An object that is already gone is not a failure, any other error is one.</summary>
            public async Task StatusAsync(string label, Func<Task<PNStatus>> call) {
                Calls++;
                PNStatus status;
                try {
                    status = await call();
                } catch (Exception ex) {
                    Failed(label, ex.Message);
                    return;
                }

                var failure = DataSyncObjectsSupport.Reportable(status);
                if (failure == null) {
                    if (!status.Error) {
                        Removals++;
                    }

                    return;
                }

                Failed(label, DataSyncObjectsSupport.Describe(failure));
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
