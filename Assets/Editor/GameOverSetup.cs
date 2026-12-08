using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static SheepCircle.EditorTools.TitleScreenSetup;

namespace SheepCircle.EditorTools
{
    /// <summary>
    /// Builds the game-over card into the GameOver panel of the open scene from
    /// the painted pieces in Assets/Art/gameover (cut by
    /// ArtSource/make_gameover_art.py): a gold medallion holding the knocked-out
    /// animal, the TOSLADILAR! ribbon, who crashed, the placed and level numbers
    /// on the card's drawn tiles, the TEKRAR DENE button and, under the card,
    /// buttons for level select and the title screen.
    ///
    /// The group is centred on the screen, so it sits the same on any height.
    ///
    /// Built once per layout version, like <see cref="TitleScreenSetup"/>.
    /// </summary>
    public static class GameOverSetup
    {
        const string RootName = "GameOverCard_v4";
        const string Dir = "gameover/";

        static readonly Color Brown = new Color32(0x4a, 0x2a, 0x17, 0xff);
        static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        [MenuItem("SheepCircle/Oyun Sonu Kartini Yeniden Kur")]
        public static void BuildAndSave()
        {
            var hud = Object.FindFirstObjectByType<HUD>();
            if (!Build(hud))
            {
                Debug.LogError("Sheep Circle: game-over card not built. Open Game.unity first.");
                return;
            }

            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
            EditorSceneManager.SaveScene(hud.gameObject.scene);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Builds the card if the scene does not have this version yet.</summary>
        /// <returns>True when the scene was changed.</returns>
        public static bool Ensure(HUD hud)
        {
            Transform panel = hud != null ? hud.transform.Find("GameOver") : null;
            if (panel == null || panel.Find(RootName) != null) return false;
            return Build(hud);
        }

        static bool Build(HUD hud)
        {
            Transform panel = hud != null ? hud.transform.Find("GameOver") : null;
            if (panel == null) return false;

            foreach (string piece in new[] { "go_card", "go_retry", "go_ribbon", "go_medal", "go_chip_home" })
                Import(Dir + piece, Vector4.zero);

            // Board sprites (burst, stars, the KO animals) keep their own import:
            // they draw at a fixed world size on the board.
            Sprite card = Load(Dir + "go_card"), retryArt = Load(Dir + "go_retry"),
                   ribbon = Load(Dir + "go_ribbon"), medal = Load(Dir + "go_medal"),
                   home = Load(Dir + "go_chip_home"), levels = Load("title/title_chip_levels"),
                   burst = Load("crash_burst"), stars = Load("dizzy_stars"), victim = Load("chicken_ko");

            foreach (Sprite s in new[] { card, retryArt, ribbon, medal, home, levels, burst, stars, victim })
            {
                if (s == null)
                {
                    Debug.LogWarning("Sheep Circle: game-over art missing in Assets/Art, card left as it was.");
                    return false;
                }
            }

            for (int i = panel.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(panel.GetChild(i).gameObject);

            var root = new GameObject(RootName, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(panel, false);
            root.Place(Middle, Vector2.zero, new Vector2(1080f, 1800f));

            // ---------------------------------------------------- card

            Picture("Card", root, card, Color.white).rectTransform
                .Place(Middle, InFrame(161f, 400f, 1077f, 1591f), FrameSize(161f, 400f, 1077f, 1591f));

            // ---------------------------------------------------- medallion

            // Its face is empty: the game puts whoever fell over on it.
            Image coin = Picture("Medallion", root, medal, Color.white);
            coin.rectTransform.Place(Middle, new Vector2(0f, 598f), new Vector2(745f, 781f) * MedalScale);

            var face = new Vector2(0f, -18.5f * MedalScale);   // the face sits below the crop's middle
            float faceSize = 2f * 291f * MedalScale;

            Picture("Burst", coin.transform, burst, new Color(1f, 1f, 1f, 0.5f)).rectTransform
                .Place(Middle, face, Vector2.one * faceSize * 0.92f);

            Image ko = Picture("Victim", coin.transform, victim, Color.white);
            ko.preserveAspect = true;
            ko.rectTransform.Place(Middle, face + new Vector2(0f, -14f), Vector2.one * faceSize * 0.8f);

            Picture("Stars", coin.transform, stars, Color.white).rectTransform
                .Place(Middle, face + new Vector2(0f, 92f), new Vector2(150f, 150f));

            // ---------------------------------------------------- ribbon, text, tiles, button

            Picture("Ribbon", root, ribbon, Color.white).rectTransform
                .Place(Middle, InFrame(114f, 530f, 1128f, 811f), FrameSize(114f, 530f, 1128f, 811f));

            TextMeshProUGUI who = Label("Who", root, "", 50f, Brown);
            who.rectTransform.Place(Middle, new Vector2(0f, 91f), new Vector2(720f, 80f));
            who.enableAutoSizing = true;
            who.fontSizeMin = 34f;
            who.fontSizeMax = 50f;

            // The card has the tiles and their captions drawn on; the numbers go in.
            TextMeshProUGUI placed = TileValue("PlacedValue", root, -166.7f);
            TextMeshProUGUI level = TileValue("LevelValue", root, 166.7f);

            Image retry = Picture("RetryButton", root, retryArt, Color.white);
            retry.rectTransform.Place(Middle, InFrame(245f, 1223f, 992f, 1515f), FrameSize(245f, 1223f, 992f, 1515f));
            GameSceneBuilder.SetMobileButtonDefaults(retry.gameObject.AddComponent<MobileButton>());

            // ---------------------------------------------------- under the card

            Image levelsButton = Chip("LevelsButton", root, levels, -105.5f);
            Image menuButton = Chip("MenuButton", root, home, 105.5f);

            var so = new SerializedObject(hud);
            so.FindProperty("gameOverTitle").objectReferenceValue = null;   // drawn on the ribbon
            so.FindProperty("gameOverBody").objectReferenceValue = who;
            so.FindProperty("retryButton").objectReferenceValue = retry.rectTransform;
            so.FindProperty("gameOverPlaced").objectReferenceValue = placed;
            so.FindProperty("gameOverLevel").objectReferenceValue = level;
            so.FindProperty("gameOverVictim").objectReferenceValue = ko;
            so.FindProperty("gameOverLevelsButton").objectReferenceValue = levelsButton.rectTransform;
            so.FindProperty("gameOverMenuButton").objectReferenceValue = menuButton.rectTransform;
            so.ApplyModifiedPropertiesWithoutUndo();

            return true;
        }

        // ------------------------------------------------------------ layout

        // Card, ribbon and button were painted on one 1238x2000 frame; boxes are
        // (left, top, right, bottom) there, as ArtSource/make_gameover_art.py cut
        // them (see ArtSource/gameover_layout.txt). The card's middle, (619, 995.5),
        // sits 4.5 units above the screen's middle, 0.867 units to a pixel.
        const float FrameScale = 0.867f, FrameX = 619f, FrameY = 995.5f, CardLift = 4.5f;

        // The medallion is drawn bigger than the mockup shows it: its 735 pixel
        // ring is 410 units wide on the card.
        const float MedalScale = 410f / 735f;

        static Vector2 InFrame(float x0, float y0, float x1, float y1) =>
            new Vector2(((x0 + x1) / 2f - FrameX) * FrameScale, CardLift - ((y0 + y1) / 2f - FrameY) * FrameScale);

        static Vector2 FrameSize(float x0, float y0, float x1, float y1) =>
            new Vector2(x1 - x0, y1 - y0) * FrameScale;

        /// <summary>Text in the bold face itself; a faux bold on top would smear it.</summary>
        static TextMeshProUGUI Label(string name, Transform parent, string value, float size, Color color)
        {
            TextMeshProUGUI t = Text(name, parent, value, size, color);
            t.fontStyle &= ~FontStyles.Bold;
            return t;
        }

        /// <summary>The big number in the lower half of a drawn tile.</summary>
        static TextMeshProUGUI TileValue(string name, Transform parent, float x)
        {
            TextMeshProUGUI number = Label(name, parent, "0", 72f, Brown);
            number.rectTransform.Place(Middle, new Vector2(x, -90.4f), new Vector2(270f, 90f));
            number.enableAutoSizing = true;
            number.fontSizeMin = 40f;
            number.fontSizeMax = 72f;
            return number;
        }

        /// <summary>A painted square button under the card.</summary>
        static Image Chip(string name, Transform parent, Sprite sprite, float x)
        {
            Image chip = Picture(name, parent, sprite, Color.white);
            chip.preserveAspect = true;
            chip.rectTransform.Place(Middle, new Vector2(x, -633f), new Vector2(151f, 155f));
            GameSceneBuilder.SetMobileButtonDefaults(chip.gameObject.AddComponent<MobileButton>());
            return chip;
        }
    }
}
