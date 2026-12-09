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
    /// Live tests of the DataSync token docs samples (Assets/Snippets/AccessManager/AccessManagerSample.cs). The DataSync keyset
    /// needs a token for its DataSync objects, and its grants need the secret key of the DataSync keyset. The sample prints the
    /// token, and the test revokes it.
    /// </summary>
    public class AccessManagerDataSyncDocsTests : DocsSnippetTest {
        private static readonly TimeSpan RecordTimeout = TimeSpan.FromSeconds(15);

        private static Pubnub pubnub;

        [SetUp]
        public void SetUp() {
            pubnub = AccessManagerSupport.Server(Role.DataSync);
        }

        [UnityTest]
        public IEnumerator GrantTokenDatasync() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.grant_token_datasync
                try
                {
                    PNResult<PNAccessManagerTokenResult> grantResponse = await pubnub.GrantToken()
                        .TTL(15)
                        .AuthorizedUuid("user-alice")
                        .Resources(new PNTokenResources
                        {
                            DataSync = new PNDataSyncTokenScopes
                            {
                                Entities = new Dictionary<string, PNTokenAuthValues>
                                {
                                    { "product-sneaker-42", new PNTokenAuthValues { Get = true } },
                                },
                            },
                        })
                        .Patterns(new PNTokenPatterns
                        {
                            DataSync = new PNDataSyncTokenScopes
                            {
                                Entities = new Dictionary<string, PNTokenAuthValues>
                                {
                                    { "product-.*", new PNTokenAuthValues { Get = true } },
                                },
                            },
                        })
                        .ExecuteAsync();

                    Debug.Log(grantResponse.Result.Token);
                }
                catch (Exception ex)
                {
                    Debug.Log($"Request can't be executed due to error: {ex.Message}");
                }
                // snippet.end

                var token = AccessManagerSupport.LastPlainLine(Log);
                AccessManagerSupport.RevokeAfter(pubnub, "revoke the DataSync token", token);
                var grantCall = await recorder
                    .WaitFor(PNOperationType.PNAccessManagerGrantToken, RecordTimeout, mark);
                Assertions.RecordedOk(grantCall, "grant_token_datasync grant");
                Assert.That(Log.Contains("Request can't be executed"), Is.False,
                    "grant_token_datasync logged the error line of a grant that the service refused");
                Assert.That(string.IsNullOrEmpty(token), Is.False, "grant_token_datasync printed no token");
            }
        }

        [UnityTest]
        public IEnumerator GrantTokenDatasyncProjection() {
            yield return RunAsync().AsCoroutine();

            async Task RunAsync() {
                var recorder = DocsClients.RecorderOf(pubnub);
                var mark = recorder.Mark();

                // snippet.grant_token_datasync_projection
                try
                {
                    PNResult<PNAccessManagerTokenResult> grantResponse = await pubnub.GrantToken()
                        .TTL(15)
                        .AuthorizedUuid("user-alice")
                        .Resources(new PNTokenResources
                        {
                            DataSync = new PNDataSyncTokenScopes
                            {
                                Entities = new Dictionary<string, PNTokenAuthValues>
                                {
                                    { "product-sneaker-42", new PNTokenAuthValues { Get = true } },
                                },
                            },
                        })
                        .Patterns(new PNTokenPatterns
                        {
                            DataSync = new PNDataSyncTokenScopes
                            {
                                Entities = new Dictionary<string, PNTokenAuthValues>
                                {
                                    { "product-.*", new PNTokenAuthValues { Get = true } },
                                },
                            },
                        })
                        .DataSyncProjections(new PNDataSyncProjections
                        {
                            Resources = new PNDataSyncProjectionScope
                            {
                                Entities = new Dictionary<string, string>
                                {
                                    { "product-sneaker-42", "public" },
                                },
                            },
                        })
                        .ExecuteAsync();

                    Debug.Log(grantResponse.Result.Token);
                }
                catch (Exception ex)
                {
                    Debug.Log($"Request can't be executed due to error: {ex.Message}");
                }
                // snippet.end

                var token = AccessManagerSupport.LastPlainLine(Log);
                AccessManagerSupport.RevokeAfter(pubnub, "revoke the DataSync projection token", token);
                var grantCall = await recorder
                    .WaitFor(PNOperationType.PNAccessManagerGrantToken, RecordTimeout, mark);
                Assertions.RecordedOk(grantCall, "grant_token_datasync_projection grant");
                Assert.That(Log.Contains("Request can't be executed"), Is.False,
                    "grant_token_datasync_projection logged the error line of a grant that the service refused");
                Assert.That(string.IsNullOrEmpty(token), Is.False, "grant_token_datasync_projection printed no token");
            }
        }
    }
}
