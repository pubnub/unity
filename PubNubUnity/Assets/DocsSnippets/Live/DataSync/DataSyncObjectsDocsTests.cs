// snippet.using
using PubnubApi;
using PubnubApi.EndPoint;
using PubnubApi.Unity;

// snippet.end

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace PubnubApi.Unity.DocsSnippets.Live.DataSync {
    /// <summary>
    /// Live tests of the DataSync users, channels and memberships docs samples (Assets/Snippets/DataSync/DataSyncSample.cs),
    /// and of its pubnub_init region. The samples run on the DataSync keyset, which has Access Manager on. The sample client
    /// gets a token from the server client that holds the secret key. Each test removes the fixed objects first, seeds the
    /// ones its sample needs outside the markers, and removes them again at the end.
    /// </summary>
    public class DataSyncObjectsDocsTests : DocsSnippetTest {
        private static readonly TimeSpan RecordTimeout = TimeSpan.FromSeconds(15);

        private static Pubnub pubnub;
        private static Pubnub server;

        [SetUp]
        public void SetUp() {
            server = MessagingDataSyncSupport.ServerClient();
            pubnub = DocsClients.Recording(Role.DataSync);
        }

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

        [UnityTest]
        public IEnumerator CreateUserBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncCreateUser, RecordTimeout, mark);
                Assertions.RecordedOk(call, "create_user_basic_usage create");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "create_user_basic_usage output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(printed.Contains(Resources.SneakerUser), Is.True, "create_user_basic_usage printed no user id");
                var stored = await DataSyncObjectsSupport.ReadUserAsync(server, Resources.SneakerUser);
                Assert.That(stored.Payload?["name"]?.ToString(), Is.EqualTo("Alice"), "the created user has another name");
                Assert.That(stored.Payload?["type"]?.ToString(), Is.EqualTo("shopper"), "the created user has another type");
            }
        }

        [UnityTest]
        public IEnumerator GetUserBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedUserAsync(server, Resources.SneakerUser, "Alice", "shopper");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetUser, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_user_basic_usage get");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "get_user_basic_usage output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(printed.Contains(Resources.SneakerUser), Is.True, "get_user_basic_usage printed no user id");
            }
        }

        [UnityTest]
        public IEnumerator GetUsersBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedUserAsync(server, Resources.SneakerUser, "Alice", "shopper");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetUsers, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_users_basic_usage list");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "get_users_basic_usage output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                // The keyset holds only the user this test seeded, so the count is one.
                Assert.That(printed.Contains("1"), Is.True, "get_users_basic_usage did not print a count of 1");
            }
        }

        [UnityTest]
        public IEnumerator SetUserBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedUserAsync(server, Resources.SneakerUser, "Alice", "shopper");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

                // snippet.set_user_basic_usage
                try
                {
                    PNResult<PNDataSyncUserResult> response = await pubnub.DataSync.SetUser(new SetUserParameters
                    {
                        Id = "user-alice",
                        EntityClassVersion = 1,
                        Payload = new Dictionary<string, object>
                        {
                            { "name", "Alice B." },
                            { "type", "shopper" },
                        },
                        IfMatch = "AbQdEfGhIjKlMn",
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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncUpdateUser, RecordTimeout, mark);
                // Pinned: the sample sends a placeholder eTag in IfMatch, so the service rejects the write with a client error.
                Assert.That(call.StatusCode >= 400 && call.StatusCode <= 499, Is.True,
                    "set_user_basic_usage: the write with the placeholder eTag was not rejected with a 4xx status (" + call.StatusCode + ")");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "set_user_basic_usage output");
                Assert.That(DataSyncObjectsSupport.RequestErrorPrinted(printed), Is.True, "set_user_basic_usage printed no request error");
                var stored = await DataSyncObjectsSupport.ReadUserAsync(server, Resources.SneakerUser);
                Assert.That(stored.Payload?["name"]?.ToString(), Is.EqualTo("Alice"), "the rejected set changed the user");
            }
        }

        [UnityTest]
        public IEnumerator UpdateUserBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedUserAsync(server, Resources.SneakerUser, "Alice", "shopper");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncPatchUser, RecordTimeout, mark);
                Assertions.RecordedOk(call, "update_user_basic_usage patch");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "update_user_basic_usage output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(printed.Contains(Resources.SneakerUser), Is.True, "update_user_basic_usage printed no user id");
                var stored = await DataSyncObjectsSupport.ReadUserAsync(server, Resources.SneakerUser);
                Assert.That(stored.Payload?["name"]?.ToString(), Is.EqualTo("Alice B."), "the patch did not change the name");
            }
        }

        [UnityTest]
        public IEnumerator RemoveUserBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedUserAsync(server, Resources.SneakerUser, "Alice", "shopper");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncDeleteUser, RecordTimeout, mark);
                Assertions.RecordedOk(call, "remove_user_basic_usage delete");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "remove_user_basic_usage output");
                Assert.That(printed.Contains("200"), Is.True, "remove_user_basic_usage did not print the status code 200");
                var gone = await server.DataSync.GetUser(new GetUserParameters { Id = Resources.SneakerUser });
                Assert.That(gone.Status.Error && DataSyncObjectsSupport.IsGone(gone.Status), Is.True, "the user is still there after the remove");
            }
        }

        [UnityTest]
        public IEnumerator CreateChannelBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncCreateChannel, RecordTimeout, mark);
                Assertions.RecordedOk(call, "create_channel_basic_usage create");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "create_channel_basic_usage output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(printed.Contains(Resources.SummerChannel), Is.True, "create_channel_basic_usage printed no channel id");
                var stored = await DataSyncObjectsSupport.ReadChannelAsync(server, Resources.SummerChannel);
                Assert.That(stored.Payload?["name"]?.ToString(), Is.EqualTo("Summer Sale"), "the created channel has another name");
                Assert.That(stored.Payload?["type"]?.ToString(), Is.EqualTo("promotion"), "the created channel has another type");
            }
        }

        [UnityTest]
        public IEnumerator GetChannelBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedChannelAsync(server);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetChannel, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_channel_basic_usage get");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "get_channel_basic_usage output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(printed.Contains(Resources.SummerChannel), Is.True, "get_channel_basic_usage printed no channel id");
            }
        }

        [UnityTest]
        public IEnumerator GetChannelsBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedChannelAsync(server);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetChannels, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_channels_basic_usage list");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "get_channels_basic_usage output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                // The keyset holds only the channel this test seeded, so the count is one.
                Assert.That(printed.Contains("1"), Is.True, "get_channels_basic_usage did not print a count of 1");
            }
        }

        [UnityTest]
        public IEnumerator SetChannelBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedChannelAsync(server);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncUpdateChannel, RecordTimeout, mark);
                Assertions.RecordedOk(call, "set_channel_basic_usage set");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "set_channel_basic_usage output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(printed.Contains(Resources.SummerChannel), Is.True, "set_channel_basic_usage printed no channel id");
                var stored = await DataSyncObjectsSupport.ReadChannelAsync(server, Resources.SummerChannel);
                Assert.That(stored.Payload?["name"]?.ToString(), Is.EqualTo("Summer Sale 2026"), "the set did not change the name");
            }
        }

        [UnityTest]
        public IEnumerator UpdateChannelBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedChannelAsync(server);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncPatchChannel, RecordTimeout, mark);
                Assertions.RecordedOk(call, "update_channel_basic_usage patch");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "update_channel_basic_usage output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(printed.Contains(Resources.SummerChannel), Is.True, "update_channel_basic_usage printed no channel id");
                var stored = await DataSyncObjectsSupport.ReadChannelAsync(server, Resources.SummerChannel);
                Assert.That(stored.Payload?["name"]?.ToString(), Is.EqualTo("Summer Sale 2026"), "the patch did not change the name");
            }
        }

        [UnityTest]
        public IEnumerator RemoveChannelBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedChannelAsync(server);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncDeleteChannel, RecordTimeout, mark);
                Assertions.RecordedOk(call, "remove_channel_basic_usage delete");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "remove_channel_basic_usage output");
                Assert.That(printed.Contains("200"), Is.True, "remove_channel_basic_usage did not print the status code 200");
                var gone = await server.DataSync.GetChannel(new GetChannelParameters { Id = Resources.SummerChannel });
                Assert.That(gone.Status.Error && DataSyncObjectsSupport.IsGone(gone.Status), Is.True, "the channel is still there after the remove");
            }
        }

        [UnityTest]
        public IEnumerator CreateMembershipBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedUserAsync(server, Resources.SneakerUser, "Alice", "shopper");
                await DataSyncObjectsSupport.SeedChannelAsync(server);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncCreateMembership, RecordTimeout, mark);
                Assertions.RecordedOk(call, "create_membership_basic_usage create");
                // The sample prints the id of the membership the service created. The test removes that membership at the end.
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "create_membership_basic_usage output");
                var membershipId = printed[0];
                Cleanup.AfterTest("remove the membership the sample created", async () =>
                    DataSyncObjectsSupport.Reportable(await DataSyncObjectsSupport.RemoveMembershipAsync(server, membershipId)));
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(membershipId.Length, Is.GreaterThan(0), "create_membership_basic_usage printed no membership id");
                var stored = await DataSyncObjectsSupport.ReadMembershipAsync(server, membershipId);
                Assert.That(stored.Payload?["role"]?.ToString(), Is.EqualTo("viewer"), "the created membership has another role");
            }
        }

        [UnityTest]
        public IEnumerator GetMembershipBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedMembershipAsync(server, "viewer");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetMembership, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_membership_basic_usage get");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "get_membership_basic_usage output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(printed.Contains(Resources.AliceMembership), Is.True, "get_membership_basic_usage printed no membership id");
            }
        }

        [UnityTest]
        public IEnumerator GetMembershipsBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedMembershipAsync(server, "viewer");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetMemberships, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_memberships_basic_usage list");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "get_memberships_basic_usage output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                // The keyset holds only the membership this test seeded for the user, so the count is one.
                Assert.That(printed.Contains("1"), Is.True, "get_memberships_basic_usage did not print a count of 1");
            }
        }

        [UnityTest]
        public IEnumerator SetMembershipBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedMembershipAsync(server, "viewer");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

                // snippet.set_membership_basic_usage
                try
                {
                    PNResult<PNDataSyncMembershipResult> response = await pubnub.DataSync.SetMembership(new UpdateMembershipParameters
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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncUpdateMembership, RecordTimeout, mark);
                Assertions.RecordedOk(call, "set_membership_basic_usage set");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "set_membership_basic_usage output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(printed.Contains(Resources.AliceMembership), Is.True, "set_membership_basic_usage printed no membership id");
                var stored = await DataSyncObjectsSupport.ReadMembershipAsync(server, Resources.AliceMembership);
                Assert.That(stored.Payload?["role"]?.ToString(), Is.EqualTo("moderator"), "the set did not change the role");
            }
        }

        [UnityTest]
        public IEnumerator UpdateMembershipBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedMembershipAsync(server, "viewer");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

                // snippet.update_membership_basic_usage
                try
                {
                    PNResult<PNDataSyncMembershipResult> response = await pubnub.DataSync.UpdateMembership(new PatchMembershipParameters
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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncPatchMembership, RecordTimeout, mark);
                Assertions.RecordedOk(call, "update_membership_basic_usage patch");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "update_membership_basic_usage output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(printed.Contains(Resources.AliceMembership), Is.True, "update_membership_basic_usage printed no membership id");
                var stored = await DataSyncObjectsSupport.ReadMembershipAsync(server, Resources.AliceMembership);
                Assert.That(stored.Payload?["role"]?.ToString(), Is.EqualTo("moderator"), "the patch did not change the role");
            }
        }

        [UnityTest]
        public IEnumerator RemoveMembershipBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedMembershipAsync(server, "viewer");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncDeleteMembership, RecordTimeout, mark);
                Assertions.RecordedOk(call, "remove_membership_basic_usage delete");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "remove_membership_basic_usage output");
                Assert.That(printed.Contains("200"), Is.True, "remove_membership_basic_usage did not print the status code 200");
                var gone = await server.DataSync.GetMembership(new GetMembershipParameters { Id = Resources.AliceMembership });
                Assert.That(gone.Status.Error && DataSyncObjectsSupport.IsGone(gone.Status), Is.True, "the membership is still there after the remove");
            }
        }

        [UnityTest]
        public IEnumerator GetUsersFilterFast() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedUserAsync(server, Resources.SneakerUser, "Alice", "shopper");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetUsers, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_users_filter_fast list");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "get_users_filter_fast output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(printed.Contains("1"), Is.True, "get_users_filter_fast did not print a count of 1");
            }
        }

        [UnityTest]
        public IEnumerator GetUsersFilter() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedUserAsync(server, Resources.SneakerUser, "Alice", "shopper");
                // The filter index lags behind writes, so the test waits until the seeded user is listed.
                await Wait.Eventually(
                    () => DataSyncObjectsSupport.CountUsersAsync(server, new GetUsersParameters { Filter = "name LIKE \"*Alice*\"" }),
                    count => count >= 1,
                    "the filter index shows the seeded user");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetUsers, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_users_filter list");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "get_users_filter output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(printed.Contains("1"), Is.True, "get_users_filter did not print a count of 1");
            }
        }

        [UnityTest]
        public IEnumerator GetUsersPagination() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedUserAsync(server, Resources.SneakerUser, "Alice", "shopper");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetUsers, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_users_pagination list");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => DataSyncObjectsSupport.PageLines(lines).Count > 0, "get_users_pagination output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(DataSyncObjectsSupport.PageLines(printed), Is.EqualTo(new[] { "Page 1: 1" }), "get_users_pagination did not print one page of one user");
            }
        }

        [UnityTest]
        public IEnumerator GetChannelsFilterFast() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedChannelAsync(server);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetChannels, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_channels_filter_fast list");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "get_channels_filter_fast output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(printed.Contains("1"), Is.True, "get_channels_filter_fast did not print a count of 1");
            }
        }

        [UnityTest]
        public IEnumerator GetChannelsFilter() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedChannelAsync(server);
                // The filter index lags behind writes, so the test waits until the seeded channel is listed.
                await Wait.Eventually(
                    () => DataSyncObjectsSupport.CountChannelsAsync(server, new GetChannelsParameters { Filter = "name LIKE \"*Sale*\"" }),
                    count => count >= 1,
                    "the filter index shows the seeded channel");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetChannels, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_channels_filter list");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "get_channels_filter output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(printed.Contains("1"), Is.True, "get_channels_filter did not print a count of 1");
            }
        }

        [UnityTest]
        public IEnumerator GetChannelsPagination() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedChannelAsync(server);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetChannels, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_channels_pagination list");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => DataSyncObjectsSupport.PageLines(lines).Count > 0, "get_channels_pagination output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(DataSyncObjectsSupport.PageLines(printed), Is.EqualTo(new[] { "Page 1: 1" }), "get_channels_pagination did not print one page of one channel");
            }
        }

        [UnityTest]
        public IEnumerator GetMembershipsByChannelId() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedMembershipAsync(server, "viewer");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetMemberships, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_memberships_by_channel_id list");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => lines.Count > 0, "get_memberships_by_channel_id output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(printed.Contains("1"), Is.True, "get_memberships_by_channel_id did not print a count of 1");
            }
        }

        [UnityTest]
        public IEnumerator GetMembershipsFilterFast() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedMembershipAsync(server, "viewer");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetMemberships, RecordTimeout, mark);
                // Pinned refusal: the membership class does not declare the payload field role, so the service refuses the filter.
                Assert.That(call.StatusCode == 400 || call.StatusCode == 500, Is.True,
                    "get_memberships_filter_fast: the recorded refusal was neither 400 nor 500 as observed");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => DataSyncObjectsSupport.RequestErrorPrinted(lines), "get_memberships_filter_fast output");
                Assert.That(string.Join("\n", printed).Contains("DS-1001"), Is.True, "get_memberships_filter_fast printed no DS-1001 error");
                Assert.That(string.Join("\n", printed).Contains("Unknown field: role"), Is.True, "get_memberships_filter_fast printed no Unknown field: role message");
            }
        }

        [UnityTest]
        public IEnumerator GetMembershipsFilter() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedMembershipAsync(server, "moderator");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetMemberships, RecordTimeout, mark);
                // Pinned refusal: the membership class does not declare the payload field role, so the service refuses the filter.
                Assert.That(call.StatusCode == 400 || call.StatusCode == 500, Is.True,
                    "get_memberships_filter: the recorded refusal was neither 400 nor 500 as observed");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => DataSyncObjectsSupport.RequestErrorPrinted(lines), "get_memberships_filter output");
                Assert.That(string.Join("\n", printed).Contains("DS-1001"), Is.True, "get_memberships_filter printed no DS-1001 error");
                Assert.That(string.Join("\n", printed).Contains("Unknown field: role"), Is.True, "get_memberships_filter printed no Unknown field: role message");
            }
        }

        [UnityTest]
        public IEnumerator GetMembershipsPagination() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await DataSyncObjectsSupport.ArrangeAsync(server, pubnub);
                await DataSyncObjectsSupport.SeedMembershipAsync(server, "viewer");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                var logMark = Log.Entries.Count;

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

                var call = await recorder.WaitFor(PNOperationType.PNDataSyncGetMemberships, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_memberships_pagination list");
                var printed = await DataSyncObjectsSupport.AwaitPrintedAsync(Log, logMark, lines => DataSyncObjectsSupport.PageLines(lines).Count > 0, "get_memberships_pagination output");
                DataSyncObjectsSupport.AssertNoRequestError(Log, logMark);
                Assert.That(DataSyncObjectsSupport.PageLines(printed), Is.EqualTo(new[] { "Page 1: 1" }), "get_memberships_pagination did not print one page of one membership");
            }
        }
    }
}
