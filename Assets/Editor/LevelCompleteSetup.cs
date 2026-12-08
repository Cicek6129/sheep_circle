using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static SheepCircle.EditorTools.TitleScreenSetup;

namespace SheepCircle.EditorTools
{
    /// <summary>
    /// Builds the level-complete card into the LevelComplete panel of the open
    /// scene, the twin of the game-over card: three stars in an arc over a ribbon
    /// reading TAMAMLANDI!, the cream card with two stat tiles (placed, perfect)
    /// and the SONRAKİ button, and under it buttons to replay, pick a level or go
    /// to the title screen.
    ///
    /// Drawn on a 390x844 phone like the game-over card: every number is that
    /// drawing times 2.77, measured from the same middle point (y 448).
    /// Built once per layout version; bump RootName to roll out a change.
    /// </summary>
    public static class LevelCompleteSetup
    {
        const string RootName = "LevelCompleteCard_v1";

        static readonly Color Brown = new Color32(0x4a, 0x2a, 0x17, 0xff);
        static readonly Color SoftBrown = new Color32(0x6b, 0x4a, 0x33, 0xff);
        static readonly Color Veil = new Color32(0x14, 0x1e, 0x14, 0x8c);
        static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        [MenuItem("SheepCircle/Seviye Sonu Kartini Yeniden Kur")]
        public static void BuildAndSave()
        {
            var hud = Object.FindFirstObjectByType<HUD>();
            if (!Build(hud))
            {
                Debug.LogError("Sheep Circle: level-complete card not built. Open Game.unity first.");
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
            Transform panel = hud != null ? hud.transform.Find("LevelComplete") : null;
            if (panel == null || panel.Find(RootName) != null) return false;
            return Build(hud);
        }

        static bool Build(HUD hud)
        {
            Transform panel = hud != null ? hud.transform.Find("LevelComplete") : null;
            if (panel == null) return false;

            Import("ui_card", new Vector4(100f, 122f, 100f, 100f));
            Import("ui_tile", new Vector4(56f, 56f, 56f, 56f));
            Import("ui_sparkle", Vector4.zero);
            Import("ribbon_banner", Vector4.zero);

            Sprite card = Load("ui_card"), tile = Load("ui_tile"), ribbon = Load("ribbon_banner"),
                   star = Load("score_star"), sparkle = Load("ui_sparkle"), green = Load("button_green"),
                   chip = Load("ui_chip"), levels = Load("ui_icon_levels"), home = Load("ui_icon_home");
            Sprite replay = ReplayIcon();

            foreach (Sprite s in new[] { card, tile, ribbon, star, sparkle, green, chip, levels, home, replay })
            {
                if (s == null)
                {
                    Debug.LogWarning("Sheep Circle: level-complete art missing in Assets/Art, card left as it was.");
                    return false;
                }
            }

            for (int i = panel.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(panel.GetChild(i).gameObject);

            if (panel.GetComponent<Image>() is Image veil) veil.color = Veil;

            var root = new GameObject(RootName, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(panel, false);
            root.Place(Middle, Vector2.zero, new Vector2(1080f, 1800f));

            // ---------------------------------------------------- card

            Image body = Picture("Card", root, card, Color.white);
            body.type = Image.Type.Sliced;
            body.rectTransform.Place(Middle, new Vector2(0f, -52.6f), new Vector2(914f, 1136f));

            TextMeshProUGUI subtitle = Label("Subtitle", root, "Seviye 1 tamamlandı", 55f, Brown);
            subtitle.rectTransform.Place(Middle, new Vector2(0f, 105f), new Vector2(860f, 80f));

            TextMeshProUGUI placed = StatTile("PlacedTile", root, tile, -194f, "YERLEŞEN", "0 / 0");
            TextMeshProUGUI perfect = StatTile("PerfectTile", root, tile, 194f, "MÜKEMMEL", "0");

            Image next = Picture("NextLevelButton", root, green, Color.white);
            next.rectTransform.Place(Middle, new Vector2(0f, -385f), new Vector2(748f, 288f));
            GameSceneBuilder.SetMobileButtonDefaults(next.gameObject.AddComponent<MobileButton>());

            TextMeshProUGUI nextLabel = Label("Label", next.transform, "SONRAKİ", 90f, Color.white);
            nextLabel.rectTransform.Place(Middle, new Vector2(0f, 14f), new Vector2(600f, 120f));
            nextLabel.fontSharedMaterial = ButtonTextMaterial(nextLabel.font);

            // ---------------------------------------------------- stars, sparkles and ribbon

            foreach (var (x, y, size) in new[] { (-338f, 878f, 72f), (338f, 845f, 61f), (-50f, 1000f, 50f), (396f, 593f, 44f) })
                Picture("Sparkle", root, sparkle, Color.white).rectTransform.Place(Middle, new Vector2(x, y), new Vector2(size, size));

            var starImages = new Image[3];
            var starSpots = new[] { (-252f, 653.7f, 288f, 14f), (0f, 778f, 371f, 0f), (252f, 653.7f, 288f, -14f) };
            for (int i = 0; i < 3; i++)
            {
                var (x, y, size, tilt) = starSpots[i];
                Image s = Picture("Star" + i, root, star, Color.white);
                s.preserveAspect = true;
                s.rectTransform.Place(Middle, new Vector2(x, y), new Vector2(size, size));
                s.rectTransform.localEulerAngles = new Vector3(0f, 0f, tilt);
                starImages[i] = s;
            }

            Image band = Picture("Ribbon", root, ribbon, Color.white);
            band.rectTransform.Place(Middle, new Vector2(0f, 295f), new Vector2(1025f, 285f));

            TextMeshProUGUI title = Label("RibbonText", band.transform, "TAMAMLANDI!", 83f, Brown);
            title.rectTransform.Place(Middle, new Vector2(0f, 16.6f), new Vector2(760f, 120f));
            title.characterSpacing = 3f;

            // ---------------------------------------------------- under the card

            Image replayButton = Chip("ReplayButton", root, chip, replay, -244f);
            Image levelsButton = Chip("LevelsButton", root, chip, levels, 0f);
            Image menuButton = Chip("MenuButton", root, chip, home, 244f);

            var so = new SerializedObject(hud);
            so.FindProperty("levelCompleteTitle").objectReferenceValue = subtitle;
            so.FindProperty("nextLevelButton").objectReferenceValue = next.rectTransform;
            so.FindProperty("levelCompletePlaced").objectReferenceValue = placed;
            so.FindProperty("levelCompletePerfect").objectReferenceValue = perfect;
            so.FindProperty("levelCompleteReplayButton").objectReferenceValue = replayButton.rectTransform;
            so.FindProperty("levelCompleteLevelsButton").objectReferenceValue = levelsButton.rectTransform;
            so.FindProperty("levelCompleteMenuButton").objectReferenceValue = menuButton.rectTransform;
            SerializedProperty stars = so.FindProperty("stars");
            stars.arraySize = 3;
            for (int i = 0; i < 3; i++) stars.GetArrayElementAtIndex(i).objectReferenceValue = starImages[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            return true;
        }

        /// <summary>Text in the bold face itself; a faux bold on top would smear it.</summary>
        static TextMeshProUGUI Label(string name, Transform parent, string value, float size, Color color)
        {
            TextMeshProUGUI t = Text(name, parent, value, size, color);
            t.fontStyle &= ~FontStyles.Bold;
            return t;
        }

        static TextMeshProUGUI StatTile(string name, Transform parent, Sprite sprite, float x, string caption, string value)
        {
            Image tile = Picture(name, parent, sprite, Color.white);
            tile.type = Image.Type.Sliced;
            tile.rectTransform.Place(Middle, new Vector2(x, -77.6f), new Vector2(360f, 205f));

            TextMeshProUGUI label = Label("Caption", tile.transform, caption, 36f, SoftBrown);
            label.rectTransform.Place(Middle, new Vector2(0f, 55f), new Vector2(320f, 50f));
            label.characterSpacing = 6f;

            TextMeshProUGUI number = Label("Value", tile.transform, value, 78f, Brown);
            number.rectTransform.Place(Middle, new Vector2(0f, -17f), new Vector2(320f, 100f));
            return number;
        }

        static Image Chip(string name, Transform parent, Sprite plate, Sprite icon, float x)
        {
            Image chip = Picture(name, parent, plate, Color.white);
            chip.type = Image.Type.Sliced;
            chip.rectTransform.Place(Middle, new Vector2(x, -776f), new Vector2(177f, 189f));
            GameSceneBuilder.SetMobileButtonDefaults(chip.gameObject.AddComponent<MobileButton>());

            Picture("Icon", chip.transform, icon, Color.white).rectTransform
                .Place(Middle, new Vector2(0f, 6f), new Vector2(82f, 82f));
            return chip;
        }

        /// <summary>The brown circular arrow, drawn like the other chip icons.</summary>
        static Sprite ReplayIcon()
        {
            Import("ui_icon_replay", Vector4.zero);
            return Load("ui_icon_replay");
        }
    }
}
