// snippet.using
using PubnubApi;
using PubnubApi.Unity;

// snippet.end

using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PubnubApi.Security.Crypto;
using PubnubApi.Security.Crypto.Cryptors;
using PubnubApi.Unity.DocsSnippets.Support;
using UnityEngine.TestTools;

namespace PubnubApi.Unity.DocsSnippets.Live.Configuration {
    /// <summary>
    /// Live tests of the configuration docs samples (Assets/Snippets/Configuration/ConfigurationSample.cs). The text between a
    /// start marker and its end marker is the published sample. The arrangement is above it and the assertions below it.
    /// The samples here build configurations and clients without a request, so the tests pin the values the configuration
    /// holds afterwards. The static pubnub field is the recording client of the open keyset, assigned in SetUp, for the sample
    /// that reads its user id from a shared client.
    /// </summary>
    public class ConfigurationDocsTests : DocsSnippetTest {
        private static Pubnub pubnub;

        [SetUp]
        public void SetUp() {
            pubnub = DocsClients.Recording(Role.Open);
        }

        [UnityTest]
        public IEnumerator InitConfig() {
            // snippet.init_config
            PNConfiguration pnConfiguration = new PNConfiguration(new UserId("myUniqueUserId"));
            // snippet.end

            // snippet.crypto
            // encrypts using 256-bit AES-CBC cipher (recommended)
            // decrypts data encrypted with the legacy and the 256-bit AES-CBC ciphers
            pnConfiguration.CryptoModule = new CryptoModule(new AesCbcCryptor("enigma"),
                new List<ICryptor> { new LegacyCryptor("enigma") });

            // encrypts with 128-bit cipher key entropy (legacy)
            // decrypts data encrypted with the legacy and the 256-bit AES-CBC ciphers
            pnConfiguration.CryptoModule = new CryptoModule(new LegacyCryptor("enigma"),
                new List<ICryptor> { new AesCbcCryptor("enigma") });
            // snippet.end

            // snippet.new_pubnub
            Pubnub pubnub = PubnubUnityUtils.NewUnityPubnub(pnConfiguration);

            // If you're using Unity Editor setup you can get the Pubnub instance from PNManagerBehaviour
            // For more details, see https://www.pubnub.com/docs/sdks/unity#configure-pubnub
            /*
            [SerializeField] private PNManagerBehaviour pubnubManager;
            Pubnub pubnub = pubnubManager.pubnub;
            */

            // snippet.end

            DocsClients.Track(pubnub);

            // The sample sets no keys, so the test pins the user id and the crypto module only.
            Assert.That(pnConfiguration.UserId.ToString(), Is.EqualTo(Resources.SampleUser),
                "init_config user id is not the documented one");
            Assert.That(pubnub.GetCurrentUserId().ToString(), Is.EqualTo(Resources.SampleUser),
                "new_pubnub client does not carry the documented user id");

            // The final crypto module writes with the legacy cryptor and reads the AES-CBC cryptor too.
            const string marker = "configuration sample";
            var legacyReader = new CryptoModule(new LegacyCryptor("enigma"), new List<ICryptor>());
            var aesWriter = new CryptoModule(new AesCbcCryptor("enigma"), new List<ICryptor>());
            Assert.That(legacyReader.Decrypt(pnConfiguration.CryptoModule.Encrypt(marker)), Is.EqualTo(marker),
                "the crypto module of crypto does not write with the legacy cryptor");
            Assert.That(pnConfiguration.CryptoModule.Decrypt(aesWriter.Encrypt(marker)), Is.EqualTo(marker),
                "the crypto module of crypto cannot read AES-CBC messages");
            yield return null;
        }

        [UnityTest]
        public IEnumerator GetUserId() {
            // snippet.get_user_id
            UserId currentUserId = pubnub.GetCurrentUserId();
            // snippet.end

            // The shared client was built with the recording user id.
            Assert.That(currentUserId.ToString(), Is.EqualTo(Resources.DefaultUser),
                "get_user_id did not return the user id of the client");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ChangeUserId() {
            // snippet.change_user_id
            //Setting the initial UserId
            PNConfiguration pnConfiguration = new PNConfiguration(new UserId("myUniqueUserId"));
            //Changing to a new UserId
            pnConfiguration.UserId = new UserId("myUserId");
            // snippet.end

            Assert.That(pnConfiguration.UserId.ToString(), Is.EqualTo("myUserId"),
                "the user id after the change is not myUserId");
            yield return null;
        }

        [UnityTest]
        public IEnumerator FilterExpression() {
            // snippet.filter_expression
            PNConfiguration pnConfiguration = new PNConfiguration(new UserId("myUniqueUserId"));
            pnConfiguration.FilterExpression = "such=wow";
            // snippet.end

            // snippet.get_filter_expression
            string filterExpression = pnConfiguration.FilterExpression;
            // snippet.end

            Assert.That(filterExpression, Is.EqualTo("such=wow"), "the documented filter expression differs");
            Assert.That(pnConfiguration.FilterExpression, Is.EqualTo("such=wow"),
                "the filter expression of the configuration differs from the documented one");
            yield return null;
        }

        [UnityTest]
        public IEnumerator InitNonSecure() {
            // snippet.init_non_secure
            PNConfiguration pnConfiguration = new PNConfiguration(new UserId("myUniqueUserId"));
            pnConfiguration.PublishKey = "my_pubkey";
            pnConfiguration.SubscribeKey = "my_subkey";
            pnConfiguration.Secure = false;
            Pubnub pubnub = PubnubUnityUtils.NewUnityPubnub(pnConfiguration);
            // snippet.end

            DocsClients.Track(pubnub);
            Assert.That(pnConfiguration.PublishKey == "my_pubkey", Is.True, "init_non_secure publish key differs");
            Assert.That(pnConfiguration.SubscribeKey == "my_subkey", Is.True, "init_non_secure subscribe key differs");
            Assert.That(pnConfiguration.Secure, Is.False, "init_non_secure uses TLS");
            Assert.That(pubnub.GetCurrentUserId().ToString(), Is.EqualTo(Resources.SampleUser),
                "the client of init_non_secure does not carry the documented user id");
            yield return null;
        }

        [UnityTest]
        public IEnumerator InitSecure() {
            // snippet.init_secure
            PNConfiguration pnConfiguration = new PNConfiguration(new UserId("myUniqueUserId"));
            pnConfiguration.PublishKey = "my_pubkey";
            pnConfiguration.SubscribeKey = "my_subkey";
            pnConfiguration.Secure = true;
            Pubnub pubnub = PubnubUnityUtils.NewUnityPubnub(pnConfiguration);
            // snippet.end

            DocsClients.Track(pubnub);
            Assert.That(pnConfiguration.PublishKey == "my_pubkey", Is.True, "init_secure publish key differs");
            Assert.That(pnConfiguration.SubscribeKey == "my_subkey", Is.True, "init_secure subscribe key differs");
            Assert.That(pnConfiguration.Secure, Is.True, "init_secure does not use TLS");
            Assert.That(pubnub.GetCurrentUserId().ToString(), Is.EqualTo(Resources.SampleUser),
                "the client of init_secure does not carry the documented user id");
            yield return null;
        }

        [UnityTest]
        public IEnumerator InitSecretKey() {
            // snippet.init_secret_key
            PNConfiguration pnConfiguration = new PNConfiguration(new UserId("myUniqueUserId"));
            pnConfiguration.PublishKey = "my_pubkey";
            pnConfiguration.SubscribeKey = "my_subkey";
            // WARNING: The SecretKey must ONLY be used in secure, server-side applications. Never include it
            // in a client app (game build, mobile, browser); it grants full admin access to your keyset.
            pnConfiguration.SecretKey = "my_secretkey";
            pnConfiguration.Secure = true;

            Pubnub pubnub = PubnubUnityUtils.NewUnityPubnub(pnConfiguration);
            // snippet.end

            DocsClients.Track(pubnub);
            Assert.That(pnConfiguration.PublishKey == "my_pubkey", Is.True, "init_secret_key publish key differs");
            Assert.That(pnConfiguration.SubscribeKey == "my_subkey", Is.True, "init_secret_key subscribe key differs");
            Assert.That(pnConfiguration.SecretKey == "my_secretkey", Is.True, "init_secret_key secret key differs");
            Assert.That(pnConfiguration.Secure, Is.True, "init_secret_key does not use TLS");
            yield return null;
        }

        [UnityTest]
        public IEnumerator InitReadOnly() {
            // snippet.init_read_only
            PNConfiguration pnConfiguration = new PNConfiguration(new UserId("myUniqueUserId"));
            pnConfiguration.SubscribeKey = "my_subkey";
            Pubnub pubnub = PubnubUnityUtils.NewUnityPubnub(pnConfiguration);
            // snippet.end

            DocsClients.Track(pubnub);
            Assert.That(pnConfiguration.SubscribeKey == "my_subkey", Is.True, "init_read_only subscribe key differs");
            Assert.That(pnConfiguration.PublishKey, Is.Empty, "the read-only config of init_read_only leaves PublishKey empty");
            Assert.That(pubnub.GetCurrentUserId().ToString(), Is.EqualTo(Resources.SampleUser),
                "the client of init_read_only does not carry the documented user id");
            yield return null;
        }

        [UnityTest]
        public IEnumerator WebGlInitOne() {
            PNConfiguration pnConfig = new PNConfiguration(new UserId(Resources.SampleUser)) {
                SubscribeKey = "demo",
                PublishKey = "demo",
                Secure = true
            };

            		    // snippet.web_gl_init_one
            		    var pubnub = new Pubnub(pnConfig, httpTransportService: new UnityWebGLHttpClientService(),
            			    ipnsdkSource: new UnityPNSDKSource());
            		    // snippet.end

            // The client is built with the WebGL transport and sends no request, so the test checks the user id.
            DocsClients.Track(pubnub);
            Assert.That(pubnub.GetCurrentUserId().ToString(), Is.EqualTo(Resources.SampleUser),
                "web_gl_init_one client does not carry the documented user id");
            yield return null;
        }

        [UnityTest]
        public IEnumerator WebGlInitTwo() {
            PNConfiguration pnConfig = new PNConfiguration(new UserId(Resources.SampleUser)) {
                SubscribeKey = "demo",
                PublishKey = "demo",
                Secure = true
            };

            		    // snippet.web_gl_init_two
            		    var pubnub = PubnubUnityUtils.NewUnityPubnub(pnConfig, webGLBuildMode: true);
            		    // snippet.end

            // The client is built with the WebGL transport and sends no request, so the test checks the user id.
            DocsClients.Track(pubnub);
            Assert.That(pubnub.GetCurrentUserId().ToString(), Is.EqualTo(Resources.SampleUser),
                "web_gl_init_two client does not carry the documented user id");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Http2Yahh() {
            // The sample sits inside #if false in the published file, because it needs YetAnotherHttpHandler, which the Unity
            // project does not reference. The region is not compiled, so the test checks that the handler is still absent.
#if false
                // snippet.http2_yahh
                var config = new PNConfiguration(new UserId("h2-user"))
                {
            	    PublishKey = "your-key-here",
            	    SubscribeKey = "your-key-here",
            	    //HTTP/2 supporting origin, default one only supports HTTP/1.1
            	    Origin = "h2.pubnubapi.com",
            	    //Have to be true (and are by default)
            	    Secure = true,
            	    EnableHttp2 = true
                };
                //The YAHH handler
                var handler = new YetAnotherHttpHandler();
                //Creating a HttpClientService instance
                var customTransport = new HttpClientService(handler, true);
                //Creating a Pubnub instance with the custom transport layer
                var pubnub = PubnubUnityUtils.NewUnityPubnub(config, customIHttpClientService: customTransport);
                // snippet.end
            // lint: no-request the region is compiled out by #if false, so it never runs
#endif

            // A handler of that name in a loaded assembly would let the region compile, so the test fails then and asks for the
            // region to run.
            var handlerLoaded = false;
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies()) {
                if (assembly.GetType("YetAnotherHttpHandler") != null) {
                    handlerLoaded = true;
                }
            }

            Assert.That(handlerLoaded, Is.False,
                "YetAnotherHttpHandler is loaded, so the http2_yahh region can be compiled and run");
            yield return null;
        }
    }
}
