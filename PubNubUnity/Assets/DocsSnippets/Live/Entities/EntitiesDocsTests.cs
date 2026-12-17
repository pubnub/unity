// snippet.using
using PubnubApi;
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

namespace PubnubApi.Unity.DocsSnippets.Live.Entities {
    /// <summary>
    /// Live tests of the App Context docs samples in Entities/EntitiesSample.cs. The live test keeps the Unity client setup
    /// of the samples. The other samples, which read and write user and channel metadata, memberships and channel members, are
    /// compiled only, because the C# SDK docs tests run them against the live service.
    /// </summary>
    public class EntitiesDocsTests : DocsSnippetTest {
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

        private async Task GetUuidMetadataBasicUsage(Pubnub pubnub) {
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
            // lint: compile-only covered by the C# SDK docs tests
        }

#pragma warning disable CS0618
        private async Task SetUuidMetadataBasicUsage(Pubnub pubnub, PNConfiguration config) {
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
            // lint: compile-only covered by the C# SDK docs tests
        }

#pragma warning restore CS0618

        private async Task RemoveUuidMetadataBasicUsage(Pubnub pubnub) {
                // snippet.remove_uuid_metadata_basic_usage
                // Remove Metadata for UUID set in the pubnub instance
                PNResult<PNRemoveUuidMetadataResult> removeUuidMetadataResponse = await pubnub.RemoveUuidMetadata()
                    .ExecuteAsync();
                PNRemoveUuidMetadataResult removeUuidMetadataResult = removeUuidMetadataResponse.Result;
                PNStatus status = removeUuidMetadataResponse.Status;
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetAllChannelMetadataBasicUsage(Pubnub pubnub) {
                // snippet.get_all_channel_metadata_basic_usage
                PNResult<PNGetAllChannelMetadataResult> getAllChannelMetadataResponse = await pubnub.GetAllChannelMetadata()
                    .IncludeCount(true)
                    .IncludeCustom(true)
                    .ExecuteAsync();

                PNGetAllChannelMetadataResult getAllChannelMetadataResult = getAllChannelMetadataResponse.Result;
                PNStatus status2 = getAllChannelMetadataResponse.Status;
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetChannelMetadataBasicUsage(Pubnub pubnub) {
                // snippet.get_channel_metadata_basic_usage
                // Get Metadata for a specific channel
                PNResult<PNGetChannelMetadataResult> getChannelMetadataResponse = await pubnub.GetChannelMetadata()
                    .Channel("my-channel")
                    .IncludeCustom(true)
                    .ExecuteAsync();

                PNGetChannelMetadataResult getChannelMetadataResult = getChannelMetadataResponse.Result;
                PNStatus status = getChannelMetadataResponse.Status;
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task SetChannelMetadataBasicUsage(Pubnub pubnub) {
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
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task SetChannelMetadataIterativeUpdate() {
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
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task RemoveChannelMetadataBasicUsage(Pubnub pubnub) {
                // snippet.remove_channel_metadata_basic_usage
                // Delete Metadata for a specific channel
                PNResult<PNRemoveChannelMetadataResult> removeChannelMetadataResponse = await pubnub.RemoveChannelMetadata()
                    .Channel("mychannel")
                    .ExecuteAsync();

                PNRemoveChannelMetadataResult removeChannelMetadataResult = removeChannelMetadataResponse.Result;
                PNStatus status = removeChannelMetadataResponse.Status;
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetMembershipsBasicUsage(Pubnub pubnub) {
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
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task SetMembershipsBasicUsage(Pubnub pubnub) {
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
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task RemoveMembershipsBasicUsage(Pubnub pubnub) {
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
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task ManageMembershipsBasicUsage(Pubnub pubnub) {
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
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GetChannelMembersBasicUsage(Pubnub pubnub) {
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
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task SetChannelMembersBasicUsage(Pubnub pubnub) {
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
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task RemoveChannelMembersBasicUsage(Pubnub pubnub) {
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
            // lint: compile-only covered by the C# SDK docs tests
        }
    }
}
