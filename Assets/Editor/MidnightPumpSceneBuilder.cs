using System.IO;
using MidnightPump;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MidnightPump.Editor
{
    public static class MidnightPumpSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/MidnightPump.unity";
        public const string PrefabFolder = "Assets/Prefabs";

        [MenuItem("Tools/Midnight Pump/Build Complete Scene & Prefabs")]
        public static void BuildCompleteSceneAndPrefabs()
        {
            BuildCompleteSceneAndPrefabs(true);
        }

        public static void BuildCompleteSceneAndPrefabs(bool interactive)
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory(PrefabFolder);
            Directory.CreateDirectory("Assets/Models");

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            ImportModel("Assets/Models/gas_station.glb");
            ImportModel("Assets/Models/gorilla_rig.glb");
            ImportModel("Assets/Models/handgun.glb");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("Midnight Pump");
            var bootstrap = root.AddComponent<MidnightPumpBootstrap>();
            bootstrap.BuildOnStart = true;

            GameObject station = InstantiateModel("Assets/Models/gas_station.glb", "GasStation");
            GameObject gorilla = InstantiateModel("Assets/Models/gorilla_rig.glb", "GorillaTemplate");
            GameObject gun = InstantiateModel("Assets/Models/handgun.glb", "Handgun");

            if (station != null)
            {
                station.transform.SetParent(root.transform, true);
                foreach (var filter in station.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter.sharedMesh == null || filter.GetComponent<Collider>() != null) continue;
                    var collider = filter.gameObject.AddComponent<MeshCollider>();
                    collider.sharedMesh = filter.sharedMesh;
                }
            }

            if (gorilla != null)
            {
                gorilla.transform.SetParent(root.transform, true);
                gorilla.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(gorilla, PrefabFolder + "/GorillaTemplate.prefab");
            }

            if (gun != null)
            {
                gun.transform.SetParent(root.transform, true);
                PrefabUtility.SaveAsPrefabAsset(gun, PrefabFolder + "/Handgun.prefab");
            }

            if (station != null)
                PrefabUtility.SaveAsPrefabAsset(station, PrefabFolder + "/GasStation.prefab");

            var session = new GameObject("Game Session");
            session.transform.SetParent(root.transform, false);
            session.AddComponent<GameSession>();

            RenderSettings.ambientLight = new Color(0.08f, 0.09f, 0.12f);
            var lightGo = new GameObject("Moon");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.35f;
            light.color = new Color(0.35f, 0.42f, 0.62f);
            lightGo.transform.rotation = Quaternion.Euler(38f, -30f, 0f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (interactive)
                EditorUtility.DisplayDialog("Midnight Pump", "Built " + ScenePath + " and counter prefabs.", "OK");
            else
                Debug.Log("Midnight Pump scene built at " + ScenePath);
        }

        public static void AddSceneToBuildSettings()
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == ScenePath)
                {
                    scenes[i] = new EditorBuildSettingsScene(ScenePath, true);
                    found = true;
                }
            }
            if (!found)
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void ImportModel(string path)
        {
            if (!File.Exists(path))
            {
                Debug.LogError("Missing model " + path);
                return;
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        }

        static GameObject InstantiateModel(string path, string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                Debug.LogError("Could not import " + path + ". Confirm com.unity.cloud.gltfast is installed.");
                return null;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            if (instance == null) instance = Object.Instantiate(asset);
            instance.name = name;
            return instance;
        }
    }
}
