using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static SheepCircle.EditorTools.TitleScreenSetup;

namespace SheepCircle.EditorTools
{
    /// <summary>
    /// Builds the game-over card into the GameOver panel of the open scene: a gold
    /// medallion holding the knocked-out animal, a ribbon reading TOSLADILAR!, who
    /// crashed, two stat tiles (placed, level), the retry button and, under the
    /// card, buttons for level select and the title screen.
    ///
    /// The layout was drawn on a 390x844 phone; every number here is that drawing
    /// times 2.77, measured from the middle of the whole group so it sits centred
    /// on any screen height.
    ///
    /// Built once per layout version, like <see cref="TitleScreenSetup"/>.
    /// </summary>
    public static class GameOverSetup
    {
        const string RootName = "GameOverCard_v3";

        static readonly Color Brown = new Color32(0x4a, 0x2a, 0x17, 0xff);
        static readonly Color SoftBrown = new Color32(0x6b, 0x4a, 0x33, 0xff);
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

            Import("ui_card", new Vector4(100f, 122f, 100f, 100f));   // left, bottom, right, top
            Import("ui_tile", new Vector4(56f, 56f, 56f, 56f));
            Import("ui_medallion", Vector4.zero);
            Import("ui_icon_home", Vector4.zero);
            Import("ribbon_banner", Vector4.zero);

            // Board sprites (burst, stars, the KO animals) keep their own import:
            // they draw at a fixed world size on the board.
            Sprite card = Load("ui_card"), tile = Load("ui_tile"), medallion = Load("ui_medallion"),
                   ribbon = Load("ribbon_banner"), burst = Load("crash_burst"), stars = Load("dizzy_stars"),
                   victim = Load("chicken_ko"), green = Load("button_green"), chip = Load("ui_chip"),
                   levels = Load("ui_icon_levels"), home = Load("ui_icon_home");

            foreach (Sprite s in new[] { card, tile, medallion, ribbon, burst, stars, victim, green,
                                         chip, levels, home })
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

            Image body = Picture("Card", root, card, Color.white);
            body.type = Image.Type.Sliced;
            body.rectTransform.Place(Middle, new Vector2(0f, -38.7f), new Vector2(914f, 1185f));

            TextMeshProUGUI who = Text("Who", root, "", 53f, Brown);
            who.rectTransform.Place(Middle, new Vector2(0f, 58f), new Vector2(860f, 80f));

            TextMeshProUGUI placed = StatTile("PlacedTile", root, tile, -194f, "YERLEŞEN", "0 / 0");
            TextMeshProUGUI level = StatTile("LevelTile", root, tile, 194f, "SEVİYE", "1");

            Image retry = Picture("RetryButton", root, green, Color.white);
            retry.rectTransform.Place(Middle, new Vector2(0f, -413f), new Vector2(748f, 288f));
            GameSceneBuilder.SetMobileButtonDefaults(retry.gameObject.AddComponent<MobileButton>());

            TextMeshProUGUI retryLabel = Text("Label", retry.transform, "TEKRAR DENE", 74f, Color.white);
            // One line only: the scene setup turns wrapping on for big text, and
            // with room for two lines it breaks the label instead of shrinking it.
            retryLabel.rectTransform.Place(Middle, new Vector2(0f, 14f), new Vector2(600f, 110f));
            retryLabel.fontSharedMaterial = ButtonTextMaterial(retryLabel.font);

            // ---------------------------------------------------- medallion and ribbon

            Image coin = Picture("Medallion", root, medallion, Color.white);
            coin.rectTransform.Place(Middle, new Vector2(0f, 628.8f), new Vector2(482f, 482f));

            Picture("Burst", coin.transform, burst, new Color(1f, 1f, 1f, 0.55f)).rectTransform
                .Place(Middle, Vector2.zero, new Vector2(416f, 416f));

            Image ko = Picture("Victim", coin.transform, victim, Color.white);
            ko.preserveAspect = true;
            ko.rectTransform.Place(Middle, new Vector2(0f, -33f), new Vector2(305f, 305f));

            Picture("Stars", root, stars, Color.white).rectTransform
                .Place(Middle, new Vector2(0f, 784f), new Vector2(249f, 249f));

            Image band = Picture("Ribbon", root, ribbon, Color.white);
            band.rectTransform.Place(Middle, new Vector2(0f, 289.5f), new Vector2(1025f, 285f));

            TextMeshProUGUI title = Text("RibbonText", band.transform, "TOSLADILAR!", 83f, Brown);
            title.rectTransform.Place(Middle, new Vector2(0f, 16.6f), new Vector2(760f, 120f));
            title.characterSpacing = 3f;

            // ---------------------------------------------------- under the card

            Image levelsButton = Chip("LevelsButton", root, chip, levels, -122f);
            Image menuButton = Chip("MenuButton", root, chip, home, 122f);

            var so = new SerializedObject(hud);
            so.FindProperty("gameOverTitle").objectReferenceValue = title;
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

        /// <summary>A small label over a big number, on a tan tile.</summary>
        static TextMeshProUGUI StatTile(string name, Transform parent, Sprite sprite, float x,
                                        string caption, string value)
        {
            Image tile = Picture(name, parent, sprite, Color.white);
            tile.type = Image.Type.Sliced;
            tile.rectTransform.Place(Middle, new Vector2(x, -122f), new Vector2(360f, 205f));

            TextMeshProUGUI label = Text("Caption", tile.transform, caption, 36f, SoftBrown);
            label.rectTransform.Place(Middle, new Vector2(0f, 55f), new Vector2(320f, 50f));
            label.characterSpacing = 6f;

            TextMeshProUGUI number = Text("Value", tile.transform, value, 78f, Brown);
            number.rectTransform.Place(Middle, new Vector2(0f, -17f), new Vector2(320f, 100f));
            return number;
        }

        /// <summary>A cream square button with a brown icon under the card.</summary>
        static Image Chip(string name, Transform parent, Sprite plate, Sprite icon, float x)
        {
            // The plate carries a 12 unit drop shadow under its 177 unit face.
            Image chip = Picture(name, parent, plate, Color.white);
            chip.type = Image.Type.Sliced;
            chip.rectTransform.Place(Middle, new Vector2(x, -776f), new Vector2(177f, 189f));
            GameSceneBuilder.SetMobileButtonDefaults(chip.gameObject.AddComponent<MobileButton>());

            Picture("Icon", chip.transform, icon, Color.white).rectTransform
                .Place(Middle, new Vector2(0f, 6f), new Vector2(82f, 82f));
            return chip;
        }
    }
}
