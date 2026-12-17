using System.Reflection;
using System.Threading.Tasks;

namespace PubnubApi.Unity.DocsSnippets.Support {
    /// <summary>
    /// Puts a whole-file MonoBehaviour sample on a GameObject of its own for one test. The GameObject and the config asset are
    /// destroyed after the test. WithKeys adds a PNManagerBehaviour that holds a keyset, the way the sample's inspector would,
    /// and AddSample sets the sample's pubnubManager field to it. The sample's Start runs on the next frame, so the test sets
    /// any other serialized field right after AddSample.
    /// </summary>
    public sealed class SampleHost {
        private PNConfigAsset asset;

        private SampleHost(UnityEngine.GameObject host) {
            Host = host;
        }

        /// <summary>The GameObject that holds the sample and the manager.</summary>
        public UnityEngine.GameObject Host { get; }

        /// <summary>The manager that WithKeys added, or null for a host without one.</summary>
        public PNManagerBehaviour Manager { get; private set; }

        /// <summary>Creates a GameObject with the given name, destroyed after the test.</summary>
        public static SampleHost Create(string objectName) {
            var sampleHost = new SampleHost(new UnityEngine.GameObject(objectName));
            Cleanup.AfterTest("destroy the " + objectName + " objects", () => {
                UnityEngine.Object.Destroy(sampleHost.Host);
                if (sampleHost.asset != null) {
                    UnityEngine.Object.Destroy(sampleHost.asset);
                }

                return Task.CompletedTask;
            });
            return sampleHost;
        }

        /// <summary>
        /// Adds a PNManagerBehaviour that holds the keys of the role, and initializes it under the name. The client of the
        /// manager is tracked, so the teardown destroys it. The keys go through a config asset, as in the editor.
        /// </summary>
        public SampleHost WithKeys(Role role, string managerName) {
            var keys = Env.KeysOf(role);
            asset = UnityEngine.ScriptableObject.CreateInstance<PNConfigAsset>();
            asset.PublishKey = keys.PublishKey;
            asset.SubscribeKey = keys.SubscribeKey;
            Manager = Host.AddComponent<PNManagerBehaviour>();
            Manager.pnConfiguration = asset;
            DocsClients.Track(Manager.Initialize(managerName));
            return this;
        }

        /// <summary>
        /// Adds the sample component. When WithKeys ran, the sample's pubnubManager field is set to the manager, as the
        /// inspector would set it.
        /// </summary>
        public T AddSample<T>() where T : UnityEngine.MonoBehaviour {
            var sample = Host.AddComponent<T>();
            if (Manager != null) {
                SetSerializedField(sample, "pubnubManager", Manager);
            }

            return sample;
        }

        /// <summary>Sets a private or serialized field of a component, the way the sample's inspector would.</summary>
        public static void SetSerializedField(object target, string name, object value) {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field == null) {
                throw new System.InvalidOperationException("the sample has no field named " + name);
            }

            field.SetValue(target, value);
        }
    }
}
