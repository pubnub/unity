// snippet.using
using PubnubApi;
using PubnubApi.EndPoint;
using PubnubApi.Unity;

// snippet.end

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace PubnubApi.Unity.DocsSnippets.Live.DataSync {
    /// <summary>
    /// Live test of the pubnub_init region of the DataSync docs samples. The region creates its client with
    /// PubnubUnityUtils, so the test runs it and makes one live call with the DataSync keys. The user, channel and membership
    /// samples of the same docs page are compiled but not run, because the C# SDK docs tests cover the same calls.
    /// </summary>
    public class DataSyncObjectsDocsTests : DocsSnippetTest {
        [UnityTest]
        public IEnumerator PubnubInit() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // snippet.pubnub_init
                // Configuration
                PNConfiguration pnConfiguration = new PNConfiguration(new UserId("myUniqueUserId"))
                {
                    SubscribeKey = "demo",
                    PublishKey = "demo",
                    Secure = true
                };

                // Initialize PubNub
                Pubnub pubnub = PubnubUnityUtils.NewUnityPubnub(pnConfiguration);

                // If you're using Unity Editor setup you can get the Pubnub instance from PNManagerBehaviour
                // For more details, see https://www.pubnub.com/docs/sdks/unity#configure-pubnub
                /*
                [SerializeField] private PNManagerBehaviour pubnubManager;
                Pubnub pubnub = pubnubManager.pubnub;
                */

                // snippet.end

                Assert.That(pnConfiguration.SubscribeKey, Is.EqualTo("demo"), "the documented subscribe key is not demo");
                Assert.That(pnConfiguration.PublishKey, Is.EqualTo("demo"), "the documented publish key is not demo");
                Assert.That(pnConfiguration.Secure, Is.True, "the documented configuration is not secure");
                Assert.That(pnConfiguration.UserId.ToString(), Is.EqualTo(Resources.SampleUser),
                    "the documented user id is not the sample user id");
                DocsClients.Track(pubnub);

                // The sample's client uses demo keys. One live call proves the same configuration works with the DataSync keys.
                var live = DocsClients.Recording(Role.DataSync, pnConfiguration.UserId.ToString(),
                    config => config.Secure = pnConfiguration.Secure);
                var time = await live.Time().ExecuteAsync();
                Assertions.NoError(time.Status, "time with the live DataSync keys");
                Assertions.Timetoken(time.Result.Timetoken, "time with the live DataSync keys");
            }
        }

        private async Task CreateUserBasicUsage(Pubnub pubnub) {
            // snippet.create_user_basic_usage
            try
            {
                PNResult<PNDataSyncUserResult> response = await pubnub.DataSync.CreateUser(new CreateUserParameters
                {
                    Id = "user-alice",
                    EntityClassVersion = 1,
                    Payload = new Dictionary<string, object>
                    {
                        { "name", "Alice" },
                        { "type", "shopper" },
                    },
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetUserBasicUsage(Pubnub pubnub) {
            // snippet.get_user_basic_usage
            try
            {
                PNResult<PNDataSyncUserResult> response = await pubnub.DataSync.GetUser(new GetUserParameters
                {
                    Id = "user-alice",
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetUsersBasicUsage(Pubnub pubnub) {
            // snippet.get_users_basic_usage
            try
            {
                PNResult<PNDataSyncUsersListResult> response = await pubnub.DataSync.GetUsers(new GetUsersParameters
                {
                    Limit = 20,
                    Sort = "createdAt",
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task SetUserBasicUsage(Pubnub pubnub) {
            // snippet.set_user_basic_usage
            try
            {
                // Read the user first, so that the eTag in IfMatch is the one the service stores.
                PNResult<PNDataSyncUserResult> current = await pubnub.DataSync.GetUser(new GetUserParameters
                {
                    Id = "user-alice",
                });

                PNResult<PNDataSyncUserResult> response = await pubnub.DataSync.SetUser(new SetUserParameters
                {
                    Id = "user-alice",
                    EntityClassVersion = 1,
                    Payload = new Dictionary<string, object>
                    {
                        { "name", "Alice B." },
                        { "type", "shopper" },
                    },
                    IfMatch = current.Result.ETag,
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task UpdateUserBasicUsage(Pubnub pubnub) {
            // snippet.update_user_basic_usage
            try
            {
                PNResult<PNDataSyncUserResult> response = await pubnub.DataSync.UpdateUser(new UpdateUserParameters
                {
                    Id = "user-alice",
                    Operations = new List<JsonPatchOperation>
                    {
                        new JsonPatchOperation { Op = JsonPatchOperationType.Replace, Path = "/payload/name", Value = "Alice B." },
                    },
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task RemoveUserBasicUsage(Pubnub pubnub) {
            // snippet.remove_user_basic_usage
            try
            {
                PNResult<PNDataSyncDeleteUserResult> response = await pubnub.DataSync.DeleteUser(new DeleteUserParameters
                {
                    Id = "user-alice",
                });

                Debug.Log(response.Status.StatusCode);
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task CreateChannelBasicUsage(Pubnub pubnub) {
            // snippet.create_channel_basic_usage
            try
            {
                PNResult<PNDataSyncChannelResult> response = await pubnub.DataSync.CreateChannel(new CreateChannelParameters
                {
                    Id = "channel-summer-sale",
                    EntityClassVersion = 1,
                    Payload = new Dictionary<string, object>
                    {
                        { "name", "Summer Sale" },
                        { "type", "promotion" },
                    },
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetChannelBasicUsage(Pubnub pubnub) {
            // snippet.get_channel_basic_usage
            try
            {
                PNResult<PNDataSyncChannelResult> response = await pubnub.DataSync.GetChannel(new GetChannelParameters
                {
                    Id = "channel-summer-sale",
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetChannelsBasicUsage(Pubnub pubnub) {
            // snippet.get_channels_basic_usage
            try
            {
                PNResult<PNDataSyncChannelsListResult> response = await pubnub.DataSync.GetChannels(new GetChannelsParameters
                {
                    Limit = 20,
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task SetChannelBasicUsage(Pubnub pubnub) {
            // snippet.set_channel_basic_usage
            try
            {
                PNResult<PNDataSyncChannelResult> response = await pubnub.DataSync.SetChannel(new SetChannelParameters
                {
                    Id = "channel-summer-sale",
                    EntityClassVersion = 1,
                    Payload = new Dictionary<string, object>
                    {
                        { "name", "Summer Sale 2026" },
                        { "type", "promotion" },
                    },
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task UpdateChannelBasicUsage(Pubnub pubnub) {
            // snippet.update_channel_basic_usage
            try
            {
                PNResult<PNDataSyncChannelResult> response = await pubnub.DataSync.UpdateChannel(new UpdateChannelParameters
                {
                    Id = "channel-summer-sale",
                    Operations = new List<JsonPatchOperation>
                    {
                        new JsonPatchOperation { Op = JsonPatchOperationType.Replace, Path = "/payload/name", Value = "Summer Sale 2026" },
                    },
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task RemoveChannelBasicUsage(Pubnub pubnub) {
            // snippet.remove_channel_basic_usage
            try
            {
                PNResult<PNDataSyncDeleteChannelResult> response = await pubnub.DataSync.DeleteChannel(new DeleteChannelParameters
                {
                    Id = "channel-summer-sale",
                });

                Debug.Log(response.Status.StatusCode);
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task CreateMembershipBasicUsage(Pubnub pubnub) {
            // snippet.create_membership_basic_usage
            try
            {
                PNResult<PNDataSyncMembershipResult> response = await pubnub.DataSync.CreateMembership(new CreateMembershipParameters
                {
                    ChannelId = "channel-summer-sale",
                    UserId = "user-alice",
                    MembershipClassVersion = 1,
                    Payload = new Dictionary<string, object>
                    {
                        { "role", "viewer" },
                    },
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetMembershipBasicUsage(Pubnub pubnub) {
            // snippet.get_membership_basic_usage
            try
            {
                PNResult<PNDataSyncMembershipResult> response = await pubnub.DataSync.GetMembership(new GetMembershipParameters
                {
                    Id = "membership-alice-summer-sale",
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetMembershipsBasicUsage(Pubnub pubnub) {
            // snippet.get_memberships_basic_usage
            try
            {
                PNResult<PNDataSyncMembershipsListResult> response = await pubnub.DataSync.GetMemberships(new GetMembershipsParameters
                {
                    UserId = "user-alice",
                    Limit = 20,
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task SetMembershipBasicUsage(Pubnub pubnub) {
            // snippet.set_membership_basic_usage
            try
            {
                PNResult<PNDataSyncMembershipResult> response = await pubnub.DataSync.SetMembership(new SetMembershipParameters
                {
                    Id = "membership-alice-summer-sale",
                    RelationshipClassVersion = 1,
                    Payload = new Dictionary<string, object>
                    {
                        { "role", "moderator" },
                    },
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task UpdateMembershipBasicUsage(Pubnub pubnub) {
            // snippet.update_membership_basic_usage
            try
            {
                PNResult<PNDataSyncMembershipResult> response = await pubnub.DataSync.UpdateMembership(new UpdateMembershipParameters
                {
                    Id = "membership-alice-summer-sale",
                    Operations = new List<JsonPatchOperation>
                    {
                        new JsonPatchOperation { Op = JsonPatchOperationType.Replace, Path = "/payload/role", Value = "moderator" },
                    },
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Id);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task RemoveMembershipBasicUsage(Pubnub pubnub) {
            // snippet.remove_membership_basic_usage
            try
            {
                PNResult<PNDataSyncDeleteMembershipResult> response = await pubnub.DataSync.DeleteMembership(new DeleteMembershipParameters
                {
                    Id = "membership-alice-summer-sale",
                });

                Debug.Log(response.Status.StatusCode);
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetUsersFilterFast(Pubnub pubnub) {
            // snippet.get_users_filter_fast
            try
            {
                PNResult<PNDataSyncUsersListResult> response = await pubnub.DataSync.GetUsers(new GetUsersParameters
                {
                    FilterFast = "type == \"shopper\"",
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetUsersFilter(Pubnub pubnub) {
            // snippet.get_users_filter
            try
            {
                PNResult<PNDataSyncUsersListResult> response = await pubnub.DataSync.GetUsers(new GetUsersParameters
                {
                    Filter = "name LIKE \"*Alice*\"",
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetUsersPagination(Pubnub pubnub) {
            // snippet.get_users_pagination
            try
            {
                string cursor = null;
                bool hasNext = true;
                int page = 0;

                while (hasNext)
                {
                    PNResult<PNDataSyncUsersListResult> response = await pubnub.DataSync.GetUsers(new GetUsersParameters
                    {
                        FilterFast = "type == \"shopper\"",
                        Limit = 20,
                        Cursor = cursor,
                    });

                    if (!response.Status.Error)
                    {
                        Debug.Log($"Page {++page}: {response.Result.Data.Count}");
                        cursor = response.Result.Meta.NextCursor;
                        hasNext = response.Result.Meta.HasNext;
                    }
                    else
                    {
                        Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                        hasNext = false;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetChannelsFilterFast(Pubnub pubnub) {
            // snippet.get_channels_filter_fast
            try
            {
                PNResult<PNDataSyncChannelsListResult> response = await pubnub.DataSync.GetChannels(new GetChannelsParameters
                {
                    FilterFast = "type == \"promotion\"",
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetChannelsFilter(Pubnub pubnub) {
            // snippet.get_channels_filter
            try
            {
                PNResult<PNDataSyncChannelsListResult> response = await pubnub.DataSync.GetChannels(new GetChannelsParameters
                {
                    Filter = "name LIKE \"*Sale*\"",
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetChannelsPagination(Pubnub pubnub) {
            // snippet.get_channels_pagination
            try
            {
                string cursor = null;
                bool hasNext = true;
                int page = 0;

                while (hasNext)
                {
                    PNResult<PNDataSyncChannelsListResult> response = await pubnub.DataSync.GetChannels(new GetChannelsParameters
                    {
                        FilterFast = "type == \"promotion\"",
                        Limit = 20,
                        Cursor = cursor,
                    });

                    if (!response.Status.Error)
                    {
                        Debug.Log($"Page {++page}: {response.Result.Data.Count}");
                        cursor = response.Result.Meta.NextCursor;
                        hasNext = response.Result.Meta.HasNext;
                    }
                    else
                    {
                        Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                        hasNext = false;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetMembershipsByChannelId(Pubnub pubnub) {
            // snippet.get_memberships_by_channel_id
            try
            {
                PNResult<PNDataSyncMembershipsListResult> response = await pubnub.DataSync.GetMemberships(new GetMembershipsParameters
                {
                    ChannelId = "channel-summer-sale",
                    Limit = 20,
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetMembershipsFilterFast(Pubnub pubnub) {
            // snippet.get_memberships_filter_fast
            try
            {
                PNResult<PNDataSyncMembershipsListResult> response = await pubnub.DataSync.GetMemberships(new GetMembershipsParameters
                {
                    UserId = "user-alice",
                    FilterFast = "role == \"viewer\"",
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetMembershipsFilter(Pubnub pubnub) {
            // snippet.get_memberships_filter
            try
            {
                PNResult<PNDataSyncMembershipsListResult> response = await pubnub.DataSync.GetMemberships(new GetMembershipsParameters
                {
                    ChannelId = "channel-summer-sale",
                    Filter = "role LIKE \"*mod*\"",
                });

                if (!response.Status.Error)
                {
                    Debug.Log(response.Result.Data.Count);
                }
                else
                {
                    Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetMembershipsPagination(Pubnub pubnub) {
            // snippet.get_memberships_pagination
            try
            {
                string cursor = null;
                bool hasNext = true;
                int page = 0;

                while (hasNext)
                {
                    PNResult<PNDataSyncMembershipsListResult> response = await pubnub.DataSync.GetMemberships(new GetMembershipsParameters
                    {
                        UserId = "user-alice",
                        Limit = 20,
                        Cursor = cursor,
                    });

                    if (!response.Status.Error)
                    {
                        Debug.Log($"Page {++page}: {response.Result.Data.Count}");
                        cursor = response.Result.Meta.NextCursor;
                        hasNext = response.Result.Meta.HasNext;
                    }
                    else
                    {
                        Debug.Log($"Request can't be executed due to error: {response.Status.ErrorData.Information}");
                        hasNext = false;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"Request can't be executed due to error: {ex.Message}");
            }
            // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }
    }
}
