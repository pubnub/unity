// snippet.using
using PubnubApi;
using PubnubApi.Unity;

// snippet.end

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Debug = UnityEngine.Debug;

namespace PubnubApi.Unity.DocsSnippets.Live.AccessManager {
    /// <summary>
    /// The DataSync token docs samples (AccessManager/AccessManagerSample.cs). The DataSync keyset needs a token for its
    /// DataSync objects, and its grants need the secret key of the DataSync keyset. The C# SDK docs tests run these samples
    /// against the live service, so the samples are compiled only here.
    /// </summary>
    public class AccessManagerDataSyncDocsTests {
        private async Task GrantTokenDatasync(Pubnub pubnub) {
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
            // lint: compile-only covered by the C# SDK docs tests
        }

        private async Task GrantTokenDatasyncProjection(Pubnub pubnub) {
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
            // lint: compile-only covered by the C# SDK docs tests
        }
    }
}
