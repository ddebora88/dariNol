using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DariNol.EditorTools
{
    /// <summary>
    /// Build Android App Bundle (.aab) untuk Play Store. Kredensial penandatanganan dibaca dari variabel
    /// lingkungan, tidak pernah disimpan di repo:
    ///   ANDROID_KEYSTORE_PATH, ANDROID_KEYSTORE_PASSWORD, ANDROID_KEY_ALIAS, ANDROID_KEY_PASSWORD
    /// Versi: APP_VERSION (mis. 1.0.0), atau nilai bundleVersion di Player Settings.
    /// Dari baris perintah:
    ///   Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod DariNol.EditorTools.BuildScript.BuildAndroid
    /// </summary>
    public static class BuildScript
    {
        const string Output = "Build/Android/DariNol.aab";

        [MenuItem("Dari Nol/Build/Android App Bundle (.aab)")]
        static void FromMenu() { Run(); }

        /// <summary>versionCode = mayor*10000 + minor*100 + patch (0.1.0 = 100, 1.0.0 = 10000). Harus selalu naik tiap unggahan.</summary>
        public static int VersionCode(string version)
        {
            var parts = version.Split('.');
            int major = 0, minor = 0, patch = 0;
            if (parts.Length > 0) int.TryParse(parts[0], out major);
            if (parts.Length > 1) int.TryParse(parts[1], out minor);
            if (parts.Length > 2) int.TryParse(parts[2].Split('-')[0], out patch);
            return major * 10000 + minor * 100 + patch;
        }

        public static void BuildAndroid()
        {
            bool ok = Run();
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Run()
        {
            ProjectSetup.Apply(false);
            ProjectSetup.EnsureScene();

            string version = Environment.GetEnvironmentVariable("APP_VERSION");
            if (!string.IsNullOrEmpty(version)) PlayerSettings.bundleVersion = version;
            PlayerSettings.Android.bundleVersionCode = VersionCode(PlayerSettings.bundleVersion);

            string ks = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PATH");
            if (!string.IsNullOrEmpty(ks))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = ks;
                PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASSWORD");
                PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("ANDROID_KEY_ALIAS");
                PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("ANDROID_KEY_PASSWORD");
            }
            else
            {
                Debug.LogWarning("ANDROID_KEYSTORE_PATH tidak diisi: hasilnya TIDAK ditandatangani rilis dan tidak bisa diunggah ke Play Store.");
            }

            EditorUserBuildSettings.buildAppBundle = true;
            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = Output,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log("Dari Nol build: " + summary.result + ", " + summary.totalSize / (1024 * 1024) + " MB, " + summary.totalErrors + " galat -> " + Output);
            return summary.result == BuildResult.Succeeded;
        }
    }
}
