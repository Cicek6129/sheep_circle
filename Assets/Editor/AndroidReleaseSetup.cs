using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace SheepCircle.Editor
{
    /// <summary>
    /// One place for everything Google Play needs from the project: portrait
    /// only, IL2CPP + ARM64, an App Bundle, a package id and an icon.
    /// Run it from the SheepCircle menu, or headless with
    /// -executeMethod SheepCircle.Editor.AndroidReleaseSetup.Apply.
    /// The keystore is deliberately not touched - it belongs to the publisher.
    /// </summary>
    public static class AndroidReleaseSetup
    {
        // The package id is permanent once the app is on Google Play, so settle
        // these two before the first upload.
        const string CompanyName = "SheepCircle";
        const string PackageId = "com.sheepcircle.game";

        const string ProductName = "Sheep Circle";
        const string VersionName = "1.0.0";
        const int VersionCode = 1;
        const string IconPath = "Assets/Art/icon_512.png";
        const string BuildPath = "Builds/SheepCircle.aab";

        [MenuItem("SheepCircle/Android Yayin Ayarlarini Uygula")]
        public static void Apply()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageId);
            PlayerSettings.bundleVersion = VersionName;
            PlayerSettings.Android.bundleVersionCode = VersionCode;

            // Portrait only, no rotating to landscape or upside down.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            // Google Play requires 64-bit; IL2CPP is the only backend that builds it.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            // Auto = the newest SDK installed, which is what Play's target-API rule wants.
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // Play only accepts bundles for new apps.
            EditorUserBuildSettings.buildAppBundle = true;

            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon != null)
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);
            else
                Debug.LogWarning($"[AndroidReleaseSetup] Icon not found at {IconPath}.");

            AssetDatabase.SaveAssets();
            Debug.Log($"[AndroidReleaseSetup] Applied: {PackageId} v{VersionName} ({VersionCode}), portrait, IL2CPP, ARM64, AAB.");
        }

        [MenuItem("SheepCircle/Android AAB Derle")]
        public static void BuildBundle()
        {
            Apply();

            if (string.IsNullOrEmpty(PlayerSettings.Android.keystoreName))
            {
                Debug.LogError("[AndroidReleaseSetup] No keystore set. Player Settings > Publishing Settings " +
                               "> Custom Keystore, then build again. Keep the keystore safe: Play needs the same one for every update.");
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(BuildPath));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Game.unity" },
                locationPathName = BuildPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[AndroidReleaseSetup] Build {report.summary.result}: {BuildPath}");
        }
    }
}
