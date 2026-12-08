using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SheepCircle.Editor
{
    /// <summary>
    /// A test APK to put on a phone over USB (adb install), not the Play upload:
    /// same settings as <see cref="AndroidReleaseSetup"/>, but an APK signed
    /// with Unity's debug key, so it needs no keystore or passwords.
    ///
    /// From the SheepCircle menu, or by writing Temp/android_build_request.txt
    /// while the editor is open; the result goes to Temp/android_build_log.txt.
    /// </summary>
    [InitializeOnLoad]
    public static class AndroidTestBuild
    {
        const string ApkPath = "Builds/SheepCircle-test.apk";
        static string RequestPath => Path.Combine("Temp", "android_build_request.txt");
        static string LogPath => Path.Combine("Temp", "android_build_log.txt");

        static AndroidTestBuild()
        {
            EditorApplication.update += Poll;
        }

        static void Poll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (!File.Exists(RequestPath)) return;
            File.Delete(RequestPath);
            File.WriteAllText(LogPath, "");
            // Out of the update loop: a build must not start inside it.
            EditorApplication.delayCall += () => Build();
        }

        static void Log(string msg)
        {
            Debug.Log("[AndroidTestBuild] " + msg);
            try { File.AppendAllText(LogPath, $"[{DateTime.Now:HH:mm:ss}] {msg}\n"); } catch { }
        }

        [MenuItem("SheepCircle/Android Test APK Derle")]
        public static void Build()
        {
            try
            {
                AndroidReleaseSetup.Apply();

                bool bundle = EditorUserBuildSettings.buildAppBundle;
                bool customKey = PlayerSettings.Android.useCustomKeystore;
                EditorUserBuildSettings.buildAppBundle = false;
                PlayerSettings.Android.useCustomKeystore = false;
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
                    Log("building " + ApkPath);
                    BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                    {
                        scenes = new[] { "Assets/Scenes/Game.unity" },
                        locationPathName = ApkPath,
                        target = BuildTarget.Android,
                        options = BuildOptions.None,
                    });
                    Log($"result {report.summary.result}, {report.summary.totalErrors} errors, " +
                        $"{report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalTime.TotalSeconds:0}s");
                    foreach (BuildStep step in report.steps)
                        foreach (BuildStepMessage m in step.messages)
                            if (m.type == LogType.Error || m.type == LogType.Exception)
                                Log("error: " + m.content);
                }
                finally
                {
                    EditorUserBuildSettings.buildAppBundle = bundle;
                    PlayerSettings.Android.useCustomKeystore = customKey;
                }
            }
            catch (Exception e)
            {
                Log("failed: " + e);
            }
            Log("done");
        }
    }
}
