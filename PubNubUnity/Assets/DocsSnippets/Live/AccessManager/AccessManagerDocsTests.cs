// snippet.using
using PubnubApi;
using PubnubApi.Unity;

// snippet.end

using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace PubnubApi.Unity.DocsSnippets.Live.AccessManager {
    /// <summary>
    /// Live test of the Access Manager pubnub_init sample (AccessManager/AccessManagerSample.cs). It runs the sample's
    /// configuration with the secret key of the Access Manager keyset and grants and revokes one token with it. The token
    /// samples below are compiled only, because the C# SDK docs tests run them against the live service.
    /// </summary>
    public class AccessManagerDocsTests : DocsSnippetTest {
        /// <summary>The channel that the tests grant for themselves. The samples name their own channels.</summary>
        private const string GrantedChannel = "docs-snippets-granted";

        [UnityTest]
        public IEnumerator PubnubInit() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // snippet.pubnub_init
                //Create configuration
                PNConfiguration pnConfiguration = new PNConfiguration(new UserId("myUniqueUserId"))
                {
        	        SubscribeKey = "YOUR_SUBSCRIBE_KEY",
        	        PublishKey = "YOUR_PUBLISH_KEY",
        	        // WARNING: The SecretKey grants full admin access to your keyset. Set it ONLY in secure,
        	        // server-side applications. Never ship the SecretKey in a client app (game build, mobile, browser).
        	        SecretKey = "YOUR_SECRET_KEY",
                };
                //Create a new PubNub instance
                Pubnub pubnub = PubnubUnityUtils.NewUnityPubnub(pnConfiguration);

                // If you're using Unity Editor setup you can get the Pubnub instance from PNManagerBehaviour
                // For more details, see https://www.pubnub.com/docs/sdks/unity#configure-pubnub
                /*
                [SerializeField] private PNManagerBehaviour pubnubManager;
                Pubnub pubnub = pubnubManager.pubnub;
                */

                // snippet.end

                Assert.That(pnConfiguration.SubscribeKey, Is.EqualTo("YOUR_SUBSCRIBE_KEY"),
                    "the documented subscribe key changed");
                Assert.That(pnConfiguration.PublishKey, Is.EqualTo("YOUR_PUBLISH_KEY"),
                    "the documented publish key changed");
                Assert.That(pnConfiguration.UserId.ToString(), Is.EqualTo(Resources.SampleUser),
                    "the documented user id is not the sample user id");
                Assert.That(string.IsNullOrEmpty(pnConfiguration.SecretKey), Is.False,
                    "the documented configuration has no secret key, so the grant below would not need one");
                DocsClients.Track(pubnub);

                // The live copy: the same user id with the secret key of the Access Manager keyset. Only the keys differ.
                var live = AccessManagerSupport.Server(Role.Pam, pnConfiguration.UserId.ToString());
                var granted = await Retry.Transient(
                    () => live.GrantToken()
                        .TTL(1)
                        .AuthorizedUuid(Resources.SampleUser)
                        .Resources(new PNTokenResources {
                            Channels = new Dictionary<string, PNTokenAuthValues> {
                                { GrantedChannel, new PNTokenAuthValues { Read = true } },
                            },
                        })
                        .ExecuteAsync(),
                    "grant the token with the live secret key");
                Assertions.NoError(granted.Status, "grant the token with the live secret key");
                var token = granted.Result?.Token;
                AccessManagerSupport.RevokeAfter(live, "revoke the pubnub_init token", token);
                Assert.That(string.IsNullOrEmpty(token), Is.False, "the grant with the live secret key returned no token");
            }
        }

        private async Task RevokeToken(Pubnub pubnub) {
                // snippet.revoke_token
                PNResult<PNAccessManagerRevokeTokenResult> revokeTokenResponse = await pubnub
                    .RevokeToken()
                    .Token("p0thisAkFl043rhDdHRsCkNDcGF0pERjaGFuoENnctokenVzcqBDc3BjoERtZXRhoENzaWdYIGOAeTyWGJI")
                    .ExecuteAsync();
                PNAccessManagerRevokeTokenResult revokeTokenResult = revokeTokenResponse.Result;
                PNStatus revokeTokenStatus = revokeTokenResponse.Status;
                if (!revokeTokenStatus.Error && revokeTokenResult != null)
                {
                    Debug.Log("Revoke token success");
                }
                else
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(revokeTokenStatus));
                }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private void SetToken(Pubnub pubnub) {
                // snippet.set_token
                pubnub.SetAuthToken(
                    "p0thisAkFl043rhDdHRsCkNyZXisRGNoYW6hanNlY3JldAFDZ3Jwsample3KgQ3NwY6BDcGF0pERjaGFuoENnctokenVzcqBDc3BjoERtZXRhoENzaWdYIGOAeTyWGJI");

                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private void ParseTokenUsage(Pubnub pubnub) {
                // snippet.parse_token_usage
                var parsedTokenContent =
                    pubnub.ParseToken(
                        "p0thisAkFl043rhDdHRsCkNyZXisRGNoYW6hanNlY3JldAFDZ3Jwsample3KgQ3NwY6BDcGF0pERjaGFuoENnctokenVzcqBDc3BjoERtZXRhoENzaWdYIGOAeTyWGJI");
                var parsedTokenJson = pubnub.JsonPluggableLibrary.SerializeToJsonString(parsedTokenContent);
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private void ParseTokenResult() {
#if false
                // snippet.parse_token_result
                {
                   "Version":2,
                   "Timestamp":1619718521,
                   "TTL":15,
                   "AuthorizedUuid":"my_uuid",
                   "Resources":{
                      "Uuids":{
                        "uuid-id":{
                            "Read":true,
                            "Write":true,
                            "Manage":true,
                            "Delete":true,
                            "Get":true,
                            "Update":true,
                            "Join":true
                        }
                      },
                      "Channels":{
                        "channel-id":{
                            "Read":true,
                            "Write":true,
                            "Manage":true,
                            "Delete":true,
                            "Get":true,
                            "Update":true,
                            "Join":true
                        }
                      },
                      "ChannelGroups":{
                        "group-id":{
                            "Read":true,
                            "Write":true,
                            "Manage":true,
                            "Delete":true,
                            "Get":true,
                            "Update":true,
                            "Join":true
                        }
                      }
                   },
                   "Patterns":{
                      "Uuids":{
                        "uuid-pattern":{
                            "Read":true,
                            "Write":true,
                            "Manage":true,
                            "Delete":true,
                            "Get":true,
                            "Update":true,
                            "Join":true
                        }
                      },
                      "Channels":{
                        "channel-pattern":{
                            "Read":true,
                            "Write":true,
                            "Manage":true,
                            "Delete":true,
                            "Get":true,
                            "Update":true,
                            "Join":true
                        }
                      },
                      "ChannelGroups":{
                        "group-pattern":{
                            "Read":true,
                            "Write":true,
                            "Manage":true,
                            "Delete":true,
                            "Get":true,
                            "Update":true,
                            "Join":true
                        }
                      }
                   }
                }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
#endif
        }

        private void ParseTokenCategories(Pubnub pubnub) {
                    // snippet.parse_token_categories
                    PNTokenContent parsedTokenContent =
                        pubnub.ParseToken(
                            "p0thisAkFl043rhDdHRsCkNyZXisRGNoYW6hanNlY3JldAFDZ3Jwsample3KgQ3NwY6BDcGF0pERjaGFuoENnctokenVzcqBDc3BjoERtZXRhoENzaWdYIGOAeTyWGJI");

                    // category permissions are decoded from the "cat" section of the token
                    bool canListChannelMetadata = parsedTokenContent.Categories?.Channels?.Get ?? false;
                    bool canListUuidMetadata = parsedTokenContent.Categories?.Uuids?.Get ?? false;
                    Debug.Log($"Channels get: {canListChannelMetadata}, uuids get: {canListUuidMetadata}");
                    // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GrantTokenComplex(Pubnub pubnub) {
                // snippet.grant_token_complex
                // WARNING: GrantToken requires the SecretKey and must ONLY be called from a secure, server-side application. Never ship token-granting logic in a client app.
                PNResult<PNAccessManagerTokenResult> grantTokenResponse = await pubnub.GrantToken()
                    .TTL(15)
                    .AuthorizedUuid("my-authorized-uuid")
                    .Resources(new PNTokenResources()
                    {
                        Channels = new Dictionary<string, PNTokenAuthValues>() {
                            { "channel-a", new PNTokenAuthValues() { Read = true } },
                            { "channel-b", new PNTokenAuthValues() { Read = true, Write = true } },
                            { "channel-c", new PNTokenAuthValues() { Read = true, Write = true } },
                            { "channel-d", new PNTokenAuthValues() { Read = true, Write = true } }},
                        ChannelGroups = new Dictionary<string, PNTokenAuthValues>() {
                            { "channel-group-b", new PNTokenAuthValues() { Read = true } } },
                        Uuids = new Dictionary<string, PNTokenAuthValues>() {
                            { "uuid-c", new PNTokenAuthValues() { Get = true } },
                            { "uuid-d", new PNTokenAuthValues() { Get = true, Update = true } }}
                    })
                    .ExecuteAsync();
                PNAccessManagerTokenResult grantTokenResult = grantTokenResponse.Result;
                PNStatus grantTokenStatus = grantTokenResponse.Status;
                if (!grantTokenStatus.Error && grantTokenResult != null)
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(grantTokenResult));
                }
                else
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(grantTokenStatus));
                }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GrantTokenRegex(Pubnub pubnub) {
                // snippet.grant_token_regex
                // WARNING: GrantToken requires the SecretKey and must ONLY be called from a secure, server-side application. Never ship token-granting logic in a client app.
                PNResult<PNAccessManagerTokenResult> grantTokenResponse = await pubnub.GrantToken()
                    .TTL(15)
                    .AuthorizedUuid("my-authorized-uuid")
                    .Patterns(new PNTokenPatterns()
                    {
                        Channels = new Dictionary<string, PNTokenAuthValues>() {
                            { "channel-[A-Za-z0-9]", new PNTokenAuthValues() { Read = true } }}
                    })
                    .ExecuteAsync();
                PNAccessManagerTokenResult grantTokenResult = grantTokenResponse.Result;
                PNStatus grantTokenStatus = grantTokenResponse.Status;
                if (!grantTokenStatus.Error && grantTokenResult != null)
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(grantTokenResult));
                }
                else
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(grantTokenStatus));
                }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GrantTokenComplexWithRegex(Pubnub pubnub) {
                // snippet.grant_token_complex_with_regex
                // WARNING: GrantToken requires the SecretKey and must ONLY be called from a secure, server-side application. Never ship token-granting logic in a client app.
                PNResult<PNAccessManagerTokenResult> grantTokenResponse = await pubnub.GrantToken()
                    .TTL(15)
                    .AuthorizedUuid("my-authorized-uuid")
                    .Resources(new PNTokenResources()
                    {
                        Channels = new Dictionary<string, PNTokenAuthValues>() {
                            { "channel-a", new PNTokenAuthValues() { Read = true } },
                            { "channel-b", new PNTokenAuthValues() { Read = true, Write = true } },
                            { "channel-c", new PNTokenAuthValues() { Read = true, Write = true } },
                            { "channel-d", new PNTokenAuthValues() { Read = true, Write = true } }},
                        ChannelGroups = new Dictionary<string, PNTokenAuthValues>() {
                            { "channel-group-b", new PNTokenAuthValues() { Read = true } } },
                        Uuids = new Dictionary<string, PNTokenAuthValues>() {
                            { "uuid-c", new PNTokenAuthValues() { Get = true } },
                            { "uuid-d", new PNTokenAuthValues() { Get = true, Update = true } }}
                    })
                    .Patterns(new PNTokenPatterns()
                    {
                        Channels = new Dictionary<string, PNTokenAuthValues>() {
                            { "channel-[A-Za-z0-9]", new PNTokenAuthValues() { Read = true } }}
                    })
                    .ExecuteAsync();
                PNAccessManagerTokenResult grantTokenResult = grantTokenResponse.Result;
                PNStatus grantTokenStatus = grantTokenResponse.Status;
                if (!grantTokenStatus.Error && grantTokenResult != null)
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(grantTokenResult));
                }
                else
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(grantTokenStatus));
                }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GrantTokenCategories(Pubnub pubnub) {
                // snippet.grant_token_categories
                // WARNING: GrantToken requires the SecretKey and must ONLY be called from a secure, server-side application. Never ship token-granting logic in a client app.
                PNResult<PNAccessManagerTokenResult> grantTokenResponse = await pubnub.GrantToken()
                    .TTL(15)
                    .AuthorizedUuid("my-authorized-uuid")
                    .Categories(new PNTokenCategories()
                    {
                        // allow listing all channel metadata
                        Channels = new PNTokenCategoryPermissions() { Get = true },
                        // allow listing all uuid metadata
                        Uuids = new PNTokenCategoryPermissions() { Get = true }
                    })
                    .ExecuteAsync();
                PNAccessManagerTokenResult grantTokenResult = grantTokenResponse.Result;
                PNStatus grantTokenStatus = grantTokenResponse.Status;
                if (!grantTokenStatus.Error && grantTokenResult != null)
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(grantTokenResult));
                }
                else
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(grantTokenStatus));
                }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task BasicUsageOld(Pubnub pubnub) {
                // snippet.basic_usage_old
                // WARNING: GrantToken requires the SecretKey and must ONLY be called from a secure, server-side application. Never ship token-granting logic in a client app.
                PNResult<PNAccessManagerTokenResult> grantTokenResponse = await pubnub.GrantToken()
                    .TTL(15)
                    .AuthorizedUserId("my-authorized-userId")
                    .Resources(new PNTokenResources()
                    {
                        Spaces = new Dictionary<string, PNTokenAuthValues>() {
                            { "my-space", new PNTokenAuthValues() { Read = true } } } // False to disallow
                    })
                    .ExecuteAsync();
                PNAccessManagerTokenResult grantTokenResult = grantTokenResponse.Result;
                PNStatus grantTokenStatus = grantTokenResponse.Status;
                //PNAccessManagerTokenResult is a parsed and abstracted response from the server
                if (!grantTokenStatus.Error && grantTokenResult != null)
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(grantTokenResult));
                }
                else
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(grantTokenStatus));
                }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GrantTokenComplexOld(Pubnub pubnub) {
                // snippet.grant_token_complex_old
                // WARNING: GrantToken requires the SecretKey and must ONLY be called from a secure, server-side application. Never ship token-granting logic in a client app.
                PNResult<PNAccessManagerTokenResult> grantTokenResponse = await pubnub.GrantToken()
                    .TTL(15)
                    .AuthorizedUserId("my-authorized-userId")
                    .Resources(new PNTokenResources()
                    {
                        Spaces = new Dictionary<string, PNTokenAuthValues>() {
                            { "space-a", new PNTokenAuthValues() { Read = true } },
                            { "space-b", new PNTokenAuthValues() { Read = true, Write = true } },
                            { "space-c", new PNTokenAuthValues() { Read = true, Write = true } },
                            { "space-d", new PNTokenAuthValues() { Read = true, Write = true } }},
                        Users = new Dictionary<string, PNTokenAuthValues>() {
                            { "user-c", new PNTokenAuthValues() { Get = true } },
                            { "user-d", new PNTokenAuthValues() { Get = true, Update = true } }}
                    })
                    .ExecuteAsync();
                PNAccessManagerTokenResult grantTokenResult = grantTokenResponse.Result;
                PNStatus grantTokenStatus = grantTokenResponse.Status;
                if (!grantTokenStatus.Error && grantTokenResult != null)
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(grantTokenResult));
                }
                else
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(grantTokenStatus));
                }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GrantTokenOldRegex(Pubnub pubnub) {
                // snippet.grant_token_old_regex
                // WARNING: GrantToken requires the SecretKey and must ONLY be called from a secure, server-side application. Never ship token-granting logic in a client app.
                PNResult<PNAccessManagerTokenResult> grantTokenResponse = await pubnub.GrantToken()
                    .TTL(15)
                    .AuthorizedUserId("my-authorized-userId")
                    .Patterns(new PNTokenPatterns()
                    {
                        Spaces = new Dictionary<string, PNTokenAuthValues>() {
                            { "space-[A-Za-z0-9]", new PNTokenAuthValues() { Read = true } }}
                    })
                    .ExecuteAsync();
                PNAccessManagerTokenResult grantTokenResult = grantTokenResponse.Result;
                PNStatus grantTokenStatus = grantTokenResponse.Status;
                if (!grantTokenStatus.Error && grantTokenResult != null)
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(grantTokenResult));
                }
                else
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(grantTokenStatus));
                }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GrantTokenComplexOldWithRegex(Pubnub pubnub) {
                // snippet.grant_token_complex_old_with_regex
                // WARNING: GrantToken requires the SecretKey and must ONLY be called from a secure, server-side application. Never ship token-granting logic in a client app.
                PNResult<PNAccessManagerTokenResult> grantTokenResponse = await pubnub.GrantToken()
                    .TTL(15)
                    .AuthorizedUserId("my-authorized-userId")
                    .Resources(new PNTokenResources()
                    {
                        Spaces = new Dictionary<string, PNTokenAuthValues>() {
                            { "space-a", new PNTokenAuthValues() { Read = true } },
                            { "space-b", new PNTokenAuthValues() { Read = true, Write = true } },
                            { "space-c", new PNTokenAuthValues() { Read = true, Write = true } },
                            { "space-d", new PNTokenAuthValues() { Read = true, Write = true } }},
                        Users = new Dictionary<string, PNTokenAuthValues>() {
                            { "user-c", new PNTokenAuthValues() { Get = true } },
                            { "user-d", new PNTokenAuthValues() { Get = true, Update = true } }}
                    })
                    .Patterns(new PNTokenPatterns()
                    {
                        Spaces = new Dictionary<string, PNTokenAuthValues>() {
                            { "space-[A-Za-z0-9]", new PNTokenAuthValues() { Read = true } }}
                    })
                    .ExecuteAsync();
                PNAccessManagerTokenResult grantTokenResult = grantTokenResponse.Result;
                PNStatus grantTokenStatus = grantTokenResponse.Status;
                if (!grantTokenStatus.Error && grantTokenResult != null)
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(grantTokenResult));
                }
                else
                {
                    Debug.Log(pubnub.JsonPluggableLibrary.SerializeToJsonString(grantTokenStatus));
                }
                // snippet.end
            // lint: compile-only covered by the C# SDK docs tests
        }
    }
}
