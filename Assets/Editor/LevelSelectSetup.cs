using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static SheepCircle.EditorTools.TitleScreenSetup;

namespace SheepCircle.EditorTools
{
    /// <summary>
    /// Builds the level select screen into the LevelSelectPanel of the open scene
    /// from the painted pieces in Assets/Art/levels (cut by
    /// ArtSource/make_levels_art.py): the meadow, the wooden board with its
    /// ANA MENÜ ribbon and fifteen tiles. Each tile is green with the stars its
    /// level earned, or wooden with a lock; HUD.ShowLevelSelect picks which.
    /// Under the board, page arrows (ArtSource/make_level_arrows.py) and
    /// "2 / 3" flip through the levels fifteen at a time, once there are more.
    ///
    /// Built once per layout version; bump RootName to roll out a change.
    /// </summary>
    public static class LevelSelectSetup
    {
        const string RootName = "LevelSelect_v3";
        const string Dir = "levels/";
        const string BackgroundPath = "Assets/Art/" + Dir + "lv_background.jpg";
        const string OpenTextPath = "Assets/Art/" + Dir + "lv_number_open.mat";
        const string LockedTextPath = "Assets/Art/" + Dir + "lv_number_locked.mat";

        static readonly Color Meadow = new Color32(0x9c, 0xc2, 0x4f, 0xff);
        static readonly Color OpenOutline = new Color32(0x2c, 0x62, 0x1f, 0xff);
        static readonly Color LockedOutline = new Color32(0x4e, 0x2a, 0x14, 0xff);
        static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        // Everything was painted on one 2000x1857 frame. The board is 1040 units
        // wide on the 1080 canvas, so a frame pixel is 0.5553 units; positions
        // below are frame pixels measured from the board's middle (1011.5, 961.5).
        const float Scale = 1040f / 1873f;
        const float BoardX = 1011.5f, BoardY = 961.5f;
        static readonly float[] Columns = { 386f, 699f, 1011.5f, 1324f, 1637f };
        static readonly float[] Rows = { 691f, 1091f, 1485f };

        [MenuItem("SheepCircle/Seviye Ekranini Yeniden Kur")]
        public static void BuildAndSave()
        {
            var hud = Object.FindFirstObjectByType<HUD>();
            if (!Build(hud))
            {
                Debug.LogError("Sheep Circle: level select not built. Open Game.unity first.");
                return;
            }
            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
            EditorSceneManager.SaveScene(hud.gameObject.scene);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Builds the screen if the scene does not have this version yet.</summary>
        /// <returns>True when the scene was changed.</returns>
        public static bool Ensure(HUD hud)
        {
            Transform panel = hud != null ? hud.transform.Find("LevelSelectPanel") : null;
            if (panel == null || panel.Find(RootName) != null) return false;
            return Build(hud);
        }

        static Vector2 OnBoard(float x, float y) => new Vector2((x - BoardX) * Scale, (BoardY - y) * Scale);

        static bool Build(HUD hud)
        {
            Transform panel = hud != null ? hud.transform.Find("LevelSelectPanel") : null;
            if (panel == null) return false;

            foreach (string piece in new[] { "lv_board", "lv_ribbon", "lv_tile_open", "lv_tile_locked", "lv_arrow_prev", "lv_arrow_next" })
                Import(Dir + piece, Vector4.zero);

            Sprite bg = LoadPicture(BackgroundPath), board = Load(Dir + "lv_board"), ribbon = Load(Dir + "lv_ribbon"),
                   open = Load(Dir + "lv_tile_open"), locked = Load(Dir + "lv_tile_locked"), star = Load("score_star"),
                   prev = Load(Dir + "lv_arrow_prev"), next = Load(Dir + "lv_arrow_next");

            foreach (Sprite s in new[] { bg, board, ribbon, open, locked, star, prev, next })
            {
                if (s == null)
                {
                    Debug.LogWarning("Sheep Circle: level select art missing in Assets/Art/levels, screen left as it was.");
                    return false;
                }
            }

            var font = TMP_Settings.defaultFontAsset;
            Material openText = NumberMaterial(OpenTextPath, font, OpenOutline);
            Material lockedText = NumberMaterial(LockedTextPath, font, LockedOutline);

            for (int i = panel.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(panel.GetChild(i).gameObject);

            if (panel.TryGetComponent(out Image fallback)) fallback.color = Meadow;

            // The version marker; empty.
            new GameObject(RootName, typeof(RectTransform)).transform.SetParent(panel, false);

            // ---------------------------------------------------- meadow

            Image meadow = Picture("Background", panel, bg, Color.white);
            meadow.rectTransform.Place(Middle, Vector2.zero, new Vector2(bg.rect.width, bg.rect.height) * Scale);
            var fit = meadow.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = bg.rect.width / bg.rect.height;

            // ---------------------------------------------------- board and ribbon

            // HUD finds the board by the name "Card": a tap outside it closes the screen.
            // Crop box (71, 70, 1952, 1853); the whole group, ribbon included, is centred.
            Image card = Picture("Card", panel, board, Color.white);
            // The group's middle is frame y 943, 18.5 pixels above the board's.
            card.rectTransform.Place(Middle, new Vector2(0f, (943f - BoardY) * Scale),
                                     new Vector2(1881f, 1783f) * Scale);

            Picture("Ribbon", card.transform, ribbon, Color.white).rectTransform
                .Place(Middle, OnBoard(1010.5f, 253f), new Vector2(1137f, 440f) * Scale);

            // ---------------------------------------------------- tiles

            const int count = 15;
            var tiles = new Image[count];
            var numbers = new TextMeshProUGUI[count];
            var stars = new Image[count * 3];
            // A tile sprite is 300x330, its middle 17 pixels above the sprite's.
            var tileSize = new Vector2(300f, 330f) * Scale;
            float drop = 17f * Scale;

            for (int i = 0; i < count; i++)
            {
                Vector2 slot = OnBoard(Columns[i % 5], Rows[i / 5]);
                Image tile = Picture($"LevelBtn_{i}", card.transform, i == 0 ? open : locked, Color.white);
                tile.rectTransform.Place(Middle, slot - new Vector2(0f, drop), tileSize);
                GameSceneBuilder.SetMobileButtonDefaults(tile.gameObject.AddComponent<MobileButton>());
                tiles[i] = tile;

                TextMeshProUGUI n = Text($"LevelTxt_{i}", tile.transform, (i + 1).ToString(), 86f, Color.white);
                n.fontStyle &= ~FontStyles.Bold;
                n.fontSharedMaterial = i == 0 ? openText : lockedText;
                n.rectTransform.Place(Middle, new Vector2(0f, drop - 3.5f), new Vector2(150f, 110f));
                // Three digits from level 100 on: shrink rather than spill.
                n.enableAutoSizing = true;
                n.fontSizeMin = 50f;
                n.fontSizeMax = 86f;
                numbers[i] = n;

                for (int k = 0; k < 3; k++)
                {
                    Image s = Picture($"Star_{k}", tile.transform, star, Color.white);
                    s.preserveAspect = true;
                    s.rectTransform.Place(Middle, new Vector2((k - 1) * 35.5f, drop - 147f * Scale), new Vector2(38f, 38f));
                    s.gameObject.SetActive(false);
                    stars[i * 3 + k] = s;
                }
            }

            // ---------------------------------------------------- page arrows

            // Under the board, whose bottom edge is 505 units below the middle.
            const float arrowsY = -615f;
            var arrowSize = new Vector2(150f, 150f * 306f / 289f);
            Image prevButton = Picture("PrevPage", panel, prev, Color.white);
            prevButton.rectTransform.Place(Middle, new Vector2(-190f, arrowsY), arrowSize);
            GameSceneBuilder.SetMobileButtonDefaults(prevButton.gameObject.AddComponent<MobileButton>());
            Image nextButton = Picture("NextPage", panel, next, Color.white);
            nextButton.rectTransform.Place(Middle, new Vector2(190f, arrowsY), arrowSize);
            GameSceneBuilder.SetMobileButtonDefaults(nextButton.gameObject.AddComponent<MobileButton>());

            TextMeshProUGUI page = Text("PageText", panel, "1 / 1", 64f, Color.white);
            page.fontStyle &= ~FontStyles.Bold;
            page.fontSharedMaterial = openText;
            page.rectTransform.Place(Middle, new Vector2(0f, arrowsY), new Vector2(230f, 100f));
            prevButton.gameObject.SetActive(false);
            nextButton.gameObject.SetActive(false);
            page.gameObject.SetActive(false);

            var so = new SerializedObject(hud);
            Assign(so.FindProperty("levelButtonImages"), tiles);
            Assign(so.FindProperty("levelButtonTexts"), numbers);
            Assign(so.FindProperty("levelStars"), stars);
            so.FindProperty("levelOpenSprite").objectReferenceValue = open;
            so.FindProperty("levelLockedSprite").objectReferenceValue = locked;
            so.FindProperty("levelOpenText").objectReferenceValue = openText;
            so.FindProperty("levelLockedText").objectReferenceValue = lockedText;
            so.FindProperty("levelStarSpacing").floatValue = 35.5f;
            so.FindProperty("levelPrevButton").objectReferenceValue = prevButton.rectTransform;
            so.FindProperty("levelNextButton").objectReferenceValue = nextButton.rectTransform;
            so.FindProperty("levelPageText").objectReferenceValue = page;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        static void Assign(SerializedProperty array, Object[] items)
        {
            array.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        /// <summary>The tile numbers: the font's face, with a thick outline in
        /// the tile's dark colour, like the painted numbers.</summary>
        static Material NumberMaterial(string path, TMP_FontAsset font, Color outline)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(font.material) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(m, path);
            }
            m.EnableKeyword("OUTLINE_ON");
            m.SetColor("_OutlineColor", outline);
            m.SetFloat("_OutlineWidth", 0.26f);
            m.SetFloat("_FaceDilate", 0.26f);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
