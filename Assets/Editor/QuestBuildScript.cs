using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MidnightPump.Editor
{
    public static class QuestBuildScript
    {
        const string ApkPath = "Builds/MidnightPump.apk";
        const string AabPath = "Builds/MidnightPump.aab";

        [MenuItem("Tools/Midnight Pump/Build Quest APK")]
        public static void BuildQuestApkMenu()
        {
            BuildQuest(false, true);
        }

        [MenuItem("Tools/Midnight Pump/Build Quest AAB")]
        public static void BuildQuestAabMenu()
        {
            BuildQuest(true, true);
        }

        /// <summary>
        /// Headless entry point for GameCI / Unity batchmode.
        /// Usage: -executeMethod MidnightPump.Editor.QuestBuildScript.BuildQuestApkBatch
        /// Optional: -midnightOutput aab
        /// </summary>
        public static void BuildQuestApkBatch()
        {
            bool aab = HasArg("-midnightOutput", "aab") || HasArg("-buildAppBundle", "true");
            bool ok = BuildQuest(aab, false);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool BuildQuest(bool appBundle, bool interactive)
        {
            try
            {
                MidnightPumpSceneBuilder.BuildCompleteSceneAndPrefabs(false);
                MidnightPumpSceneBuilder.AddSceneToBuildSettings();
                ConfigureQuestPlayer(appBundle);

                Directory.CreateDirectory("Builds");
                string output = appBundle ? AabPath : ApkPath;
                if (File.Exists(output)) File.Delete(output);

                var options = new BuildPlayerOptions
                {
                    scenes = new[] { MidnightPumpSceneBuilder.ScenePath },
                    locationPathName = output,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                bool ok = report.summary.result == BuildResult.Succeeded && File.Exists(output);
                if (ok)
                    Debug.Log("Midnight Pump Quest build succeeded: " + output);
                else
                    Debug.LogError("Midnight Pump Quest build failed: " + report.summary.result);

                if (interactive)
                {
                    EditorUtility.DisplayDialog(
                        "Midnight Pump",
                        ok ? "Wrote " + output : "Build failed. Check the Console.",
                        "OK");
                }
                return ok;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                if (!interactive) return false;
                EditorUtility.DisplayDialog("Midnight Pump", "Build failed: " + ex.Message, "OK");
                return false;
            }
        }

        public static void ConfigureQuestPlayer(bool appBundle)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            EditorUserBuildSettings.buildAppBundle = appBundle;
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;

            PlayerSettings.companyName = "Midnight Pump";
            PlayerSettings.productName = "Midnight Pump";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.midnightpump.game");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.forceSDCardPermission = false;
            PlayerSettings.SetMobileMTRendering(NamedBuildTarget.Android, true);
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;

            TryAssignUrp();
            TryEnableOpenXr();
            AssetDatabase.SaveAssets();
        }

        static void TryAssignUrp()
        {
            var pipelineType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset, Unity.RenderPipelines.Universal.Runtime");
            if (pipelineType == null) return;

            string[] guids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
            UnityEngine.Object pipeline = null;
            if (guids.Length > 0)
                pipeline = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(AssetDatabase.GUIDToAssetPath(guids[0]));

            if (pipeline == null)
            {
                Directory.CreateDirectory("Assets/Settings");
                var rendererType = Type.GetType("UnityEngine.Rendering.Universal.UniversalRendererData, Unity.RenderPipelines.Universal.Runtime");
                ScriptableObject renderer = rendererType != null ? ScriptableObject.CreateInstance(rendererType) : null;
                if (renderer != null)
                    AssetDatabase.CreateAsset(renderer, "Assets/Settings/QuestRenderer.asset");

                pipeline = ScriptableObject.CreateInstance(pipelineType) as UnityEngine.Object;
                if (pipeline != null)
                {
                    AssetDatabase.CreateAsset(pipeline, "Assets/Settings/QuestURP.asset");
                    if (renderer != null)
                    {
                        var so = new SerializedObject(pipeline);
                        var list = so.FindProperty("m_RendererDataList");
                        if (list != null)
                        {
                            list.arraySize = 1;
                            list.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                            so.ApplyModifiedPropertiesWithoutUndo();
                        }
                    }
                }
            }

            if (pipeline == null) return;
            UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = pipeline as UnityEngine.Rendering.RenderPipelineAsset;
            QualitySettings.renderPipeline = pipeline as UnityEngine.Rendering.RenderPipelineAsset;
        }

        static void TryEnableOpenXr()
        {
            try
            {
                Type perTarget = FindType("UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget");
                Type generalSettings = FindType("UnityEngine.XR.Management.XRGeneralSettings");
                Type managerSettings = FindType("UnityEngine.XR.Management.XRManagerSettings");
                Type openXrLoader = FindType("UnityEngine.XR.OpenXR.OpenXRLoader");
                if (perTarget == null || generalSettings == null || managerSettings == null || openXrLoader == null)
                {
                    Debug.LogWarning("OpenXR packages are not loaded yet; Android manifest still marks this as a Quest VR app.");
                    return;
                }

                Directory.CreateDirectory("Assets/XR");
                MethodInfo getOrCreate = perTarget.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name.IndexOf("GetOrCreate", StringComparison.OrdinalIgnoreCase) >= 0);
                object perBuild = null;
                if (getOrCreate != null)
                    perBuild = getOrCreate.Invoke(null, null);

                if (perBuild == null)
                {
                    string[] existing = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget");
                    if (existing.Length > 0)
                        perBuild = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(AssetDatabase.GUIDToAssetPath(existing[0]));
                }

                if (perBuild == null)
                {
                    Debug.LogWarning("Could not create XR Plug-in Management settings automatically. Enable OpenXR and Meta Quest Support in Project Settings after the first editor open.");
                    return;
                }

                MethodInfo settingsFor = perTarget.GetMethod("SettingsForBuildTarget", new[] { typeof(BuildTargetGroup) });
                object androidSettings = settingsFor != null ? settingsFor.Invoke(perBuild, new object[] { BuildTargetGroup.Android }) : null;
                if (androidSettings == null)
                {
                    MethodInfo setDefault = perTarget.GetMethods().FirstOrDefault(m => m.Name.Contains("SetDefaultSettingsForBuildTarget"));
                    var created = ScriptableObject.CreateInstance(generalSettings);
                    AssetDatabase.CreateAsset(created, "Assets/XR/XRGeneralSettingsAndroid.asset");
                    setDefault?.Invoke(perBuild, new object[] { BuildTargetGroup.Android, created });
                    androidSettings = created;
                }

                var manager = ScriptableObject.CreateInstance(managerSettings);
                AssetDatabase.CreateAsset(manager, "Assets/XR/XRManagerSettingsAndroid.asset");
                var loader = ScriptableObject.CreateInstance(openXrLoader);
                AssetDatabase.CreateAsset(loader, "Assets/XR/OpenXRLoader.asset");

                var managerSo = new SerializedObject(manager as UnityEngine.Object);
                var loaders = managerSo.FindProperty("m_Loaders");
                if (loaders != null)
                {
                    loaders.arraySize = 1;
                    loaders.GetArrayElementAtIndex(0).objectReferenceValue = loader;
                    managerSo.ApplyModifiedPropertiesWithoutUndo();
                }

                var generalSo = new SerializedObject(androidSettings as UnityEngine.Object);
                var managerProp = generalSo.FindProperty("m_LoaderManagerInstance");
                if (managerProp != null)
                {
                    managerProp.objectReferenceValue = manager as UnityEngine.Object;
                    generalSo.ApplyModifiedPropertiesWithoutUndo();
                }

                EnableOpenXrFeature("UnityEngine.XR.OpenXR.Features.MetaQuestSupport.MetaQuestFeature");
                EnableOpenXrFeature("UnityEngine.XR.OpenXR.Features.Interactions.OculusTouchControllerProfile");
                EnableOpenXrFeature("UnityEngine.XR.OpenXR.Features.Interactions.MetaQuestTouchPlusControllerProfile");
                EnableOpenXrFeature("UnityEngine.XR.OpenXR.Features.Interactions.MetaQuestTouchProControllerProfile");
                EditorUtility.SetDirty(perBuild as UnityEngine.Object);
                Debug.Log("Midnight Pump enabled OpenXR for Android.");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("OpenXR auto-setup skipped: " + ex.Message);
            }
        }

        static void EnableOpenXrFeature(string typeName)
        {
            Type featureType = FindType(typeName);
            Type settingsType = FindType("UnityEngine.XR.OpenXR.OpenXRSettings");
            if (featureType == null || settingsType == null) return;

            MethodInfo getSettings = settingsType.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m => m.Name == "GetSettingsForBuildTargetGroup");
            object settings = getSettings != null
                ? getSettings.Invoke(null, new object[] { BuildTargetGroup.Android })
                : settingsType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            if (settings == null) return;

            MethodInfo getFeature = settingsType.GetMethods().FirstOrDefault(m => m.Name == "GetFeature" && m.IsGenericMethod == false && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(Type));
            object feature = getFeature != null ? getFeature.Invoke(settings, new object[] { featureType }) : null;
            if (feature == null)
            {
                MethodInfo generic = settingsType.GetMethods().FirstOrDefault(m => m.Name == "GetFeature" && m.IsGenericMethod);
                feature = generic != null ? generic.MakeGenericMethod(featureType).Invoke(settings, null) : null;
            }
            if (feature == null) return;
            var enabled = featureType.GetProperty("enabled") ?? feature.GetType().GetProperty("enabled");
            enabled?.SetValue(feature, true);
            EditorUtility.SetDirty(feature as UnityEngine.Object);
        }

        static Type FindType(string fullName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(fullName);
                if (type != null) return type;
            }
            return null;
        }

        static bool HasArg(string flag, string value)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (!string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) continue;
                if (i + 1 < args.Length && string.Equals(args[i + 1], value, StringComparison.OrdinalIgnoreCase))
                    return true;
                if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }

    [InitializeOnLoad]
    public static class MidnightPumpProjectSetup
    {
        static MidnightPumpProjectSetup()
        {
            EditorApplication.delayCall += RunOnce;
        }

        static void RunOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool("MidnightPump.SetupDone", false)) return;
            SessionState.SetBool("MidnightPump.SetupDone", true);
            try
            {
                QuestBuildScript.ConfigureQuestPlayer(false);
                if (!File.Exists(MidnightPumpSceneBuilder.ScenePath))
                    MidnightPumpSceneBuilder.BuildCompleteSceneAndPrefabs(false);
                else
                    MidnightPumpSceneBuilder.AddSceneToBuildSettings();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Midnight Pump first-open setup: " + ex.Message);
            }
        }
    }
}
