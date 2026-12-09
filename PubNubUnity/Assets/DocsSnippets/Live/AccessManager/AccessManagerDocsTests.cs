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

namespace PubnubApi.Unity.DocsSnippets.Live.AccessManager {
    /// <summary>
    /// Live tests of the Access Manager token docs samples (Assets/Snippets/AccessManager/AccessManagerSample.cs). The text
    /// between a start marker and its end marker is the published sample. The arrangement is above it and the assertions
    /// below it. The static pubnub field is the server client of the Access Manager keyset, which holds the secret key that
    /// grants and revokes need. Every token a test grants is revoked, by the sample's own call or by the test's cleanup.
    /// </summary>
    public class AccessManagerDocsTests : DocsSnippetTest {
        private static readonly TimeSpan RecordTimeout = TimeSpan.FromSeconds(15);

        /// <summary>The channel that the tests grant for themselves. The samples name their own channels.</summary>
        private const string GrantedChannel = "docs-snippets-granted";

        private static Pubnub pubnub;

        [SetUp]
        public void SetUp() {
            pubnub = AccessManagerSupport.Server(Role.Pam);
        }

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

        [UnityTest]
        public IEnumerator RevokeToken() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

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

                // Pinned: the sample's token was never issued, so the service refuses the revoke. The status is an error and the
                // console prints the status, not the success line.
                var revokeCall = await recorder
                    .WaitFor(PNOperationType.PNAccessManagerRevokeToken, RecordTimeout, mark);
                Assert.That(revokeTokenStatus.Error, Is.True, "revoke_token of a token that was never issued did not fail");
                Assert.That(revokeCall.StatusCode, Is.EqualTo(400), "revoke_token of a token that was never issued was not 400");
                Assert.That(revokeTokenStatus.Category, Is.EqualTo(PNStatusCategory.PNUnknownCategory),
                    "revoke_token of a token that was never issued has another category");
                Assert.That(Log.Contains("Revoke token success"), Is.False,
                    "revoke_token logged the success line for a token that was never issued");

                // The live copy: grant a token with the server client and revoke it with the same call.
                var granted = await Retry.Transient(
                    () => pubnub.GrantToken()
                        .TTL(1)
                        .AuthorizedUuid(Resources.DefaultUser)
                        .Resources(new PNTokenResources {
                            Channels = new Dictionary<string, PNTokenAuthValues> {
                                { GrantedChannel, new PNTokenAuthValues { Read = true } },
                            },
                        })
                        .ExecuteAsync(),
                    "grant the token to revoke");
                Assertions.NoError(granted.Status, "grant the token to revoke");
                var liveToken = granted.Result?.Token;
                AccessManagerSupport.RevokeAfter(pubnub, "revoke the token of the revoke sample", liveToken);
                var liveRevoke = await pubnub
                    .RevokeToken()
                    .Token(liveToken ?? string.Empty)
                    .ExecuteAsync();
                Assertions.NoError(liveRevoke.Status, "revoke the granted token");
                Assert.That(liveRevoke.Result, Is.Not.Null, "the revoke of the granted token returned no result");
            }
        }

        [UnityTest]
        public IEnumerator SetToken() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // The client has no secret key. A request signed with the secret key bypasses Access Manager, so the token is
                // only checked on a client like this one, and the shared field is reassigned to it.
                pubnub = DocsClients.Recording(Role.Pam);
                var recorder = DocsClients.RecorderOf(pubnub);

                // snippet.set_token
                pubnub.SetAuthToken(
                    "p0thisAkFl043rhDdHRsCkNyZXisRGNoYW6hanNlY3JldAFDZ3Jwsample3KgQ3NwY6BDcGF0pERjaGFuoENnctokenVzcqBDc3BjoERtZXRhoENzaWdYIGOAeTyWGJI");

                // snippet.end

                // Pinned: the token was never issued, so the service refuses the publish that sends it.
                var mark = recorder.Mark();
                var publish = await pubnub.Publish()
                    .Channel(Resources.MyChannel)
                    .Message("refused")
                    .ExecuteAsync();
                var publishCall = await recorder
                    .WaitFor(PNOperationType.PNPublishOperation, RecordTimeout, mark);
                Assert.That(publish.Status.Error, Is.True, "a publish with the never issued token was not refused");
                Assert.That(publishCall.StatusCode, Is.EqualTo(403), "a publish with the never issued token was not 403");
                Assert.That(publish.Status.Category, Is.EqualTo(PNStatusCategory.PNAccessDeniedCategory),
                    "a publish with the never issued token has another category");

                // The live copy: a token granted for the channel by the server client, set on the client without the secret key.
                // The publish then succeeds, and the token is revoked by the cleanup.
                var server = AccessManagerSupport.Server(Role.Pam);
                var granted = await Retry.Transient(
                    () => server.GrantToken()
                        .TTL(1)
                        .AuthorizedUuid(Resources.DefaultUser)
                        .Resources(new PNTokenResources {
                            Channels = new Dictionary<string, PNTokenAuthValues> {
                                { Resources.MyChannel, new PNTokenAuthValues { Read = true, Write = true } },
                            },
                        })
                        .ExecuteAsync(),
                    "grant the token to publish with");
                Assertions.NoError(granted.Status, "grant the token to publish with");
                var liveToken = granted.Result?.Token;
                AccessManagerSupport.RevokeAfter(server, "revoke the token of the set token copy", liveToken);
                pubnub.SetAuthToken(liveToken ?? string.Empty);
                var accepted = await pubnub.Publish()
                    .Channel(Resources.MyChannel)
                    .Message("accepted")
                    .ExecuteAsync();
                Assertions.NoError(accepted.Status, "publish with the granted token");
                Assertions.Timetoken(accepted.Result.Timetoken, "publish with the granted token");
            }
        }

        [UnityTest]
        public IEnumerator ParseTokenUsage() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // snippet.parse_token_usage
                var parsedTokenContent =
                    pubnub.ParseToken(
                        "p0thisAkFl043rhDdHRsCkNyZXisRGNoYW6hanNlY3JldAFDZ3Jwsample3KgQ3NwY6BDcGF0pERjaGFuoENnctokenVzcqBDc3BjoERtZXRhoENzaWdYIGOAeTyWGJI");
                var parsedTokenJson = pubnub.JsonPluggableLibrary.SerializeToJsonString(parsedTokenContent);
                // snippet.end

                // Pinned: the token was never issued and does not decode, so ParseToken returns null and the sample prints null.
                Assert.That(parsedTokenContent, Is.Null, "parse_token_usage of the fixed token did not return null");
                Assert.That(parsedTokenJson, Is.EqualTo("null"), "parse_token_usage did not print null for the fixed token");

                // The documented result of ParseToken. It is not compiled, the live copy below checks the same fields.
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
#endif

                // The live copy: a token granted with the server client, parsed the same way. Its fields are the ones the result
                // above describes.
                var granted = await Retry.Transient(
                    () => pubnub.GrantToken()
                        .TTL(1)
                        .AuthorizedUuid("my-authorized-uuid")
                        .Resources(new PNTokenResources {
                            Channels = new Dictionary<string, PNTokenAuthValues> {
                                { GrantedChannel, new PNTokenAuthValues { Read = true, Write = true } },
                            },
                        })
                        .ExecuteAsync(),
                    "grant the token to parse");
                Assertions.NoError(granted.Status, "grant the token to parse");
                var liveToken = granted.Result?.Token;
                AccessManagerSupport.RevokeAfter(pubnub, "revoke the token to parse", liveToken);
                var live = pubnub.ParseToken(liveToken ?? string.Empty);
                Assert.That(live, Is.Not.Null, "the granted token does not parse");
                Assert.That(live.Version, Is.EqualTo(2), "the granted token has another version");
                Assert.That(live.TTL, Is.EqualTo(1), "the granted token has another TTL");
                Assert.That(live.AuthorizedUuid, Is.EqualTo("my-authorized-uuid"), "the granted token has another authorized uuid");
                Assert.That(live.Resources.Channels.TryGetValue(GrantedChannel, out var channel) && channel.Read && channel.Write,
                    Is.True, "the granted token does not carry the channel permissions");
            }
        }

        [UnityTest]
        public IEnumerator ParseTokenCategories() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                // Pinned: the fixed token does not decode, so ParseToken returns null, and the sample reads Categories on that
                // null without a check. The sample throws NullReferenceException.
                Assert.Throws<NullReferenceException>(() => {
                    // snippet.parse_token_categories
                    PNTokenContent parsedTokenContent =
                        pubnub.ParseToken(
                            "p0thisAkFl043rhDdHRsCkNyZXisRGNoYW6hanNlY3JldAFDZ3Jwsample3KgQ3NwY6BDcGF0pERjaGFuoENnctokenVzcqBDc3BjoERtZXRhoENzaWdYIGOAeTyWGJI");

                    // category permissions are decoded from the "cat" section of the token
                    bool canListChannelMetadata = parsedTokenContent.Categories.Channels.Get;
                    bool canListUuidMetadata = parsedTokenContent.Categories.Uuids.Get;
                    Debug.Log($"Channels get: {canListChannelMetadata}, uuids get: {canListUuidMetadata}");
                    // snippet.end
                });

                // The live copy: a token granted with category permissions, parsed and read the same way.
                var granted = await Retry.Transient(
                    () => pubnub.GrantToken()
                        .TTL(1)
                        .AuthorizedUuid("my-authorized-uuid")
                        .Categories(new PNTokenCategories {
                            Channels = new PNTokenCategoryPermissions { Get = true },
                            Uuids = new PNTokenCategoryPermissions { Get = true },
                        })
                        .ExecuteAsync(),
                    "grant the token with categories");
                Assertions.NoError(granted.Status, "grant the token with categories");
                var liveToken = granted.Result?.Token;
                AccessManagerSupport.RevokeAfter(pubnub, "revoke the token with categories", liveToken);
                var parsed = pubnub.ParseToken(liveToken ?? string.Empty);
                Assert.That(parsed, Is.Not.Null, "the token with categories does not parse");
                Assert.That(parsed.Categories.Channels.Get, Is.True, "the token does not allow listing all channel metadata");
                Assert.That(parsed.Categories.Uuids.Get, Is.True, "the token does not allow listing all uuid metadata");
            }
        }

        [UnityTest]
        public IEnumerator GrantTokenComplex() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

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

                var token = AccessManagerSupport.TokenOfLoggedJson(Log);
                AccessManagerSupport.RevokeAfter(pubnub, "revoke the complex grant token", token);
                var grantCall = await recorder
                    .WaitFor(PNOperationType.PNAccessManagerGrantToken, RecordTimeout, mark);
                Assertions.RecordedOk(grantCall, "grant_token_complex grant");
                Assert.That(string.IsNullOrEmpty(token), Is.False, "grant_token_complex logged no token");
            }
        }

        [UnityTest]
        public IEnumerator GrantTokenRegex() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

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

                var token = AccessManagerSupport.TokenOfLoggedJson(Log);
                AccessManagerSupport.RevokeAfter(pubnub, "revoke the regex grant token", token);
                var grantCall = await recorder
                    .WaitFor(PNOperationType.PNAccessManagerGrantToken, RecordTimeout, mark);
                Assertions.RecordedOk(grantCall, "grant_token_regex grant");
                Assert.That(string.IsNullOrEmpty(token), Is.False, "grant_token_regex logged no token");
            }
        }

        [UnityTest]
        public IEnumerator GrantTokenComplexWithRegex() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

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

                var token = AccessManagerSupport.TokenOfLoggedJson(Log);
                AccessManagerSupport.RevokeAfter(pubnub, "revoke the complex regex grant token", token);
                var grantCall = await recorder
                    .WaitFor(PNOperationType.PNAccessManagerGrantToken, RecordTimeout, mark);
                Assertions.RecordedOk(grantCall, "grant_token_complex_with_regex grant");
                Assert.That(string.IsNullOrEmpty(token), Is.False, "grant_token_complex_with_regex logged no token");
            }
        }

        [UnityTest]
        public IEnumerator GrantTokenCategories() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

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

                var token = AccessManagerSupport.TokenOfLoggedJson(Log);
                AccessManagerSupport.RevokeAfter(pubnub, "revoke the categories grant token", token);
                var grantCall = await recorder
                    .WaitFor(PNOperationType.PNAccessManagerGrantToken, RecordTimeout, mark);
                Assertions.RecordedOk(grantCall, "grant_token_categories grant");
                Assert.That(string.IsNullOrEmpty(token), Is.False, "grant_token_categories logged no token");
            }
        }

        [UnityTest]
        public IEnumerator BasicUsageOld() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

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

                var token = AccessManagerSupport.TokenOfLoggedJson(Log);
                AccessManagerSupport.RevokeAfter(pubnub, "revoke the old basic usage token", token);
                var grantCall = await recorder
                    .WaitFor(PNOperationType.PNAccessManagerGrantToken, RecordTimeout, mark);
                Assertions.RecordedOk(grantCall, "basic_usage_old grant");
                Assert.That(string.IsNullOrEmpty(token), Is.False, "basic_usage_old logged no token");
            }
        }

        [UnityTest]
        public IEnumerator GrantTokenComplexOld() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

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

                var token = AccessManagerSupport.TokenOfLoggedJson(Log);
                AccessManagerSupport.RevokeAfter(pubnub, "revoke the old complex grant token", token);
                var grantCall = await recorder
                    .WaitFor(PNOperationType.PNAccessManagerGrantToken, RecordTimeout, mark);
                Assertions.RecordedOk(grantCall, "grant_token_complex_old grant");
                Assert.That(string.IsNullOrEmpty(token), Is.False, "grant_token_complex_old logged no token");
            }
        }

        [UnityTest]
        public IEnumerator GrantTokenOldRegex() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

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

                var token = AccessManagerSupport.TokenOfLoggedJson(Log);
                AccessManagerSupport.RevokeAfter(pubnub, "revoke the old regex grant token", token);
                var grantCall = await recorder
                    .WaitFor(PNOperationType.PNAccessManagerGrantToken, RecordTimeout, mark);
                Assertions.RecordedOk(grantCall, "grant_token_old_regex grant");
                Assert.That(string.IsNullOrEmpty(token), Is.False, "grant_token_old_regex logged no token");
            }
        }

        [UnityTest]
        public IEnumerator GrantTokenComplexOldWithRegex() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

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

                var token = AccessManagerSupport.TokenOfLoggedJson(Log);
                AccessManagerSupport.RevokeAfter(pubnub, "revoke the old complex regex grant token", token);
                var grantCall = await recorder
                    .WaitFor(PNOperationType.PNAccessManagerGrantToken, RecordTimeout, mark);
                Assertions.RecordedOk(grantCall, "grant_token_complex_old_with_regex grant");
                Assert.That(string.IsNullOrEmpty(token), Is.False, "grant_token_complex_old_with_regex logged no token");
            }
        }
    }
}
