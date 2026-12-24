#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace BharatOpenWorld.EditorTools
{
    /// <summary>
    /// Configures Android IL2CPP ARM64 build settings tuned for TECNO Camon 20 Pro (MediaTek Dimensity, 8GB RAM)
    /// and provides menu + headless batchmode APK build entry points.
    /// </summary>
    public static class AndroidBuildTool
    {
        public const string DefaultApkPath = "Builds/Android/BharatOpenWorld_VerticalSlice.apk";

        [MenuItem("Bharat Open World/2. Configure Android (TECNO Camon 20 Pro)")]
        public static void ConfigureAndroidSettings()
        {
            PlayerSettings.companyName = "BharatOpenWorldStudio";
            PlayerSettings.productName = "Bharat Open World";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.bharatstudio.openworld");

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            // ARM64 IL2CPP for MediaTek Dimensity 6000/8000 series performance & Google Play compliance.
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;

            // ASTC compression + GLES3 primary with Vulkan optional fallback.
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3, GraphicsDeviceType.Vulkan });

            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Medium);
            PlayerSettings.stripEngineCode = true;
            Debug.Log("[BharatOpenWorld] Android PlayerSettings configured for ARM64 IL2CPP / ASTC / GLES3+Vulkan.");
        }

        [MenuItem("Bharat Open World/3. Build Android APK")]
        public static void BuildApk()
        {
            if (!File.Exists(VerticalSliceSceneBuilder.ScenePath))
            {
                VerticalSliceSceneBuilder.BuildVerticalSliceScene();
            }

            ConfigureAndroidSettings();
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            string outDir = Path.GetDirectoryName(DefaultApkPath);
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
                Directory.CreateDirectory(outDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { VerticalSliceSceneBuilder.ScenePath },
                locationPathName = DefaultApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[BharatOpenWorld] APK built successfully: {DefaultApkPath} ({report.summary.totalSize / (1024 * 1024)} MB)");
            }
            else
            {
                Debug.LogError($"[BharatOpenWorld] APK build failed: {report.summary.result} (errors: {report.summary.totalErrors})");
            }
        }
    }
}
#endif
