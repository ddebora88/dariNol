using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DariNol.EditorTools
{
    /// <summary>
    /// Menyiapkan pengaturan project saat dibuka pertama kali: nama, ID aplikasi Android, orientasi potret,
    /// IL2CPP + ARM64 (syarat Play Store), ikon, dan scene awal. Bisa dijalankan ulang lewat menu Dari Nol.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string ProductName = "Dari Nol";
        public const string AppId = "io.github.ddebora88.darinol";
        public const string ScenePath = "Assets/Scenes/Main.unity";
        const string IconPath = "Assets/Art/Icons/AppIcon.png";

        static ProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                // hanya otomatis pada pembukaan pertama; setelah itu pengaturan milik pengguna
                if (PlayerSettings.productName != ProductName) Apply(false);
                EnsureScene();
            };
        }

        [MenuItem("Dari Nol/Siapkan Project")]
        static void FromMenu() { Apply(true); EnsureScene(); }

        public static void Apply(bool verbose)
        {
            PlayerSettings.companyName = "Dari Nol";
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SplashScreen.showUnitySplashScreen = false;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto; // pastikan hasilnya API 36 atau lebih (syarat Play Store)
            EditorUserBuildSettings.buildAppBundle = true;

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);

            if (verbose) Debug.Log("Dari Nol: pengaturan project sudah diterapkan (" + AppId + ", potret, IL2CPP, ARM64, AAB).");
        }

        public static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                // scene hanya berisi kamera dan cahaya; seluruh UI dibangun dari kode saat game berjalan
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh();
            }
            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes) if (s.path == ScenePath) return;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
