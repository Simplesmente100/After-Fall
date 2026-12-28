using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
#if AFTERFALL_URP
using UnityEngine.Rendering.Universal;
#endif

namespace Afterfall.Editor
{
    /// <summary>
    /// Automates Unity 6 LTS + URP + Android configuration for AFTERFALL.
    /// Menu: Afterfall > 1. Configure Project & URP for Android
    /// </summary>
    public static class AfterfallProjectSetup
    {
        private const string SettingsFolder = "Assets/_Project/Settings";
        private const string RendererAssetPath = SettingsFolder + "/Afterfall_URP_Renderer.asset";
        private const string PipelineAssetPath = SettingsFolder + "/Afterfall_URP_Pipeline.asset";

        [MenuItem("Afterfall/1. Configure Project & URP for Android", priority = 10)]
        public static void ConfigureProjectForAndroid()
        {
            EnsureFolder(SettingsFolder);

            // Application & Orientation (Landscape per GDD Section 1)
            PlayerSettings.companyName = "AfterfallStudio";
            PlayerSettings.productName = "AFTERFALL";
            PlayerSettings.bundleVersion = "0.1.0-prototype";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.afterfall.survival");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            // Android IL2CPP + ARM64 + API 24+
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            // Local test servers use plain HTTP; release builds still require HTTPS.
            PlayerSettings.insecureHttpOption = InsecureHttpOption.DevelopmentOnly;
            EditorUserBuildSettings.buildAppBundle = false;

            // Graphics & URP Mobile setup
            ConfigureUrpPipeline();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Afterfall] Project & URP configured for Android (Landscape, IL2CPP, ARM64, API 24+).");
            if (!Application.isBatchMode) EditorUtility.DisplayDialog(
                "AFTERFALL — Configuração Concluída",
                "Projeto configurado para Unity 6 LTS + URP + Android (Landscape, IL2CPP, ARM64, API 24+).\n\n" +
                "Próximo passo: execute 'Afterfall > 2. Generate Playable Prototype Scene & Assets'.",
                "OK");
        }

        private static void ConfigureUrpPipeline()
        {
#if AFTERFALL_URP
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererAssetPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererAssetPath);
            }

            var pipelineAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineAssetPath);
            if (pipelineAsset == null)
            {
                pipelineAsset = UniversalRenderPipelineAsset.Create(rendererData);
                pipelineAsset.renderScale = 0.9f;
                pipelineAsset.shadowDistance = 40f;
                pipelineAsset.msaaSampleCount = 2;
                pipelineAsset.supportsHDR = false;
                AssetDatabase.CreateAsset(pipelineAsset, PipelineAssetPath);
            }

            GraphicsSettings.defaultRenderPipeline = pipelineAsset;
            QualitySettings.renderPipeline = pipelineAsset;
            Debug.Log("[Afterfall] URP Mobile Pipeline asset created and assigned.");
#else
            Debug.LogWarning("[Afterfall] URP package define AFTERFALL_URP not active yet. Wait for Package Manager to finish importing URP and re-run.");
#endif
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            string name = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
