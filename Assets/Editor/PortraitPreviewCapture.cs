using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SheepCircle.Editor
{
    /// <summary>
    /// Dev tool: plays the game in a 1080x1920 Game view, taps through it and saves
    /// screenshots, so the portrait layout can be checked without anyone at the
    /// keyboard. It only acts when Temp/preview_request.txt exists (first line: the
    /// folder to write the PNGs to), so it is inert in normal use.
    /// </summary>
    [InitializeOnLoad]
    public static class PortraitPreviewCapture
    {
        const string FlagKey = "SheepCircle.PreviewActive";
        const string InputKey = "SheepCircle.PreviewInputMode";
        const string OutDirKey = "SheepCircle.PreviewOutDir";
        const string ThemeKey = "SheepCircle.PreviewTheme";
        const string CompleteKey = "SheepCircle.PreviewComplete";
        const string CrashKey = "SheepCircle.PreviewCrash";
        const string LevelsKey = "SheepCircle.PreviewLevels";

        static string RequestPath => Path.Combine(Directory.GetCurrentDirectory(), "Temp", "preview_request.txt");
        static string LogPath => Path.Combine(Directory.GetCurrentDirectory(), "Temp", "preview_log.txt");

        struct Step
        {
            public float time;
            public string action;
        }

        static readonly List<Step> steps = new List<Step>
        {
            new Step { time = 1.5f, action = "shot:1_title" },
            new Step { time = 2.0f, action = "tap" },
            // Optional (request line 2 "theme=N"): show that board theme.
            new Step { time = 2.6f, action = "theme" },
            new Step { time = 3.5f, action = "shot:2_game" },
            // A quick burst, to see the walk cycle step from frame to frame.
            new Step { time = 3.6f, action = "shot:2b_walk" },
            new Step { time = 3.7f, action = "shot:2c_walk" },
            new Step { time = 3.8f, action = "shot:2d_walk" },
            new Step { time = 4.0f, action = "tap" },
            new Step { time = 4.9f, action = "shot:3_released" },
            new Step { time = 5.2f, action = "tap" },
            new Step { time = 6.2f, action = "tap" },
            new Step { time = 7.2f, action = "tap" },
            new Step { time = 8.6f, action = "shot:4_later" },
            new Step { time = 10.0f, action = "finish" },
        };

        static float startTime;
        static int nextStep;
        static bool releasePending;
        static bool running;

        static PortraitPreviewCapture()
        {
            EditorApplication.update += Poll;

            // Entering play mode reloads the domain, so a run that was requested
            // resumes here. isPlaying is still false while that reload happens.
            if (SessionState.GetBool(FlagKey, false))
                EditorApplication.playModeStateChanged += OnEnteredPlayMode;

            EditorApplication.delayCall += UsePortraitViewOnce;

            // The reload can land in the middle of a play session; try again on stop.
            EditorApplication.playModeStateChanged += change =>
            {
                if (change == PlayModeStateChange.EnteredEditMode) UsePortraitViewOnce();
            };
        }

        /// <summary>
        /// The game is portrait only, but the editor shows it at whatever aspect the
        /// Game view was left on, landscape by default. Switch it once per editor
        /// session; after that the choice is left alone.
        /// </summary>
        static void UsePortraitViewOnce()
        {
            const string key = "SheepCircle.PortraitViewSet";
            if (SessionState.GetBool(key, false) || EditorApplication.isPlayingOrWillChangePlaymode) return;

            SessionState.SetBool(key, true);
            SetGameViewSize(1080, 1920);
        }

        [MenuItem("SheepCircle/Game Gorunumunu Dikey Yap")]
        static void UsePortraitView() => SetGameViewSize(1080, 1920);

        static void OnEnteredPlayMode(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode) return;
            EditorApplication.playModeStateChanged -= OnEnteredPlayMode;
            if (!running) BeginRun();
        }

        static void Log(string msg)
        {
            try { File.AppendAllText(LogPath, $"[{DateTime.Now:HH:mm:ss}] {msg}\n"); } catch { }
        }

        static void Poll()
        {
            if (running || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists(RequestPath)) return;

            try
            {
                string[] lines = File.ReadAllLines(RequestPath);
                string outDir = lines.Length > 0 ? lines[0].Trim() : "";
                int theme = -1;
                if (lines.Length > 1 && lines[1].Trim().StartsWith("theme="))
                    int.TryParse(lines[1].Trim().Substring(6), out theme);
                SessionState.SetInt(ThemeKey, theme);
                // "complete": clear the level at once, to look at its card.
                SessionState.SetBool(CompleteKey, Array.Exists(lines, l => l.Trim() == "complete"));
                // "crash=Tavuk": end the level at once, that animal against the shepherd.
                string crash = Array.Find(lines, l => l.Trim().StartsWith("crash="));
                SessionState.SetString(CrashKey, crash != null ? crash.Trim().Substring(6) : "");
                // "levels": open the level select.
                SessionState.SetBool(LevelsKey, Array.Exists(lines, l => l.Trim() == "levels"));
                File.Delete(RequestPath);
                if (string.IsNullOrEmpty(outDir)) { Log("request had no output folder"); return; }

                Directory.CreateDirectory(outDir);
                SessionState.SetString(OutDirKey, outDir);
                SessionState.SetBool(FlagKey, true);
                Log("request accepted, output: " + outDir);

                // Preview what the scene will actually ship with, and keep it.
                PortraitMobileAutoSetup.RunSetup(false);
                var scene = UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene();
                if (scene.isDirty) UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);

                // With domain reload off the "title already shown" flag survives
                // between runs, so every preview would skip the title card.
                typeof(GameManager).GetField("titleShown", BindingFlags.NonPublic | BindingFlags.Static)
                    ?.SetValue(null, false);

                SetGameViewSize(1080, 1920);
                EditorApplication.isPlaying = true;
            }
            catch (Exception e)
            {
                Log("poll failed: " + e);
            }
        }

        static void BeginRun()
        {
            running = true;
            nextStep = 0;
            releasePending = false;
            startTime = Time.realtimeSinceStartup;

            // Synthetic pointer events are dropped unless the Game view has focus,
            // which it does not when nobody is looking at the editor.
            try
            {
                var settings = InputSystem.settings;
                SessionState.SetInt(InputKey, (int)settings.editorInputBehaviorInPlayMode);
                settings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            }
            catch (Exception e) { Log("input mode: " + e.Message); }

            Log($"play started, screen {Screen.width}x{Screen.height}");
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingPlayMode) return;
            End();
        }

        static void End()
        {
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            running = false;
            SessionState.SetBool(FlagKey, false);

            try
            {
                InputSystem.settings.editorInputBehaviorInPlayMode =
                    (InputSettings.EditorInputBehaviorInPlayMode)SessionState.GetInt(InputKey, 0);
            }
            catch (Exception e) { Log("restore input mode: " + e.Message); }
            Log("run ended");
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;

            if (releasePending)
            {
                releasePending = false;
                SendMouse(false);
            }

            if (nextStep >= steps.Count) return;

            float t = Time.realtimeSinceStartup - startTime;
            Step step = steps[nextStep];
            if (t < step.time) return;
            nextStep++;

            try
            {
                if (step.action == "tap")
                {
                    SendMouse(true);
                    releasePending = true;
                    Log($"t={t:0.0} tap");
                }
                else if (step.action.StartsWith("shot:"))
                {
                    string path = Path.Combine(SessionState.GetString(OutDirKey, ""), step.action.Substring(5) + ".png");
                    ScreenCapture.CaptureScreenshot(path);
                    Log($"t={t:0.0} screenshot {path}");
                }
                else if (step.action == "theme")
                {
                    int theme = SessionState.GetInt(ThemeKey, -1);
                    var themes = UnityEngine.Object.FindFirstObjectByType<MapThemes>();
                    if (theme >= 0 && themes != null)
                    {
                        themes.Apply(theme);
                        Log($"t={t:0.0} theme {theme}");
                    }
                    if (SessionState.GetBool(CompleteKey, false)) ForceLevelComplete();
                    string crash = SessionState.GetString(CrashKey, "");
                    if (crash.Length > 0) ForceCrash(crash);
                    if (SessionState.GetBool(LevelsKey, false))
                    {
                        var hud = UnityEngine.Object.FindFirstObjectByType<HUD>();
                        if (hud != null) hud.ShowLevelSelect(PlayerPrefs.GetInt("SheepCircle.BestLevel", 0));
                        Log("opened level select");
                    }
                }
                else if (step.action == "finish")
                {
                    Log("finishing");
                    EditorApplication.isPlaying = false;
                }
            }
            catch (Exception e)
            {
                Log("step failed: " + e);
            }
        }

        /// <summary>Clears the current level as if every animal got through, two of them perfectly.</summary>
        static void ForceLevelComplete()
        {
            var gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            if (gm == null) return;
            const BindingFlags f = BindingFlags.Instance | BindingFlags.NonPublic;
            Type t = typeof(GameManager);
            int total = (int)(t.GetField("totalRegularToSend", f)?.GetValue(gm) ?? 8);
            t.GetField("animalsPlaced", f)?.SetValue(gm, total);
            t.GetField("perfectsThisLevel", f)?.SetValue(gm, 2);
            t.GetMethod("LevelCompleted", f)?.Invoke(gm, null);
            Log("forced level complete");
        }

        /// <summary>Ends the level as if the named animal ran into the shepherd.</summary>
        static void ForceCrash(string animal)
        {
            var gm = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            if (gm == null) return;
            const BindingFlags f = BindingFlags.Instance | BindingFlags.NonPublic;
            Type t = typeof(GameManager);
            var kinds = t.GetField("kinds", f)?.GetValue(gm) as AnimalKind[];
            if (kinds == null) return;
            AnimalKind a = Array.Find(kinds, k => string.Equals(k.displayName, animal, StringComparison.OrdinalIgnoreCase));
            AnimalKind b = Array.Find(kinds, k => k.isShepherd) ?? kinds[0];
            if (a == null) { Log("crash: no animal named " + animal); return; }
            t.GetMethod("EndGame", f)?.Invoke(gm, new object[] { a, b });
            Log("forced crash: " + animal);
        }

        static void SendMouse(bool down)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) { Log("no Mouse device"); return; }

            var state = new MouseState { position = new Vector2(Screen.width * 0.5f, Screen.height * 0.3f) };
            if (down) state = state.WithButton(MouseButton.Left, true);
            InputSystem.QueueStateEvent(mouse, state);
        }

        // ----------------------------------------------------------- game view size

        static void SetGameViewSize(int width, int height)
        {
            try
            {
                const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                Assembly editorAsm = typeof(UnityEditor.Editor).Assembly;

                Type sizesType = editorAsm.GetType("UnityEditor.GameViewSizes");
                Type singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                object instance = singleton.GetProperty("instance", all).GetValue(null);
                // The size list is per build platform, so ask for the active one.
                object group = sizesType.GetProperty("currentGroup", all)?.GetValue(instance)
                               ?? sizesType.GetMethod("GetGroup", all).Invoke(instance, new object[] { 0 });
                Type groupType = group.GetType();

                int count = (int)groupType.GetMethod("GetTotalCount", all).Invoke(group, null);
                int index = -1;
                MethodInfo getSize = groupType.GetMethod("GetGameViewSize", all);
                for (int i = 0; i < count; i++)
                {
                    object s = getSize.Invoke(group, new object[] { i });
                    int w = (int)s.GetType().GetProperty("width", all).GetValue(s);
                    int h = (int)s.GetType().GetProperty("height", all).GetValue(s);
                    if (w == width && h == height) { index = i; break; }
                }

                if (index < 0)
                {
                    Type sizeType = editorAsm.GetType("UnityEditor.GameViewSize");
                    Type sizeKind = editorAsm.GetType("UnityEditor.GameViewSizeType");
                    ConstructorInfo ctor = sizeType.GetConstructor(all, null,
                        new[] { sizeKind, typeof(int), typeof(int), typeof(string) }, null);
                    object size = ctor.Invoke(new object[] { Enum.ToObject(sizeKind, 1), width, height, $"Portrait {width}x{height}" });
                    groupType.GetMethod("AddCustomSize", all).Invoke(group, new[] { size });
                    index = count;
                }

                Type gameViewType = editorAsm.GetType("UnityEditor.GameView");
                EditorWindow gameView = EditorWindow.GetWindow(gameViewType);
                gameViewType.GetProperty("selectedSizeIndex", all).SetValue(gameView, index);
                gameView.Repaint();
                Log($"game view set to {width}x{height} (index {index})");
            }
            catch (Exception e)
            {
                Log("SetGameViewSize failed: " + e);
            }
        }
    }
}
