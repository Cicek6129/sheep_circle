using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor.SceneManagement;
using SheepCircle;

namespace SheepCircle.Editor
{
    [InitializeOnLoad]
    public static class PortraitMobileAutoSetup
    {
        static PortraitMobileAutoSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    RunSetup(false);
                }
            };
        }

        [MenuItem("SheepCircle/Mobil Dikey (Portrait) Ekranı Ayarla")]
        public static void MenuRunSetup()
        {
            RunSetup(true);
            Debug.Log("Mobil Dikey (Portrait) Kamera ve UI ayarları başarıyla sahneye uygulandı!");
        }

        public static void RunSetup(bool log)
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) return;

            bool modified = false;

            // 1. Setup Camera.main for Portrait World Width = 9.4
            Camera cam = Camera.main;
            if (cam == null) cam = Object.FindFirstObjectByType<Camera>();
            if (cam != null)
            {
                var scaler = cam.GetComponent<MobileCameraScaler>();
                if (scaler == null)
                {
                    scaler = cam.gameObject.AddComponent<MobileCameraScaler>();
                    modified = true;
                }
                if (!Mathf.Approximately(scaler.targetWorldWidth, 9.4f) ||
                    !Mathf.Approximately(scaler.targetWorldHeight, 16.0f))
                {
                    scaler.targetWorldWidth = 9.4f;
                    scaler.targetWorldHeight = 16.0f;
                    modified = true;
                }
                scaler.UpdateCameraSize();
                if (log) Debug.Log($"[PortraitMobileAutoSetup] Kamera orthographicSize = {cam.orthographicSize} olarak ayarlandı.");
            }

            // 2. Setup CanvasScaler for 1080x1920
            var canvasScaler = Object.FindFirstObjectByType<CanvasScaler>();
            if (canvasScaler != null)
            {
                if (canvasScaler.referenceResolution != new Vector2(1080, 1920) ||
                    canvasScaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
                    !Mathf.Approximately(canvasScaler.matchWidthOrHeight, 0f))
                {
                    canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    canvasScaler.referenceResolution = new Vector2(1080, 1920);
                    canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                    canvasScaler.matchWidthOrHeight = 0f;
                    modified = true;
                    if (log) Debug.Log("[PortraitMobileAutoSetup] CanvasScaler 1080x1920 (Portrait) yapıldı.");
                }
            }

            // 3. Setup PlayHud and UI elements for Portrait layout
            var playHud = GameObject.Find("HUD/PlayHud");
            if (playHud != null)
            {
                var safeArea = playHud.GetComponent<SafeAreaFitter>();
                if (safeArea == null)
                {
                    safeArea = playHud.AddComponent<SafeAreaFitter>();
                    modified = true;
                }

                // LevelText -> top center
                var levelText = playHud.transform.Find("LevelText") as RectTransform;
                if (levelText != null)
                {
                    levelText.anchorMin = new Vector2(0.5f, 1f);
                    levelText.anchorMax = new Vector2(0.5f, 1f);
                    levelText.pivot = new Vector2(0.5f, 1f);
                    levelText.anchoredPosition = new Vector2(0f, -40f);
                    levelText.sizeDelta = new Vector2(500f, 50f);
                    modified = true;
                }

                // ProgressText -> top center under LevelText
                var progText = playHud.transform.Find("ProgressText") as RectTransform;
                if (progText != null)
                {
                    progText.anchorMin = new Vector2(0.5f, 1f);
                    progText.anchorMax = new Vector2(0.5f, 1f);
                    progText.pivot = new Vector2(0.5f, 1f);
                    progText.anchoredPosition = new Vector2(0f, -215f);
                    progText.sizeDelta = new Vector2(500f, 50f);
                    modified = true;
                }

                // Score and best sit between the two: level, then the big number,
                // then progress, then the record - one column, nothing overlapping.
                modified |= PlaceTopCenter(playHud.transform.Find("Score") as RectTransform, -90f, new Vector2(600f, 130f));
                modified |= PlaceTopCenter(playHud.transform.Find("Best") as RectTransform, -270f, new Vector2(600f, 50f));

                // Hint -> bottom center
                var hint = playHud.transform.Find("Hint") as RectTransform;
                if (hint != null)
                {
                    hint.anchorMin = new Vector2(0.5f, 0f);
                    hint.anchorMax = new Vector2(0.5f, 0f);
                    hint.pivot = new Vector2(0.5f, 0f);
                    hint.anchoredPosition = new Vector2(0f, 80f);
                    hint.sizeDelta = new Vector2(800f, 60f);
                    var hintTMP = hint.GetComponent<TextMeshProUGUI>();
                    if (hintTMP != null && hintTMP.text != "Göndermek için DOKUN!")
                    {
                        hintTMP.text = "Göndermek için DOKUN!";
                    }
                    modified = true;
                }
            }

            // 4. Fix ALL TextMeshPro components in HUD (GameOverPanel, LevelCompletePanel, etc.)
            var hud = Object.FindFirstObjectByType<HUD>();
            if (hud != null)
            {
                // The title screen first, so the text pass below sees its labels.
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    modified |= SheepCircle.EditorTools.TitleScreenSetup.Ensure(hud);
                    modified |= SheepCircle.EditorTools.GameOverSetup.Ensure(hud);
                    modified |= SheepCircle.EditorTools.LevelSelectSetup.Ensure(hud);
                    modified |= SheepCircle.EditorTools.WalkSetupHelper.Ensure(
                        Object.FindFirstObjectByType<GameManager>());
                    modified |= SheepCircle.EditorTools.MapThemeSetup.Ensure(
                        Object.FindFirstObjectByType<GameManager>());
                    modified |= SheepCircle.EditorTools.SfxSetup.Ensure(
                        Object.FindFirstObjectByType<AudioManager>());
                    modified |= SheepCircle.EditorTools.SfxSetup.EnsureVoices(
                        Object.FindFirstObjectByType<GameManager>());
                    modified |= SheepCircle.EditorTools.LevelCompleteSetup.Ensure(hud);
                    modified |= SheepCircle.EditorTools.PlayHudSetup.Ensure(hud);
                    modified |= SheepCircle.EditorTools.FontSetup.Ensure(hud);
                    modified |= SheepCircle.EditorTools.LevelBookSetup.Ensure(
                        Object.FindFirstObjectByType<GameManager>());
                }

                var allTMPs = hud.GetComponentsInChildren<TextMeshProUGUI>(true);
                foreach (var tmp in allTMPs)
                {
                    var rect = tmp.rectTransform;
                    if (rect != null)
                    {
                        // Ensure no text box is wider than 960px (fits 1080 screen with 60px margins)
                        if (rect.sizeDelta.x > 960f)
                        {
                            rect.sizeDelta = new Vector2(960f, rect.sizeDelta.y);
                            modified = true;
                        }
                    }

                    // Enable auto-wrapping and sizing for titles so they never overflow horizontally
                    if (tmp.fontSize > 45f)
                    {
                        tmp.textWrappingMode = TMPro.TextWrappingModes.Normal;
                        tmp.enableAutoSizing = true;
                        tmp.fontSizeMin = 28f;
                        tmp.fontSizeMax = tmp.fontSize;
                        tmp.alignment = TextAlignmentOptions.Center;
                        modified = true;
                    }
                }

                // 5. Fix vertical spacing and auto-wrap on GameOverPanel
                var goPanel = hud.transform.Find("GameOver");
                if (goPanel != null)
                {
                    var goTitle = goPanel.Find("Title") as RectTransform;
                    if (goTitle == null) goTitle = goPanel.Find("GameOverTitle") as RectTransform;
                    if (goTitle != null)
                    {
                        goTitle.anchorMin = new Vector2(0.5f, 0.5f);
                        goTitle.anchorMax = new Vector2(0.5f, 0.5f);
                        goTitle.pivot = new Vector2(0.5f, 0.5f);
                        goTitle.anchoredPosition = new Vector2(0f, 200f);
                        goTitle.sizeDelta = new Vector2(960f, 180f);
                        var tmp = goTitle.GetComponent<TextMeshProUGUI>();
                        if (tmp != null)
                        {
                            tmp.textWrappingMode = TMPro.TextWrappingModes.Normal;
                            tmp.enableAutoSizing = true;
                            tmp.fontSizeMin = 32f;
                            tmp.fontSizeMax = 72f;
                            tmp.alignment = TextAlignmentOptions.Center;
                        }
                        modified = true;
                    }

                    var goBody = goPanel.Find("Body") as RectTransform;
                    if (goBody == null) goBody = goPanel.Find("GameOverBody") as RectTransform;
                    if (goBody != null)
                    {
                        goBody.anchorMin = new Vector2(0.5f, 0.5f);
                        goBody.anchorMax = new Vector2(0.5f, 0.5f);
                        goBody.pivot = new Vector2(0.5f, 0.5f);
                        goBody.anchoredPosition = new Vector2(0f, -40f);
                        goBody.sizeDelta = new Vector2(920f, 160f);
                        var tmp = goBody.GetComponent<TextMeshProUGUI>();
                        if (tmp != null)
                        {
                            tmp.textWrappingMode = TMPro.TextWrappingModes.Normal;
                            tmp.enableAutoSizing = true;
                            tmp.fontSizeMin = 24f;
                            tmp.fontSizeMax = 44f;
                            tmp.alignment = TextAlignmentOptions.Center;
                        }
                        modified = true;
                    }
                }

                // 6. Fix vertical spacing and auto-wrap on LevelCompletePanel
                var lcPanel = hud.transform.Find("LevelComplete");
                if (lcPanel != null)
                {
                    var lcTitle = lcPanel.Find("LevelCompleteTitle") as RectTransform;
                    if (lcTitle != null)
                    {
                        lcTitle.anchorMin = new Vector2(0.5f, 0.5f);
                        lcTitle.anchorMax = new Vector2(0.5f, 0.5f);
                        lcTitle.pivot = new Vector2(0.5f, 0.5f);
                        lcTitle.anchoredPosition = new Vector2(0f, 220f);
                        lcTitle.sizeDelta = new Vector2(960f, 140f);
                        var tmp = lcTitle.GetComponent<TextMeshProUGUI>();
                        if (tmp != null)
                        {
                            tmp.textWrappingMode = TMPro.TextWrappingModes.Normal;
                            tmp.enableAutoSizing = true;
                            tmp.fontSizeMin = 32f;
                            tmp.fontSizeMax = 64f;
                            tmp.alignment = TextAlignmentOptions.Center;
                        }
                        modified = true;
                    }

                    var lcSub = lcPanel.Find("LevelCompleteSubtitle") as RectTransform;
                    if (lcSub != null)
                    {
                        lcSub.anchorMin = new Vector2(0.5f, 0.5f);
                        lcSub.anchorMax = new Vector2(0.5f, 0.5f);
                        lcSub.pivot = new Vector2(0.5f, 0.5f);
                        lcSub.anchoredPosition = new Vector2(0f, -220f);
                        lcSub.sizeDelta = new Vector2(920f, 80f);
                        var tmp = lcSub.GetComponent<TextMeshProUGUI>();
                        if (tmp != null)
                        {
                            tmp.textWrappingMode = TMPro.TextWrappingModes.Normal;
                            tmp.enableAutoSizing = true;
                            tmp.fontSizeMin = 24f;
                            tmp.fontSizeMax = 36f;
                            tmp.alignment = TextAlignmentOptions.Center;
                        }
                        modified = true;
                    }

                    // Next Level button portrait positioning
                    var nextBtn = lcPanel.Find("NextLevelButton") as RectTransform;
                    if (nextBtn != null)
                    {
                        nextBtn.anchorMin = new Vector2(0.5f, 0.5f);
                        nextBtn.anchorMax = new Vector2(0.5f, 0.5f);
                        nextBtn.pivot = new Vector2(0.5f, 0.5f);
                        nextBtn.anchoredPosition = new Vector2(0f, -100f);
                        nextBtn.sizeDelta = new Vector2(380f, 130f);
                        modified = true;
                    }
                }

                // 7. Ensure GameOver panel has proper portrait layout for new card
                var goPanel2 = hud.transform.Find("GameOver");
                if (goPanel2 != null)
                {
                    modified |= FitGameOverCard(goPanel2.Find("Card") as RectTransform);

                    var retryBtn = goPanel2.Find("Card/RetryButton") as RectTransform;
                    if (retryBtn == null) retryBtn = goPanel2.Find("RetryButton") as RectTransform;
                    if (retryBtn != null)
                    {
                        // Ensure minimum touch size
                        if (retryBtn.sizeDelta.x < 380f)
                        {
                            retryBtn.sizeDelta = new Vector2(380f, retryBtn.sizeDelta.y);
                            modified = true;
                        }
                    }
                }
            }

            // 8. The bunting and grass strips are 1024px art on a 1080px canvas. Tiled,
            // they leave a gap at the seam and at the edge, because the art carries
            // about 10px of transparent margin on each side.
            if (hud != null)
            {
                foreach (var img in hud.GetComponentsInChildren<Image>(true))
                {
                    if (img.name == "Bunting") modified |= FitEdgeStrip(img, top: true);
                    else if (img.name == "Grass") modified |= FitEdgeStrip(img, top: false);
                }
            }

            if (modified && !EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorSceneManager.MarkSceneDirty(scene);
            }
        }

        /// <summary>
        /// Stretches an edge strip a little wider than the screen, so the art's own
        /// margins fall outside it, at its natural proportions.
        /// </summary>
        internal static bool FitEdgeStrip(Image img, bool top)
        {
            if (img.sprite == null) return false;

            const float overscan = 24f;
            const float canvasWidth = 1080f;
            var rect = img.rectTransform;

            img.type = Image.Type.Simple;
            img.preserveAspect = false;

            rect.anchorMin = new Vector2(0f, top ? 1f : 0f);
            rect.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rect.anchoredPosition = Vector2.zero;

            float width = canvasWidth + overscan;
            float height = width * img.sprite.rect.height / img.sprite.rect.width;
            rect.sizeDelta = new Vector2(overscan, height);
            return true;
        }

        /// <summary>Anchors a HUD element to the top centre at a fixed offset.</summary>
        static bool PlaceTopCenter(RectTransform rect, float y, Vector2 size)
        {
            if (rect == null) return false;

            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = size;
            return true;
        }

        /// <summary>
        /// Widens the game-over card so its text clears the wooden frame, and lays the
        /// title, body and retry button out as fractions of the card height so they
        /// stay inside the border at any size.
        /// </summary>
        static bool FitGameOverCard(RectTransform card)
        {
            if (card == null || card.sizeDelta.y <= 0f) return false;

            const float width = 760f;
            float ratio = card.sizeDelta.x / card.sizeDelta.y;
            float h = width / ratio;
            card.sizeDelta = new Vector2(width, h);

            Place(card.Find("Title") as RectTransform, h * 0.22f, new Vector2(width - 170f, 150f));
            Place(card.Find("Body") as RectTransform, -h * 0.06f, new Vector2(width - 170f, 90f));
            Place(card.Find("RetryButton") as RectTransform, -h * 0.28f, null);
            return true;
        }

        static void Place(RectTransform rect, float y, Vector2? size)
        {
            if (rect == null) return;

            rect.anchoredPosition = new Vector2(0f, y);
            if (size.HasValue) rect.sizeDelta = size.Value;
        }
    }
}
