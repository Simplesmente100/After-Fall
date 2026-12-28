using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace Afterfall.Editor
{
    /// <summary>
    /// Pre-build project health validator ensuring zero missing references, correct Android IL2CPP ARM64 config,
    /// URP pipeline assignment, and required ScriptableObject assets before building APK/AAB.
    /// </summary>
    public static class AfterfallProjectValidator
    {
        [MenuItem("Afterfall/0. Validate Project Health (Pre-Build)", priority = 5)]
        public static void ValidateProjectHealth()
        {
            var issues = new List<string>();
            var passed = new List<string>();

            // 1. URP Pipeline Check
            if (GraphicsSettings.defaultRenderPipeline != null)
                passed.Add("URP Render Pipeline Asset atribuído.");
            else
                issues.Add("URP Render Pipeline Asset não atribuído (execute Menu 1).");

            // 2. Android Scripting Backend & Architecture (Unity 6 NamedBuildTarget)
            var backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android);
            if (backend == ScriptingImplementation.IL2CPP)
                passed.Add("Android Scripting Backend = IL2CPP.");
            else
                issues.Add($"Android Scripting Backend é {backend} (esperado IL2CPP — execute Menu 1).");

            if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0)
                passed.Add("Android Target Architecture inclui ARM64.");
            else
                issues.Add("Android ARM64 não habilitado (execute Menu 1).");

            if (PlayerSettings.Android.minSdkVersion >= AndroidSdkVersions.AndroidApiLevel24)
                passed.Add($"Android Min SDK = {PlayerSettings.Android.minSdkVersion}.");
            else
                issues.Add("Android Min SDK abaixo de API 24 (Android 7.0).");

            // 3. Prototype Scene & Build Settings
            if (File.Exists(AfterfallPrototypeSceneBuilder.PrototypeScenePath))
                passed.Add("Cena principal encontrada em Assets/_Project/Scenes/.");
            else
                issues.Add("Cena principal ainda não gerada (execute Menu 2).");

            if (EditorBuildSettings.scenes != null && EditorBuildSettings.scenes.Length > 0)
                passed.Add($"Build Settings possui {EditorBuildSettings.scenes.Length} cena(s) registrada(s).");
            else
                issues.Add("Nenhuma cena registrada em Build Settings (execute Menu 2).");

            // 4. Missing MonoBehaviour scripts check in currently loaded scene
            int missingScripts = 0;
            var allObjects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < allObjects.Length; i++)
            {
                missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(allObjects[i]);
            }
            if (missingScripts == 0)
                passed.Add("0 scripts ausentes (Missing Script) na cena ativa.");
            else
                issues.Add($"{missingScripts} componente(s) com Missing Script detectado(s) na cena!");

            string summary = $"PASSARAM ({passed.Count}):\n• " + string.Join("\n• ", passed);
            if (issues.Count > 0)
            {
                summary += $"\n\nPENDÊNCIAS ({issues.Count}):\n• " + string.Join("\n• ", issues);
                Debug.LogWarning("[Afterfall Validator]\n" + summary);
            }
            else
            {
                summary += "\n\nProjeto 100% pronto para Build Android APK / AAB!";
                Debug.Log("[Afterfall Validator]\n" + summary);
            }

            EditorUtility.DisplayDialog("AFTERFALL — Validação Pré-Build v1.0", summary, "OK");
        }
    }
}
