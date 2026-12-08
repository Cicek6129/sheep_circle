using System.Collections;
using TMPro;
using UnityEngine;

namespace SheepCircle
{
    /// <summary>Title card, score readout, level info and the game-over card.</summary>
    public class HUD : MonoBehaviour
    {
        [SerializeField] TMP_Text scoreText;
        [SerializeField] TMP_Text bestText;
        [SerializeField] GameObject gameOverPanel;
        [SerializeField] TMP_Text gameOverTitle;
        [SerializeField] TMP_Text gameOverBody;

        [Header("Mobile Panels")]
        [Tooltip("CanvasGroup on the game-over panel for fade animation.")]
        [SerializeField] CanvasGroup gameOverCanvasGroup;
        [Tooltip("CanvasGroup on the level-complete panel for fade animation.")]
        [SerializeField] CanvasGroup levelCompleteCanvasGroup;
        [Tooltip("The retry button on the game-over screen.")]
        [SerializeField] RectTransform retryButton;
        [Tooltip("The next-level button on the level-complete screen.")]
        [SerializeField] RectTransform nextLevelButton;

        [Header("Game Over Card")]
        [SerializeField] TMP_Text gameOverPlaced;
        [SerializeField] TMP_Text gameOverLevel;
        [Tooltip("The knocked-out animal shown in the medallion.")]
        [SerializeField] UnityEngine.UI.Image gameOverVictim;
        [SerializeField] RectTransform gameOverLevelsButton;
        [SerializeField] RectTransform gameOverMenuButton;

        [Header("Title")]
        [Tooltip("Score, best and the control hint. Hidden while the title card " +
                 "is up, or they read through it and collide with the logo.")]
        [SerializeField] GameObject playHud;
        [SerializeField] GameObject startPanel;
        [SerializeField] RectTransform startButton;
        [SerializeField] TMP_Text startBestText;
        [Tooltip("Opens level select from the title screen.")]
        [SerializeField] RectTransform levelsButton;
        [Tooltip("The title screen's own sound button; the in-game one is hidden there.")]
        [SerializeField] RectTransform titleSoundButton;
        [SerializeField] UnityEngine.UI.Image titleSoundIcon;
        [SerializeField] Sprite titleSoundOnSprite;
        [SerializeField] Sprite titleSoundOffSprite;

        [Header("Sound")]
        [SerializeField] UnityEngine.UI.Image soundButtonImage;
        [SerializeField] Sprite soundOnSprite;
        [SerializeField] Sprite soundOffSprite;

        [Header("Level")]
        [Tooltip("Displays the current level number (e.g. 'LEVEL 3'). Optional.")]
        [SerializeField] TMP_Text levelText;
        [Tooltip("Displays progress like '2 / 6'. Optional.")]
        [SerializeField] TMP_Text progressText;
        [Tooltip("Panel shown when the player clears a level. Optional.")]
        [SerializeField] GameObject levelCompletePanel;
        [Tooltip("Title on the level-complete panel (e.g. 'LEVEL 3 TAMAMLANDI!'). Optional.")]
        [SerializeField] TMP_Text levelCompleteTitle;
        [Tooltip("Stars shown on the level-complete panel.")]
        [SerializeField] UnityEngine.UI.Image[] stars;

        [Header("Level Complete Card")]
        [SerializeField] TMP_Text levelCompletePlaced;
        [SerializeField] TMP_Text levelCompletePerfect;
        [SerializeField] RectTransform levelCompleteReplayButton;
        [SerializeField] RectTransform levelCompleteLevelsButton;
        [SerializeField] RectTransform levelCompleteMenuButton;

        static readonly Color StarOff = new Color(0.42f, 0.38f, 0.36f, 0.85f);

        void Update()
        {
            // The start button's idle pulse is now handled by MobileButton.
            // Nothing else needs per-frame work here.
        }

        public void ShowStart(int best)
        {
            if (startPanel == null) return;

            startPanel.SetActive(true);
            if (playHud != null) playHud.SetActive(false);
            SetInGameButtons(false);
            if (startBestText != null) startBestText.text = $"REKOR {best}";
            UpdateSoundIcon();
        }

        public void HideStart()
        {
            if (playHud != null) playHud.SetActive(true);
            SetInGameButtons(true);
            if (startPanel == null) return;

            startPanel.SetActive(false);
            if (startButton != null) startButton.localScale = Vector3.one;
        }

        public RectTransform StartButton => startButton;
        public RectTransform LevelsButton => levelsButton;
        public RectTransform TitleSoundButton => titleSoundButton;

        bool IsTitleUp =>startPanel != null && startPanel.activeInHierarchy;

        /// <summary>The corner menu and sound buttons belong to play; the title
        /// screen carries its own pair at the bottom.</summary>
        void SetInGameButtons(bool visible)
        {
            if (menuButtonImage != null) menuButtonImage.gameObject.SetActive(visible);
            if (soundButtonImage != null) soundButtonImage.gameObject.SetActive(visible);
        }

        public bool IsPointerOverLevelsButton(Vector2 screenPos) => IsTitleUp && Contains(levelsButton, screenPos);

        public bool IsPointerOverTitleSoundButton(Vector2 screenPos) => IsTitleUp && Contains(titleSoundButton, screenPos);

        static bool Contains(RectTransform rect, Vector2 screenPos) =>
            rect != null && rect.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(rect, screenPos, null);

        public void SetScore(int score) => scoreText.text = score.ToString();

        public void SetBest(int best) => bestText.text = $"REKOR  {best}";

        // ----------------------------------------------------------- level info

        public void SetLevel(int level)
        {
            if (levelText != null) levelText.text = $"SEVİYE {level}";
        }

        public void SetProgress(int placed, int total)
        {
            if (progressText != null) progressText.text = $"{placed} / {total}";
        }

        /// <param name="perfects">Animals slotted in with a perfect gap.</param>
        public void ShowLevelComplete(int level, int earnedStars, int placed, int total, int perfects)
        {
            if (levelCompletePanel != null) levelCompletePanel.SetActive(true);
            // Like the game-over card, it carries its own numbers and ways on.
            SetInGameButtons(false);
            if (playHud != null) playHud.SetActive(false);

            if (levelCompleteTitle != null) levelCompleteTitle.text = $"Seviye {level} tamamlandı";
            if (levelCompletePlaced != null) levelCompletePlaced.text = $"{placed} / {total}";
            if (levelCompletePerfect != null) levelCompletePerfect.text = perfects.ToString();

            if (stars != null)
            {
                for (int i = 0; i < stars.Length; i++)
                {
                    if (stars[i] == null) continue;
                    bool earned = i < earnedStars;
                    stars[i].color = earned ? Color.white : StarOff;
                    // Earned stars pop in one after another; the others just sit there.
                    stars[i].rectTransform.localScale = earned ? Vector3.zero : Vector3.one;
                    if (earned) StartCoroutine(PopStar(stars[i].rectTransform, 0.25f + 0.22f * i));
                }
            }

            if (levelCompleteCanvasGroup != null && levelCompletePanel != null)
                StartCoroutine(AnimatePanelIn(levelCompleteCanvasGroup, levelCompletePanel.GetComponent<RectTransform>()));
        }

        IEnumerator PopStar(RectTransform star, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            const float duration = 0.35f;
            for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
            {
                float k = t / duration;
                // Overshoot to 1.25, settle back to 1.
                float scale = k < 0.6f ? Mathf.Lerp(0f, 1.25f, k / 0.6f) : Mathf.Lerp(1.25f, 1f, (k - 0.6f) / 0.4f);
                if (star == null) yield break;
                star.localScale = Vector3.one * scale;
                yield return null;
            }
            if (star != null) star.localScale = Vector3.one;
        }

        public void HideLevelComplete()
        {
            bool wasUp = IsLevelCompleteUp;
            if (levelCompleteCanvasGroup != null)
            {
                levelCompleteCanvasGroup.alpha = 0f;
                levelCompleteCanvasGroup.interactable = false;
                levelCompleteCanvasGroup.blocksRaycasts = false;
            }
            if (levelCompletePanel != null) levelCompletePanel.SetActive(false);
            if (!wasUp || IsTitleUp) return;
            SetInGameButtons(true);
            if (playHud != null) playHud.SetActive(true);
        }

        bool IsLevelCompleteUp => levelCompletePanel != null && levelCompletePanel.activeInHierarchy;

        public RectTransform NextLevelButton => nextLevelButton;
        public RectTransform LevelCompleteReplayButton => levelCompleteReplayButton;
        public RectTransform LevelCompleteLevelsButton => levelCompleteLevelsButton;
        public RectTransform LevelCompleteMenuButton => levelCompleteMenuButton;

        public bool IsPointerOverLevelCompleteReplayButton(Vector2 screenPos) =>
            IsLevelCompleteUp && Contains(levelCompleteReplayButton, screenPos);

        public bool IsPointerOverLevelCompleteLevelsButton(Vector2 screenPos) =>
            IsLevelCompleteUp && Contains(levelCompleteLevelsButton, screenPos);

        public bool IsPointerOverLevelCompleteMenuButton(Vector2 screenPos) =>
            IsLevelCompleteUp && Contains(levelCompleteMenuButton, screenPos);

        // ----------------------------------------------------------- game over

        public void HideGameOver()
        {
            if (gameOverCanvasGroup != null)
            {
                gameOverCanvasGroup.alpha = 0f;
                gameOverCanvasGroup.interactable = false;
                gameOverCanvasGroup.blocksRaycasts = false;
            }
            gameOverPanel.SetActive(false);
            if (IsTitleUp) return;
            SetInGameButtons(true);
            if (playHud != null) playHud.SetActive(true);
        }

        /// <param name="who">Who crashed, e.g. "Çoban ile tavuk çarpıştı".</param>
        /// <param name="victim">Knocked-out sprite for the medallion; null keeps the current one.</param>
        public void ShowGameOver(string who, int placed, int total, int level, Sprite victim)
        {
            gameOverPanel.SetActive(true);
            // The card carries its own numbers and ways out; the play HUD and the
            // corner buttons would only show through the veil around it.
            SetInGameButtons(false);
            if (playHud != null) playHud.SetActive(false);

            gameOverBody.text = who;
            if (gameOverPlaced != null) gameOverPlaced.text = $"{placed} / {total}";
            if (gameOverLevel != null) gameOverLevel.text = level.ToString();
            if (gameOverVictim != null && victim != null) gameOverVictim.sprite = victim;

            if (gameOverCanvasGroup != null)
                StartCoroutine(AnimatePanelIn(gameOverCanvasGroup, gameOverPanel.GetComponent<RectTransform>()));
        }

        public void ToggleSound()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.ToggleSound();
                UpdateSoundIcon();
            }
        }

        public bool IsPointerOverSoundButton(Vector2 screenPos)
        {
            if (soundButtonImage == null || !soundButtonImage.gameObject.activeInHierarchy) return false;
            return RectTransformUtility.RectangleContainsScreenPoint(soundButtonImage.rectTransform, screenPos, null);
        }

        public void UpdateSoundIcon()
        {
            if (AudioManager.Instance == null) return;

            bool muted = AudioManager.Instance.IsMuted;
            if (soundButtonImage != null)
                soundButtonImage.sprite = muted ? soundOffSprite : soundOnSprite;
            if (titleSoundIcon != null)
                titleSoundIcon.sprite = muted ? titleSoundOffSprite : titleSoundOnSprite;
        }

        // ----------------------------------------------------------- level select

        [Header("Level Select")]
        [SerializeField] UnityEngine.UI.Image menuButtonImage;
        [SerializeField] GameObject levelSelectPanel;
        [SerializeField] UnityEngine.UI.Image[] levelButtonImages;
        [SerializeField] TMP_Text[] levelButtonTexts;
        [SerializeField] Color unlockedColor = Color.white;
        [SerializeField] Color lockedColor = new Color(0.3f, 0.3f, 0.3f, 0.8f);
        [Tooltip("Painted tiles; when set they replace the tint above.")]
        [SerializeField] Sprite levelOpenSprite;
        [SerializeField] Sprite levelLockedSprite;
        [SerializeField] Material levelOpenText;
        [SerializeField] Material levelLockedText;
        [SerializeField] Color levelOpenTextColor = new Color32(0xff, 0xf8, 0xdc, 0xff);
        [SerializeField] Color levelLockedTextColor = new Color32(0xf0, 0xd4, 0xa5, 0xff);
        [Tooltip("Three per level, left to right: the stars that level earned.")]
        [SerializeField] UnityEngine.UI.Image[] levelStars;
        [SerializeField] float levelStarSpacing = 35.5f;
        [Tooltip("Page arrows under the board: one page is one tile per level.")]
        [SerializeField] RectTransform levelPrevButton;
        [SerializeField] RectTransform levelNextButton;
        [Tooltip("\"2 / 3\" between the arrows.")]
        [SerializeField] TMP_Text levelPageText;

        int levelPage;
        int levelSelectBest;

        public bool IsLevelSelectActive => levelSelectPanel != null && levelSelectPanel.activeInHierarchy;

        int LevelsPerPage => levelButtonImages != null && levelButtonImages.Length > 0 ? levelButtonImages.Length : 1;
        /// <summary>The last page with an unlocked level on it.</summary>
        int LastLevelPage => levelSelectBest / LevelsPerPage;

        /// <summary>Opens level select on the page with the furthest unlocked level.</summary>
        public void ShowLevelSelect(int bestLevel)
        {
            if (levelSelectPanel == null) return;
            levelSelectPanel.SetActive(true);
            if (playHud != null) playHud.SetActive(false);

            levelSelectBest = Mathf.Max(0, bestLevel);
            levelPage = LastLevelPage;
            ShowLevelPage();
        }

        /// <summary>Flips a page; delta is -1 or +1.</summary>
        public void ChangeLevelPage(int delta)
        {
            int page = Mathf.Clamp(levelPage + delta, 0, LastLevelPage);
            if (page == levelPage) return;
            TriggerButtonTap(delta < 0 ? levelPrevButton : levelNextButton);
            levelPage = page;
            ShowLevelPage();
        }

        /// <summary>-1 or +1 for a tap on a page arrow, 0 otherwise.</summary>
        public int GetClickedLevelPageArrow(Vector2 screenPos)
        {
            if (!IsLevelSelectActive) return 0;
            if (Contains(levelPrevButton, screenPos)) return -1;
            if (Contains(levelNextButton, screenPos)) return 1;
            return 0;
        }

        void ShowLevelPage()
        {
            int first = levelPage * LevelsPerPage;

            if (levelButtonImages != null && levelButtonTexts != null)
            {
                bool painted = levelOpenSprite != null && levelLockedSprite != null;
                for (int i = 0; i < levelButtonImages.Length; i++)
                {
                    int level = first + i;
                    bool unlocked = level <= levelSelectBest;
                    if (i < levelButtonTexts.Length && levelButtonTexts[i] != null)
                        levelButtonTexts[i].text = (level + 1).ToString();
                    if (painted)
                    {
                        ShowLevelTile(i, unlocked, unlocked ? LevelProgress.StarsFor(level, levelSelectBest) : 0);
                        continue;
                    }
                    if (levelButtonImages[i] != null)
                        levelButtonImages[i].color = unlocked ? unlockedColor : lockedColor;
                    if (i < levelButtonTexts.Length && levelButtonTexts[i] != null)
                        levelButtonTexts[i].color = unlocked ? Color.white : new Color(1f, 1f, 1f, 0.5f);
                }
            }

            // Only once a second page exists; until then the board is all there is.
            bool paged = LastLevelPage > 0;
            if (levelPrevButton != null) levelPrevButton.gameObject.SetActive(paged && levelPage > 0);
            if (levelNextButton != null) levelNextButton.gameObject.SetActive(paged && levelPage < LastLevelPage);
            if (levelPageText != null)
            {
                levelPageText.gameObject.SetActive(paged);
                levelPageText.text = $"{levelPage + 1} / {LastLevelPage + 1}";
            }
        }

        /// <summary>A green tile with its stars, or a wooden one with a lock.</summary>
        void ShowLevelTile(int i, bool unlocked, int stars)
        {
            if (levelButtonImages[i] != null)
            {
                levelButtonImages[i].sprite = unlocked ? levelOpenSprite : levelLockedSprite;
                levelButtonImages[i].color = Color.white;
            }
            if (i < levelButtonTexts.Length && levelButtonTexts[i] != null)
            {
                TMP_Text t = levelButtonTexts[i];
                Material m = unlocked ? levelOpenText : levelLockedText;
                if (m != null) t.fontSharedMaterial = m;
                t.color = unlocked ? levelOpenTextColor : levelLockedTextColor;
            }
            if (levelStars == null) return;
            for (int k = 0; k < 3; k++)
            {
                int s = i * 3 + k;
                if (s >= levelStars.Length || levelStars[s] == null) continue;
                RectTransform star = levelStars[s].rectTransform;
                bool on = k < stars;
                star.gameObject.SetActive(on);
                if (on)
                    star.anchoredPosition = new Vector2((k - (stars - 1) / 2f) * levelStarSpacing,
                                                        star.anchoredPosition.y);
            }
        }

        public void HideLevelSelect()
        {
            if (levelSelectPanel == null) return;
            levelSelectPanel.SetActive(false);
            if (playHud != null && !IsTitleUp && !IsGameOverUp && !IsLevelCompleteUp) playHud.SetActive(true);
        }

        /// <summary>True for a tap on the dimmed backdrop, outside the level card.</summary>
        public bool IsPointerOutsideLevelCard(Vector2 screenPos)
        {
            if (!IsLevelSelectActive) return false;
            var card = levelSelectPanel.transform.Find("Card") as RectTransform;
            return card != null && !RectTransformUtility.RectangleContainsScreenPoint(card, screenPos, null);
        }

        public bool IsPointerOverMenuButton(Vector2 screenPos)
        {
            if (menuButtonImage == null || !menuButtonImage.gameObject.activeInHierarchy) return false;
            return RectTransformUtility.RectangleContainsScreenPoint(menuButtonImage.rectTransform, screenPos, null);
        }

        public int GetClickedLevelIndex(Vector2 screenPos)
        {
            if (levelButtonImages == null || !IsLevelSelectActive) return -1;
            
            for (int i = 0; i < levelButtonImages.Length; i++)
            {
                if (levelButtonImages[i] != null && RectTransformUtility.RectangleContainsScreenPoint(levelButtonImages[i].rectTransform, screenPos, null))
                {
                    return levelPage * LevelsPerPage + i;
                }
            }
            return -1;
        }

        // ----------------------------------------------------------- mobile buttons

        public bool IsPointerOverRetryButton(Vector2 screenPos)
        {
            if (retryButton == null || !gameOverPanel.activeInHierarchy) return false;
            return RectTransformUtility.RectangleContainsScreenPoint(retryButton, screenPos, null);
        }

        public RectTransform RetryButton => retryButton;
        public RectTransform GameOverLevelsButton => gameOverLevelsButton;
        public RectTransform GameOverMenuButton => gameOverMenuButton;

        bool IsGameOverUp => gameOverPanel != null && gameOverPanel.activeInHierarchy;

        public bool IsPointerOverGameOverLevelsButton(Vector2 screenPos) =>
            IsGameOverUp && Contains(gameOverLevelsButton, screenPos);

        public bool IsPointerOverGameOverMenuButton(Vector2 screenPos) =>
            IsGameOverUp && Contains(gameOverMenuButton, screenPos);

        public bool IsPointerOverNextLevelButton(Vector2 screenPos)
        {
            if (nextLevelButton == null || levelCompletePanel == null || !levelCompletePanel.activeInHierarchy) return false;
            return RectTransformUtility.RectangleContainsScreenPoint(nextLevelButton, screenPos, null);
        }

        /// <summary>Triggers the MobileButton tap animation on the given RectTransform, if it has one.</summary>
        public void TriggerButtonTap(RectTransform button)
        {
            if (button == null) return;
            var mb = button.GetComponent<MobileButton>();
            if (mb != null) mb.Tap();
        }

        // ----------------------------------------------------------- panel animation

        /// <summary>Fade + scale entrance animation for overlay panels.</summary>
        IEnumerator AnimatePanelIn(CanvasGroup group, RectTransform panelRect)
        {
            if (group == null) yield break;

            const float duration = 0.3f;
            Vector3 targetScale = Vector3.one;

            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            if (panelRect != null) panelRect.localScale = Vector3.one * 0.85f;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Ease-out cubic
                float ease = 1f - (1f - t) * (1f - t) * (1f - t);

                group.alpha = ease;
                if (panelRect != null)
                    panelRect.localScale = Vector3.LerpUnclamped(Vector3.one * 0.85f, targetScale, ease);

                yield return null;
            }

            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
            if (panelRect != null) panelRect.localScale = targetScale;
        }
    }
}
