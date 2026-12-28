using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Afterfall.Editor
{
    /// <summary>
    /// One-click Android APK (Debug/Prototype) and AAB (Google Play Release v1.0) builder.
    /// Uses Unity 6 LTS NamedBuildTarget.Android APIs cleanly.
    /// </summary>
    public static class AfterfallAndroidBuildTool
    {
        private const string OutputDir = "Builds/Android";
        private const string OutputApk = OutputDir + "/Afterfall_v1.0_Debug.apk";
        private const string OutputAab = OutputDir + "/Afterfall_v1.0_Release.aab";

        [MenuItem("Afterfall/3. Build Android APK (Debug / Prototype)", priority = 30)]
        public static void BuildAndroidApk() => BuildAndroid(isAppBundle: false, OutputApk);

        [MenuItem("Afterfall/4. Build Android AAB (Google Play Release)", priority = 40)]
        public static void BuildAndroidAabRelease() => BuildAndroid(isAppBundle: true, OutputAab);

        private static void BuildAndroid(bool isAppBundle, string outputPath)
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

            PlayerSettings.bundleVersion = "1.0.0";
            // bundleVersionCode is left as set in Player Settings: Google Play needs it to grow on every upload.
            if (isAppBundle && !PlayerSettings.Android.useCustomKeystore &&
                !EditorUtility.DisplayDialog(
                    "Sem keystore de publicação",
                    "Este AAB será assinado com a chave de debug e a Google Play vai recusá-lo. Configure um keystore em Player Settings > Publishing Settings.",
                    "Gerar mesmo assim", "Cancelar"))
            {
                return;
            }

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.stripEngineCode = true;

            Directory.CreateDirectory(OutputDir);
            EditorUserBuildSettings.buildAppBundle = isAppBundle;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { AfterfallPrototypeSceneBuilder.PrototypeScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = isAppBundle ? BuildOptions.None : BuildOptions.Development
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            string kind = isAppBundle ? "AAB (Release)" : "APK (Debug)";
            if (report.summary.result == BuildResult.Succeeded)
            {
                string fullPath = Path.GetFullPath(outputPath);
                Debug.Log($"[Afterfall] Android {kind} built successfully: {fullPath} ({report.summary.totalSize / (1024f * 1024f):0.0} MB)");
                EditorUtility.DisplayDialog(
                    $"{kind} Gerado com Sucesso",
                    $"Arquivo v1.0 gerado em:\n{fullPath}\nTamanho: {report.summary.totalSize / (1024f * 1024f):0.0} MB",
                    "OK");
            }
            else
            {
                Debug.LogError($"[Afterfall] Android {kind} build failed: {report.summary.result}");
                EditorUtility.DisplayDialog(
                    $"Falha ao Gerar {kind}",
                    $"Resultado: {report.summary.result}\nVerifique o Console do Unity para detalhes.",
                    "OK");
            }
        }
    }
}
