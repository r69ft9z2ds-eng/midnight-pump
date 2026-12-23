using System;
using System.IO;
using System.Threading.Tasks;
using GLTFast;
using UnityEngine;

namespace MidnightPump
{
    public static class ModelLoader
    {
        public static async Task<GameObject> LoadAsync(string fileName, Transform parent)
        {
            string uri = ResolveUri(fileName);
            var gltf = new GltfImport();
            bool loaded = await gltf.Load(uri);
            if (!loaded)
            {
                Debug.LogError("Midnight Pump failed to load " + fileName + " from " + uri);
                return null;
            }

            var root = new GameObject(Path.GetFileNameWithoutExtension(fileName));
            root.transform.SetParent(parent, false);
            bool instantiated = await gltf.InstantiateMainSceneAsync(root.transform);
            if (!instantiated)
            {
                Debug.LogError("Midnight Pump failed to instantiate " + fileName);
                UnityEngine.Object.Destroy(root);
                return null;
            }

            return root;
        }

        public static string ResolveUri(string fileName)
        {
            string streaming = Path.Combine(Application.streamingAssetsPath, "Models", fileName);
#if UNITY_ANDROID && !UNITY_EDITOR
            return streaming;
#else
            string assets = Path.Combine(Application.dataPath, "Models", fileName);
            if (File.Exists(assets))
                return new Uri(assets).AbsoluteUri;
            if (File.Exists(streaming))
                return new Uri(streaming).AbsoluteUri;
            return streaming;
#endif
        }
    }
}
