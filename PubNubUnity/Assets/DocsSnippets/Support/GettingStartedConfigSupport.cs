using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Helpers of the getting started and configuration docs tests. A whole-file sample reads its keys from a PNConfigAsset
    /// field, so the tests hold the live open keys in an asset, the way the inspector would. The asset is destroyed after
    /// the test, and it leaves the user id unset unless the test sets it, so a sample that needs one shows that.
    /// </summary>
    public static class GettingStartedConfigSupport {
        /// <summary>Creates a config asset that holds the publish and subscribe keys of the role. Destroyed after the test.</summary>
        public static PNConfigAsset ConfigAssetWithKeys(Role role) {
            var keys = Env.KeysOf(role);
            var asset = UnityEngine.ScriptableObject.CreateInstance<PNConfigAsset>();
            asset.PublishKey = keys.PublishKey;
            asset.SubscribeKey = keys.SubscribeKey;
            Cleanup.AfterTest("destroy the config asset", () => {
                UnityEngine.Object.Destroy(asset);
                return Task.CompletedTask;
            });
            return asset;
        }
    }
}
