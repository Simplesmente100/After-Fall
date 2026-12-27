using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Afterfall.Editor
{
    /// <summary>
    /// One-click Android APK builder for Stage 1 Prototype.
    /// Menu: Afterfall > 3. Build Android APK (Prototype)
    /// </summary>
    public static class AfterfallAndroidBuildTool
    {
        private const string OutputDir = "Builds/Android";
        private const string OutputApk = OutputDir + "/Afterfall_Prototype.apk";

        [MenuItem("Afterfall/3. Build Android APK (Prototype)", priority = 30)]
        public static void BuildAndroidApk()
        {
            if (!File.Exists(AfterfallPrototypeSceneBuilder.PrototypeScenePath))
            {
                EditorUtility.DisplayDialog(
                    "Cena não encontrada",
                    "Execute primeiro 'Afterfall > 2. Generate Playable Prototype Scene & Assets'.",
                    "OK");
                return;
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                if (!switched)
                {
                    EditorUtility.DisplayDialog(
                        "Android Build Support ausente",
                        "Instale o módulo 'Android Build Support' (SDK, NDK, OpenJDK) para Unity 6 LTS no Unity Hub e tente novamente.",
                        "OK");
                    return;
                }
            }

            Directory.CreateDirectory(OutputDir);
            EditorUserBuildSettings.buildAppBundle = false;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { AfterfallPrototypeSceneBuilder.PrototypeScenePath },
                locationPathName = OutputApk,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                string fullPath = Path.GetFullPath(OutputApk);
                Debug.Log($"[Afterfall] Android APK built successfully: {fullPath} ({report.summary.totalSize / (1024f * 1024f):0.0} MB)");
                EditorUtility.DisplayDialog(
                    "APK Gerado com Sucesso",
                    $"Arquivo gerado em:\n{fullPath}\n\nTransfira para seu Android e instale para testar.",
                    "OK");
            }
            else
            {
                Debug.LogError($"[Afterfall] Android APK build failed: {report.summary.result}");
                EditorUtility.DisplayDialog(
                    "Falha ao Gerar APK",
                    $"Resultado: {report.summary.result}\nVerifique o Console do Unity para detalhes.",
                    "OK");
            }
        }
    }
}
