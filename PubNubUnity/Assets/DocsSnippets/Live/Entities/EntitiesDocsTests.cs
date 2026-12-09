// snippet.using
using PubnubApi;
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

namespace PubnubApi.Unity.DocsSnippets.Live.Entities {
    /// <summary>
    /// Live tests of the App Context docs samples in Assets/Snippets/Entities/EntitiesSample.cs: user and channel metadata,
    /// memberships and channel members. The text between a start marker and its end marker is the published sample. The
    /// arrangement is above it and the assertions below it. The static pubnub field is the recording client of the open
    /// keyset, assigned in SetUp, so the samples that use the shared client send their requests with the live keys. The
    /// admin field is an observer of the same keyset. It arranges data and reads it back, and no sample uses it.
    /// </summary>
    public class EntitiesDocsTests : DocsSnippetTest {
        private static readonly TimeSpan RecordTimeout = TimeSpan.FromSeconds(15);

        private static Pubnub pubnub;

        private static Pubnub admin;

        // The published sample declares its config field and never assigns it, so its region reads config.Uuid from null.
        // The test keeps the field null, so the region fails the same way.
        private static PNConfiguration config;

        [SetUp]
        public void SetUp() {
            pubnub = DocsClients.Recording(Role.Open);
            admin = DocsClients.Observer(Role.Open);
            config = null;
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
                Assert.That(pnConfiguration.UserId.ToString(), Is.EqualTo("myUniqueUserId"),
                    "the documented user id is not myUniqueUserId");
                DocsClients.Track(pubnub);

                // The same user id on the live open keyset. Only the keys differ from the documented client.
                var live = DocsClients.Recording(Role.Open, pnConfiguration.UserId.ToString());
                var time = await live.Time().ExecuteAsync();
                Assertions.NoError(time.Status, "time with the live open keys");
                Assertions.Timetoken(time.Result.Timetoken, "time with the live open keys");
            }
        }

        [UnityTest]
        public IEnumerator GetUuidMetadataBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await AppContextSupport.SeedUuidAsync(admin, Resources.DefaultUser, "Default user");
                await AppContextSupport.SeedUuidAsync(admin, Resources.SampleMyUuid, "Sample user");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.get_uuid_metadata_basic_usage
                // Get Metadata for UUID set in the pubnub instance
                PNResult<PNGetUuidMetadataResult> getUuidSetMetadataResponse = await pubnub.GetUuidMetadata()
                    .ExecuteAsync();
                PNGetUuidMetadataResult getUuidSetMetadataResult = getUuidSetMetadataResponse.Result;
                PNStatus uuidSetStatus = getUuidSetMetadataResponse.Status;

                // Get Metadata for a specific UUID
                PNResult<PNGetUuidMetadataResult> getSpecificUuidMetadataResponse = await pubnub.GetUuidMetadata()
                    .Uuid("my-uuid")
                    .ExecuteAsync();
                PNGetUuidMetadataResult getSpecificUuidMetadataResult = getSpecificUuidMetadataResponse.Result;
                PNStatus specificUuidStatus = getSpecificUuidMetadataResponse.Status;
                // snippet.end

                var reads = AppContextSupport.CallsSince(recorder, mark, PNOperationType.PNGetUuidMetadataOperation);
                Assert.That(reads.Count, Is.EqualTo(2), "get_uuid_metadata_basic_usage did not make two reads");
                Assertions.RecordedOk(reads[0], "get_uuid_metadata_basic_usage read of the client user");
                Assertions.RecordedOk(reads[1], "get_uuid_metadata_basic_usage read of my-uuid");
                Assertions.NoError(getUuidSetMetadataResponse.Status, "get_uuid_metadata_basic_usage client user");
                Assert.That(getUuidSetMetadataResult.Uuid, Is.EqualTo(Resources.DefaultUser),
                    "the client user read is not the client user");
                Assert.That(getUuidSetMetadataResult.Name, Is.EqualTo("Default user"),
                    "the client user read has no seeded name");
                Assertions.NoError(getSpecificUuidMetadataResponse.Status, "get_uuid_metadata_basic_usage my-uuid");
                Assert.That(getSpecificUuidMetadataResult.Uuid, Is.EqualTo(Resources.SampleMyUuid),
                    "the my-uuid read is not my-uuid");
                Assert.That(getSpecificUuidMetadataResult.Name, Is.EqualTo("Sample user"),
                    "the my-uuid read has no seeded name");
            }
        }

#pragma warning disable CS0618
        [UnityTest]
        public IEnumerator SetUuidMetadataBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();
                NullReferenceException thrown = null;

                try {
                    // snippet.set_uuid_metadata_basic_usage
                    // Set Metadata for UUID set in the pubnub instance
                    PNResult<PNSetUuidMetadataResult> setUuidMetadataResponse = await pubnub.SetUuidMetadata()
                        .Uuid(config.Uuid)
                        .Name("John Doe")
                        .Email("john.doe@user.com")
                        .ExecuteAsync();
                    PNSetUuidMetadataResult setUuidMetadataResult = setUuidMetadataResponse.Result;
                    PNStatus status = setUuidMetadataResponse.Status;
                    // snippet.end
                } catch (NullReferenceException ex) {
                    thrown = ex;
                }

                // The published sample reads config.Uuid, and its config field is never assigned. The call throws before a
                // request is sent, so the test pins that behavior until the sample is corrected.
                Assert.That(thrown, Is.Not.Null,
                    "set_uuid_metadata_basic_usage did not throw on the unassigned config field");
                Assert.That(AppContextSupport.CallsSince(recorder, mark, PNOperationType.PNSetUuidMetadataOperation).Count,
                    Is.EqualTo(0), "set_uuid_metadata_basic_usage sent a request");
            }
        }
#pragma warning restore CS0618

        [UnityTest]
        public IEnumerator RemoveUuidMetadataBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await AppContextSupport.SeedUuidAsync(admin, Resources.DefaultUser, "Default user");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.remove_uuid_metadata_basic_usage
                // Remove Metadata for UUID set in the pubnub instance
                PNResult<PNRemoveUuidMetadataResult> removeUuidMetadataResponse = await pubnub.RemoveUuidMetadata()
                    .ExecuteAsync();
                PNRemoveUuidMetadataResult removeUuidMetadataResult = removeUuidMetadataResponse.Result;
                PNStatus status = removeUuidMetadataResponse.Status;
                // snippet.end

                // The SDK tags this DELETE /uuids/<user> request PNRemoveMembershipsOperation, not
                // PNDeleteUuidMetadataOperation (EndPoint/Objects/RemoveUuidMetadataOperation.cs:152 in the C# SDK). The test
                // matches the recorded request by that tag and checks the method and the path.
                var call = await recorder.WaitFor(PNOperationType.PNRemoveMembershipsOperation, RecordTimeout, mark);
                Assertions.RecordedOk(call, "remove_uuid_metadata_basic_usage");
                Assert.That(call.Method, Is.EqualTo("DELETE"), "the removal was not a DELETE request");
                Assert.That(call.Path.EndsWith("/uuids/" + Resources.DefaultUser, StringComparison.Ordinal), Is.True,
                    "the removal did not target the client user metadata");
                Assertions.NoError(removeUuidMetadataResponse.Status, "remove_uuid_metadata_basic_usage");
                var gone = await Wait.Eventually(
                    () => AppContextSupport.ReadUuidAsync(admin, Resources.DefaultUser),
                    read => read.Status.Error && read.Status.StatusCode == 404,
                    "removed uuid metadata");
                Assert.That(gone.Status.StatusCode, Is.EqualTo(404), "the removed uuid metadata is still readable");
            }
        }

        [UnityTest]
        public IEnumerator GetAllChannelMetadataBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await AppContextSupport.SeedChannelAsync(admin, Resources.SampleMyChannel, "Sample channel");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.get_all_channel_metadata_basic_usage
                PNResult<PNGetAllChannelMetadataResult> getAllChannelMetadataResponse = await pubnub.GetAllChannelMetadata()
                    .IncludeCount(true)
                    .IncludeCustom(true)
                    .ExecuteAsync();

                PNGetAllChannelMetadataResult getAllChannelMetadataResult = getAllChannelMetadataResponse.Result;
                PNStatus status2 = getAllChannelMetadataResponse.Status;
                // snippet.end

                var call = await recorder.WaitFor(PNOperationType.PNGetAllChannelMetadataOperation, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_all_channel_metadata_basic_usage");
                Assertions.NoError(getAllChannelMetadataResponse.Status, "get_all_channel_metadata_basic_usage");
                Assert.That(getAllChannelMetadataResult.Channels.Any(item => item.Channel == Resources.SampleMyChannel),
                    Is.True, "the channel list does not hold the seeded channel");
                Assert.That(getAllChannelMetadataResult.TotalCount,
                    Is.GreaterThanOrEqualTo(getAllChannelMetadataResult.Channels.Count),
                    "the total count is smaller than the listed channels");
            }
        }

        [UnityTest]
        public IEnumerator GetChannelMetadataBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await AppContextSupport.SeedChannelAsync(admin, Resources.SampleMyChannel, "Sample channel");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.get_channel_metadata_basic_usage
                // Get Metadata for a specific channel
                PNResult<PNGetChannelMetadataResult> getChannelMetadataResponse = await pubnub.GetChannelMetadata()
                    .Channel("my-channel")
                    .IncludeCustom(true)
                    .ExecuteAsync();

                PNGetChannelMetadataResult getChannelMetadataResult = getChannelMetadataResponse.Result;
                PNStatus status = getChannelMetadataResponse.Status;
                // snippet.end

                var call = await recorder.WaitFor(PNOperationType.PNGetChannelMetadataOperation, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_channel_metadata_basic_usage");
                Assertions.NoError(getChannelMetadataResponse.Status, "get_channel_metadata_basic_usage");
                Assert.That(getChannelMetadataResult.Channel, Is.EqualTo(Resources.SampleMyChannel),
                    "the channel read is not my-channel");
                Assert.That(getChannelMetadataResult.Name, Is.EqualTo("Sample channel"),
                    "the channel read has no seeded name");
            }
        }

        [UnityTest]
        public IEnumerator SetChannelMetadataBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                AppContextSupport.RemoveChannelAfterTest(admin, Resources.SampleMyChannel);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.set_channel_metadata_basic_usage
                // Set Metadata for a specific channel
                PNResult<PNSetChannelMetadataResult> setChannelMetadataResponse = await pubnub.SetChannelMetadata()
                    .Channel("my-channel")
                    .Name("John Doe")
                    .Description("sample description")
                    .Custom(new Dictionary<string, object>() { { "color", "blue" } })
                    .IncludeCustom(true)
                    .ExecuteAsync();

                PNSetChannelMetadataResult setChannelMetadataResult = setChannelMetadataResponse.Result;
                PNStatus status = setChannelMetadataResponse.Status;
                // snippet.end

                var call = await recorder.WaitFor(PNOperationType.PNSetChannelMetadataOperation, RecordTimeout, mark);
                Assertions.RecordedOk(call, "set_channel_metadata_basic_usage");
                Assertions.NoError(setChannelMetadataResponse.Status, "set_channel_metadata_basic_usage");
                var stored = await Wait.Eventually(
                    () => AppContextSupport.ReadChannelAsync(admin, Resources.SampleMyChannel),
                    read => !read.Status.Error && read.Result?.Name == "John Doe",
                    "set channel metadata read back");
                Assert.That(stored.Result.Description, Is.EqualTo("sample description"),
                    "the stored channel has another description");
                Assert.That(stored.Result.Custom?["color"]?.ToString(), Is.EqualTo("blue"),
                    "the stored channel has another custom color");
            }
        }

        [UnityTest]
        public IEnumerator SetChannelMetadataIterativeUpdate() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                AppContextSupport.RemoveChannelAfterTest(admin, Resources.SampleTeamChannel);

                // The sample builds its own client from its config, so its keys are set in hidden lines.
                // snippet.set_channel_metadata_iterative_update
                PNConfiguration config = new PNConfiguration(new UserId("example"))
                {
                    PublishKey = "demo",
                    SubscribeKey = "demo",
                };
                // snippet.hide
                var keys = Env.KeysOf(Role.Open);
                config.PublishKey = keys.PublishKey;
                config.SubscribeKey = keys.SubscribeKey;
                // snippet.show
                Pubnub pubnub = new Pubnub(config);
                string channel = "team.red";
                string name = "Red Team";
                string description = "The channel for Red team.";
                var customField = new Dictionary<string, object>()
                {
                    { "visible", "team" },
                };
                PNResult<PNSetChannelMetadataResult> setChannelMetadataResponse = await pubnub.SetChannelMetadata()
                    .Channel(channel)
                    .Name(name)
                    .Description(description)
                    .Custom(customField)
                    .ExecuteAsync();
                Debug.Log("The channel has been created with name and description.\n");

                // Fetch current object with custom fields
                PNResult<PNGetChannelMetadataResult> currentObjectResponse = await pubnub.GetChannelMetadata()
                    .Channel(channel)
                    .IncludeCustom(true)
                    .ExecuteAsync();
                var currentObject = currentObjectResponse.Result;

                // Initialize the custom field dictionary
                Dictionary<string, object> custom = currentObject?.Custom ?? new Dictionary<string, object>();


                // Add or update the field
                custom["edit"] = "admin";

                // Writing the updated object back to the server
                try
                {
                    setChannelMetadataResponse = await pubnub.SetChannelMetadata()
                        .Channel(channel)
                        .Custom(custom)
                        .Name(currentObject?.Name)
                        .Description(currentObject?.Description)
                        .ExecuteAsync();
                    Debug.Log($"Object has been updated.\n {setChannelMetadataResponse.Result}");
                }
                catch (Exception ex)
                {
                    Debug.Log(ex.Message);
                }
                // snippet.end

                // The sample's client is built from its own config, so its requests are not recorded. The test holds the client
                // for the teardown.
                DocsClients.Track(pubnub);

                Assert.That(Log.Contains("The channel has been created with name and description."), Is.True,
                    "the sample did not log the create line");
                Assert.That(Log.Contains("Object has been updated."), Is.True,
                    "the sample did not log the update line");
                Assertions.NoErrorLogged(Log);
                // The last set result is the update, and it holds the name the sample sent.
                Assertions.NoError(setChannelMetadataResponse.Status, "the sample's update of team.red");
                Assert.That(setChannelMetadataResponse.Result?.Name, Is.EqualTo("Red Team"),
                    "the sample's update result does not hold the team name");

                // The sample's requests are not recorded, so the same update goes through the recorded observer. The recorded
                // request shows that the live keyset accepts the update the sample sends.
                var recorder = DocsClients.RecorderOf(admin);
                var mark = recorder.Mark();
                var repeated = await admin.SetChannelMetadata()
                    .Channel(Resources.SampleTeamChannel)
                    .Name("Red Team")
                    .Description("The channel for Red team.")
                    .Custom(new Dictionary<string, object>() { { "visible", "team" }, { "edit", "admin" } })
                    .ExecuteAsync();
                var call = await recorder.WaitFor(PNOperationType.PNSetChannelMetadataOperation, RecordTimeout, mark);
                Assertions.RecordedOk(call, "the update of team.red through the observer");
                Assertions.NoError(repeated.Status, "the update of team.red through the observer");

                var merged = await Wait.Eventually(
                    () => AppContextSupport.ReadChannelAsync(admin, Resources.SampleTeamChannel),
                    read => !read.Status.Error && read.Result?.Custom?.ContainsKey("edit") == true,
                    "the iterative update read back");
                Assert.That(merged.Result.Custom?["visible"]?.ToString(), Is.EqualTo("team"),
                    "the iterative update dropped the visible field");
                Assert.That(merged.Result.Custom?["edit"]?.ToString(), Is.EqualTo("admin"),
                    "the iterative update did not write the edit field");
            }
        }

        [UnityTest]
        public IEnumerator RemoveChannelMetadataBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // The sample removes mychannel. The test seeds it, and seeds my-channel as a channel the sample must leave alone.
                await AppContextSupport.SeedChannelAsync(admin, Resources.SampleMyChannelNoDash, "Channel to remove");
                await AppContextSupport.SeedChannelAsync(admin, Resources.SampleMyChannel, "Other channel");
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.remove_channel_metadata_basic_usage
                // Delete Metadata for a specific channel
                PNResult<PNRemoveChannelMetadataResult> removeChannelMetadataResponse = await pubnub.RemoveChannelMetadata()
                    .Channel("mychannel")
                    .ExecuteAsync();

                PNRemoveChannelMetadataResult removeChannelMetadataResult = removeChannelMetadataResponse.Result;
                PNStatus status = removeChannelMetadataResponse.Status;
                // snippet.end

                var call = await recorder.WaitFor(PNOperationType.PNDeleteChannelMetadataOperation, RecordTimeout, mark);
                Assertions.RecordedOk(call, "remove_channel_metadata_basic_usage");
                Assertions.NoError(removeChannelMetadataResponse.Status, "remove_channel_metadata_basic_usage");
                var removed = await Wait.Eventually(
                    () => AppContextSupport.ReadChannelAsync(admin, Resources.SampleMyChannelNoDash),
                    read => read.Status.Error && read.Status.StatusCode == 404,
                    "removed channel metadata");
                Assert.That(removed.Status.StatusCode, Is.EqualTo(404), "the removed channel metadata is still readable");
                var kept = await AppContextSupport.ReadChannelAsync(admin, Resources.SampleMyChannel);
                Assertions.NoError(kept.Status, "read my-channel after the remove sample");
                Assert.That(kept.Result.Name, Is.EqualTo("Other channel"), "the remove sample changed my-channel");
            }
        }

        [UnityTest]
        public IEnumerator GetMembershipsBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await AppContextSupport.SeedMembershipAsync(admin, Resources.SampleMyUuid, Resources.Ch1);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.get_memberships_basic_usage
                PNResult<PNMembershipsResult> getMembershipsResponse = await pubnub.GetMemberships()
                    .Uuid("my-uuid")
                    .Include(new PNMembershipField[] { PNMembershipField.CUSTOM, PNMembershipField.CHANNEL, PNMembershipField.CHANNEL_CUSTOM })
                    .IncludeCount(true)
                    .Page(new PNPageObject() { Next = "", Prev = "" })
                    .ExecuteAsync();

                PNMembershipsResult getMembeshipsResult = getMembershipsResponse.Result;
                PNStatus status = getMembershipsResponse.Status;
                // snippet.end

                var call = await recorder.WaitFor(PNOperationType.PNGetMembershipsOperation, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_memberships_basic_usage");
                Assertions.NoError(getMembershipsResponse.Status, "get_memberships_basic_usage");
                Assert.That(AppContextSupport.MembershipChannels(getMembeshipsResult).Contains(Resources.Ch1), Is.True,
                    "the memberships of my-uuid do not hold the seeded channel");
            }
        }

        [UnityTest]
        public IEnumerator SetMembershipsBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                AppContextSupport.RemoveMembershipAfterTest(admin, Resources.SampleMyUuid, Resources.SampleMyChannel);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.set_memberships_basic_usage
                List<PNMembership> setMembershipChannelMetadataIdList =
        	        new() {
        		        new PNMembership()
        			        { Channel = "my-channel", Custom = new Dictionary<string, object>() { { "item", "book" } } }
        	        };

                PNResult<PNMembershipsResult> setMembershipsResponse = await pubnub.SetMemberships()
                    .Uuid("my-uuid")
                    .Channels(setMembershipChannelMetadataIdList)
                    .Include(new PNMembershipField[] { PNMembershipField.CUSTOM, PNMembershipField.CHANNEL, PNMembershipField.CHANNEL_CUSTOM })
                    .IncludeCount(true)
                    .ExecuteAsync();

                PNMembershipsResult setMembershipsResult = setMembershipsResponse.Result;
                PNStatus status = setMembershipsResponse.Status;
                // snippet.end

                var call = await recorder.WaitFor(PNOperationType.PNSetMembershipsOperation, RecordTimeout, mark);
                Assertions.RecordedOk(call, "set_memberships_basic_usage");
                Assertions.NoError(setMembershipsResponse.Status, "set_memberships_basic_usage");
                Assert.That(AppContextSupport.MembershipChannels(setMembershipsResult).Contains(Resources.SampleMyChannel),
                    Is.True, "the set result does not hold my-channel");
                var stored = await Wait.Eventually(
                    () => AppContextSupport.ReadMembershipsAsync(admin, Resources.SampleMyUuid),
                    read => AppContextSupport.MembershipChannels(read.Result).Contains(Resources.SampleMyChannel),
                    "set memberships read back");
                Assertions.NoError(stored.Status, "read the memberships after the set sample");
            }
        }

        [UnityTest]
        public IEnumerator RemoveMembershipsBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await AppContextSupport.SeedMembershipAsync(admin, Resources.SamplePlainUuid, Resources.SampleMyChannel);
                await AppContextSupport.SeedMembershipAsync(admin, Resources.SamplePlainUuid, Resources.SampleYourChannel);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.remove_memberships_basic_usage
                List<string> removeMembershipList =
        	        new() {
        		        "my-channel",
        		        "your-channel"
        	        };

                PNResult<PNMembershipsResult> removeMembershipsResponse = await pubnub.RemoveMemberships()
                    .Uuid("uuid")
                    .Channels(removeMembershipList)
                    .Include(new PNMembershipField[] { PNMembershipField.CUSTOM, PNMembershipField.CHANNEL, PNMembershipField.CHANNEL_CUSTOM })
                    .IncludeCount(true)
                    .ExecuteAsync();

                PNMembershipsResult removeMembershipsResult = removeMembershipsResponse.Result;
                PNStatus status2 = removeMembershipsResponse.Status;
                // snippet.end

                var call = await recorder.WaitFor(PNOperationType.PNRemoveMembershipsOperation, RecordTimeout, mark);
                Assertions.RecordedOk(call, "remove_memberships_basic_usage");
                Assertions.NoError(removeMembershipsResponse.Status, "remove_memberships_basic_usage");
                Assert.That(AppContextSupport.MembershipChannels(removeMembershipsResult).Contains(Resources.SampleMyChannel),
                    Is.False, "the remove result still holds my-channel");
                Assert.That(AppContextSupport.MembershipChannels(removeMembershipsResult).Contains(Resources.SampleYourChannel),
                    Is.False, "the remove result still holds your-channel");
                var stored = await Wait.Eventually(
                    () => AppContextSupport.ReadMembershipsAsync(admin, Resources.SamplePlainUuid),
                    read => !AppContextSupport.MembershipChannels(read.Result).Contains(Resources.SampleMyChannel)
                        && !AppContextSupport.MembershipChannels(read.Result).Contains(Resources.SampleYourChannel),
                    "removed memberships read back");
                Assertions.NoError(stored.Status, "read the memberships after the remove sample");
            }
        }

        [UnityTest]
        public IEnumerator ManageMembershipsBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // The sample sets ch1, ch2 and ch3 and removes ch4. The test seeds ch4 and registers the removal of the others.
                await AppContextSupport.SeedMembershipAsync(admin, Resources.SampleMyUuid, Resources.SampleCh4);
                AppContextSupport.RemoveMembershipAfterTest(admin, Resources.SampleMyUuid, Resources.Ch1);
                AppContextSupport.RemoveMembershipAfterTest(admin, Resources.SampleMyUuid, Resources.Ch2);
                AppContextSupport.RemoveMembershipAfterTest(admin, Resources.SampleMyUuid, Resources.Ch3);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.manage_memberships_basic_usage
                List<PNMembership> setMembrshipList =
        	        new() {
        		        new PNMembership()
        			        { Channel = "ch1", Custom = new Dictionary<string, object>() { { "say", "hello" } } },
        		        new PNMembership()
        			        { Channel = "ch2", Custom = new Dictionary<string, object>() { { "say", "world" } } },
        		        new PNMembership() { Channel = "ch3", Custom = new Dictionary<string, object>() { { "say", "bye" } } }
        	        };

                List<string> removeMembrshipList = new() { "ch4" };

                PNResult<PNMembershipsResult> manageMmbrshipsResponse = await pubnub.ManageMemberships()
                    .Uuid("my-uuid")
                    .Set(setMembrshipList)
                    .Remove(removeMembrshipList)
                    .Include(new PNMembershipField[] { PNMembershipField.CUSTOM, PNMembershipField.CHANNEL, PNMembershipField.CHANNEL_CUSTOM })
                    .IncludeCount(true)
                    .Page(new PNPageObject() { Next = "", Prev = "" })
                    .Sort(new List<string>() { "channel.id:asc" })
                    .ExecuteAsync();

                PNMembershipsResult manageMmbrshipsResult = manageMmbrshipsResponse.Result;
                PNStatus status = manageMmbrshipsResponse.Status;
                // snippet.end

                var call = await recorder.WaitFor(PNOperationType.PNManageMembershipsOperation, RecordTimeout, mark);
                Assertions.RecordedOk(call, "manage_memberships_basic_usage");
                Assertions.NoError(manageMmbrshipsResponse.Status, "manage_memberships_basic_usage");
                var listed = AppContextSupport.MembershipChannels(manageMmbrshipsResult);
                Assert.That(listed.Contains(Resources.Ch1) && listed.Contains(Resources.Ch2) && listed.Contains(Resources.Ch3),
                    Is.True, "the manage result does not hold the three set channels");
                Assert.That(listed.Contains(Resources.SampleCh4), Is.False, "the manage result still holds the removed channel");
            }
        }

        [UnityTest]
        public IEnumerator GetChannelMembersBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await AppContextSupport.SeedChannelMemberAsync(admin, Resources.SampleMyChannel, Resources.SampleMyUuid);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.get_channel_members_basic_usage
                // Get Members (uuids) for a specific channel
                PNResult<PNChannelMembersResult> getChannelMembersResponse = await pubnub.GetChannelMembers()
                    .Channel("my-channel")
                    .Include(new PNChannelMemberField[] { PNChannelMemberField.CUSTOM, PNChannelMemberField.UUID, PNChannelMemberField.UUID_CUSTOM })
                    .IncludeCount(true)
                    .ExecuteAsync();

                PNChannelMembersResult getChannelMembersResult = getChannelMembersResponse.Result;
                PNStatus status2 = getChannelMembersResponse.Status;
                // snippet.end

                var call = await recorder.WaitFor(PNOperationType.PNGetChannelMembersOperation, RecordTimeout, mark);
                Assertions.RecordedOk(call, "get_channel_members_basic_usage");
                Assertions.NoError(getChannelMembersResponse.Status, "get_channel_members_basic_usage");
                Assert.That(AppContextSupport.MemberUuids(getChannelMembersResult).Contains(Resources.SampleMyUuid), Is.True,
                    "the members of my-channel do not hold the seeded user");
            }
        }

        [UnityTest]
        public IEnumerator SetChannelMembersBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                AppContextSupport.RemoveChannelMemberAfterTest(admin, Resources.SampleMyChannel, Resources.SampleMyUuid);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.set_channel_members_basic_usage
                // Add Members (UUID) for a specific channel
                List<PNChannelMember> setMemberChannelList =
        	        new() {
        		        new PNChannelMember()
        			        { Uuid = "my-uuid", Custom = new Dictionary<string, object>() { { "planet", "earth" } } }
        	        };

                PNResult<PNChannelMembersResult> setChannelMembersResponse = await pubnub.SetChannelMembers()
                    .Channel("my-channel")
                    .Uuids(setMemberChannelList)
                    .Include(new PNChannelMemberField[] { PNChannelMemberField.CUSTOM, PNChannelMemberField.UUID, PNChannelMemberField.UUID_CUSTOM })
                    .IncludeCount(true)
                    .ExecuteAsync();

                PNChannelMembersResult setChannelMembersResult = setChannelMembersResponse.Result;
                PNStatus status2 = setChannelMembersResponse.Status;
                // snippet.end

                var call = await recorder.WaitFor(PNOperationType.PNSetChannelMembersOperation, RecordTimeout, mark);
                Assertions.RecordedOk(call, "set_channel_members_basic_usage");
                Assertions.NoError(setChannelMembersResponse.Status, "set_channel_members_basic_usage");
                Assert.That(AppContextSupport.MemberUuids(setChannelMembersResult).Contains(Resources.SampleMyUuid), Is.True,
                    "the set result does not hold my-uuid");
                var stored = await Wait.Eventually(
                    () => AppContextSupport.ReadChannelMembersAsync(admin, Resources.SampleMyChannel),
                    read => AppContextSupport.MemberUuids(read.Result).Contains(Resources.SampleMyUuid),
                    "set channel members read back");
                Assertions.NoError(stored.Status, "read the channel members after the set sample");
            }
        }

        [UnityTest]
        public IEnumerator RemoveChannelMembersBasicUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                await AppContextSupport.SeedChannelMemberAsync(admin, Resources.SampleMyChannel, Resources.SampleMyUuid);
                await AppContextSupport.SeedChannelMemberAsync(admin, Resources.SampleMyChannel, Resources.SampleYourUuid);
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.remove_channel_members_basic_usage
                // Remove Members (UUID) for a specific channel
                List<string> removeChannelMemberList =
        	        new() {
        		        "my-uuid",
        		        "your-uuid"
        	        };

                PNResult<PNChannelMembersResult> removeChannelMembersResponse = await pubnub.RemoveChannelMembers()
                    .Channel("my-channel")
                    .Uuids(removeChannelMemberList)
                    .Include(new PNChannelMemberField[] { PNChannelMemberField.CUSTOM, PNChannelMemberField.UUID, PNChannelMemberField.UUID_CUSTOM })
                    .IncludeCount(true)
                    .ExecuteAsync();

                PNChannelMembersResult removeChannelMembersResult = removeChannelMembersResponse.Result;
                PNStatus status = removeChannelMembersResponse.Status;
                // snippet.end

                var call = await recorder.WaitFor(PNOperationType.PNRemoveChannelMembersOperation, RecordTimeout, mark);
                Assertions.RecordedOk(call, "remove_channel_members_basic_usage");
                Assertions.NoError(removeChannelMembersResponse.Status, "remove_channel_members_basic_usage");
                Assert.That(AppContextSupport.MemberUuids(removeChannelMembersResult).Contains(Resources.SampleMyUuid), Is.False,
                    "the remove result still holds my-uuid");
                Assert.That(AppContextSupport.MemberUuids(removeChannelMembersResult).Contains(Resources.SampleYourUuid), Is.False,
                    "the remove result still holds your-uuid");
                var stored = await Wait.Eventually(
                    () => AppContextSupport.ReadChannelMembersAsync(admin, Resources.SampleMyChannel),
                    read => !AppContextSupport.MemberUuids(read.Result).Contains(Resources.SampleMyUuid)
                        && !AppContextSupport.MemberUuids(read.Result).Contains(Resources.SampleYourUuid),
                    "removed channel members read back");
                Assertions.NoError(stored.Status, "read the channel members after the remove sample");
            }
        }
    }
}
