using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SheepCircle.EditorTools
{
    /// <summary>
    /// Builds the title screen into the StartPanel of the open scene from the
    /// painted layers in Assets/Art/title (cut by ArtSource/make_title_art.py):
    /// the meadow with its bunting, the logo, the sheep on the dirt ring, the
    /// BAŞLA button, the record ribbon (the score is written on it) and the two
    /// corner buttons (levels, sound; the sound one swaps to its muted drawing).
    ///
    /// The logo keeps to the top and the buttons to the bottom of the safe area;
    /// the meadow covers the screen and the sheep moves and grows with it.
    ///
    /// <see cref="Ensure"/> builds once per layout version, so hand edits in the
    /// scene survive. Bump <see cref="RootName"/> to roll out a new layout, or use
    /// the menu item to throw the edits away.
    /// </summary>
    public static class TitleScreenSetup
    {
        const string ArtDir = "Assets/Art";
        const string RootName = "TitleScreen_v2";
        const string Title = "title/";
        const string TextMaterialPath = ArtDir + "/title_button_text.mat";

        static readonly Color Sky = new Color32(0x7c, 0xc4, 0xec, 0xff);
        static readonly Color RecordBrown = new Color32(0x72, 0x3e, 0x1c, 0xff);
        static readonly Color TextShadow = new Color32(0x2c, 0x5a, 0x1c, 0xff);

        static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        [MenuItem("SheepCircle/Giris Ekranini Yeniden Kur")]
        public static void BuildAndSave()
        {
            var hud = Object.FindFirstObjectByType<HUD>();
            if (!Build(hud))
            {
                Debug.LogError("Sheep Circle: title screen not built. Open Game.unity first.");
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
            Transform panel = hud != null ? hud.transform.Find("StartPanel") : null;
            if (panel == null || panel.Find(RootName) != null) return false;
            return Build(hud);
        }

        static bool Build(HUD hud)
        {
            Transform panel = hud != null ? hud.transform.Find("StartPanel") : null;
            if (panel == null) return false;

            ImportArt();

            // Check the art before tearing the old screen down.
            Sprite bg = LoadPicture(BackgroundPath), logo = Load(Title + "title_logo"), mascot = Load(Title + "title_mascot"),
                   play = Load(Title + "title_play"), record = Load(Title + "title_record"),
                   levels = Load(Title + "title_chip_levels"), soundOn = Load(Title + "title_chip_sound_on"),
                   soundOff = Load(Title + "title_chip_sound_off");

            foreach (Sprite s in new[] { bg, logo, mascot, play, record, levels, soundOn, soundOff })
            {
                if (s == null)
                {
                    Debug.LogWarning($"Sheep Circle: title art missing in {ArtDir}/{Title}, screen left as it was.");
                    return false;
                }
            }

            for (int i = panel.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(panel.GetChild(i).gameObject);

            if (!panel.TryGetComponent(out Image sky)) sky = panel.gameObject.AddComponent<Image>();
            sky.color = Sky;

            RectTransform root = Stretched(RootName, panel);

            // ---------------------------------------------------- backdrop

            // The meadow covers the screen: on phones taller than 9:16 it grows
            // and loses a little at the sides. The sheep stands on its dirt ring,
            // so it lives inside the picture and grows with it.
            Image meadow = Picture("Background", root, bg, Color.white);
            meadow.rectTransform.Place(Middle, Vector2.zero, new Vector2(FrameW, FrameH) / Scale);
            var fit = meadow.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = FrameW / FrameH;

            Image sheep = Picture("Mascot", meadow.transform, mascot, Color.white);
            sheep.rectTransform.Place(Middle, FromCentre(465f, 1091f, 1148f, 1640f), SizeOf(465f, 1091f, 1148f, 1640f));

            // ---------------------------------------------------- content

            RectTransform safe = Stretched("SafeArea", root);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            var top = new Vector2(0.5f, 1f);
            Picture("Logo", safe, logo, Color.white).rectTransform
                .Place(top, FromTop(231f, 420f, 1296f, 1018f), SizeOf(231f, 420f, 1296f, 1018f));

            Image start = Picture("PlayButton", safe, play, Color.white);
            start.rectTransform.Place(new Vector2(0.5f, 0f), FromBottom(164f, 1711f, 1346f, 2174f),
                                      SizeOf(164f, 1711f, 1346f, 2174f));
            GameSceneBuilder.SetMobileButtonDefaults(start.gameObject.AddComponent<MobileButton>(), true);

            Image ribbon = Picture("Record", safe, record, Color.white);
            ribbon.rectTransform.Place(new Vector2(0.5f, 0f), FromBottom(376f, 2189f, 1138f, 2421f),
                                       SizeOf(376f, 2189f, 1138f, 2421f));

            // Where the drawing had its "REKOR 4": left of the cup, a little high.
            TextMeshProUGUI best = Text("StartBest", ribbon.transform, "REKOR 0", 62f, RecordBrown);
            best.fontStyle &= ~FontStyles.Bold;
            best.enableAutoSizing = true;
            best.fontSizeMin = 36f;
            best.fontSizeMax = 62f;
            best.rectTransform.Place(Middle, new Vector2(-36f, 16f), new Vector2(270f, 70f));

            Image levelsButton = Corner("LevelsButton", safe, levels, 0f, 67f, 2381f, 318f, 2639f);
            Image soundButton = Corner("TitleSoundButton", safe, soundOn, 1f, 1192f, 2379f, 1446f, 2639f);

            var so = new SerializedObject(hud);
            so.FindProperty("startButton").objectReferenceValue = start.rectTransform;
            so.FindProperty("startBestText").objectReferenceValue = best;
            so.FindProperty("levelsButton").objectReferenceValue = levelsButton.rectTransform;
            so.FindProperty("titleSoundButton").objectReferenceValue = soundButton.rectTransform;
            // The whole button swaps between its two drawings.
            so.FindProperty("titleSoundIcon").objectReferenceValue = soundButton;
            so.FindProperty("titleSoundOnSprite").objectReferenceValue = soundOn;
            so.FindProperty("titleSoundOffSprite").objectReferenceValue = soundOff;
            so.ApplyModifiedPropertiesWithoutUndo();

            return true;
        }

        // ------------------------------------------------------------ layout

        // The art was drawn on a 1512x2688 frame, 1.4 times the 1080x1920 canvas;
        // every box below is (left, top, right, bottom) in that frame, as
        // ArtSource/make_title_art.py cut it (see ArtSource/title_layout.txt).
        const float FrameW = 1512f, FrameH = 2688f, Scale = 1.4f;

        static Vector2 SizeOf(float x0, float y0, float x1, float y1) => new Vector2(x1 - x0, y1 - y0) / Scale;

        static Vector2 FromCentre(float x0, float y0, float x1, float y1) =>
            new Vector2((x0 + x1) / 2f - FrameW / 2f, FrameH / 2f - (y0 + y1) / 2f) / Scale;

        static Vector2 FromTop(float x0, float y0, float x1, float y1) =>
            new Vector2((x0 + x1) / 2f - FrameW / 2f, -(y0 + y1) / 2f) / Scale;

        static Vector2 FromBottom(float x0, float y0, float x1, float y1) =>
            new Vector2((x0 + x1) / 2f - FrameW / 2f, FrameH - (y0 + y1) / 2f) / Scale;

        /// <summary>A bottom-corner button, held to its side of the screen.</summary>
        static Image Corner(string name, Transform parent, Sprite sprite, float side,
                            float x0, float y0, float x1, float y1)
        {
            Image chip = Picture(name, parent, sprite, Color.white);
            float x = (x0 + x1) / 2f / Scale - side * FrameW / Scale;
            chip.rectTransform.Place(new Vector2(side, 0f), new Vector2(x, (FrameH - (y0 + y1) / 2f) / Scale),
                                     SizeOf(x0, y0, x1, y1));
            GameSceneBuilder.SetMobileButtonDefaults(chip.gameObject.AddComponent<MobileButton>());
            return chip;
        }

        /// <summary>White text on the green button, with the drawing's dark drop shadow.</summary>
        internal static Material ButtonTextMaterial(TMP_FontAsset font)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(TextMaterialPath);
            if (material != null) return material;

            material = new Material(font.material) { name = "title_button_text" };
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", TextShadow);
            material.SetFloat("_UnderlayOffsetX", 0f);
            material.SetFloat("_UnderlayOffsetY", -0.6f);
            AssetDatabase.CreateAsset(material, TextMaterialPath);
            return material;
        }

        // ----------------------------------------------------------- helpers

        internal static void Place(this RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = Middle;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        internal static RectTransform Stretched(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        internal static Image Picture(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        internal static TextMeshProUGUI Text(string name, Transform parent, string value, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var text = go.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        internal static Vector2 SizeFor(Sprite sprite, float width) =>
            new Vector2(width, width * sprite.rect.height / sprite.rect.width);

        internal static Sprite Load(string name) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtDir}/{name}.png");

        // ------------------------------------------------------------ import

        /// <summary>UI sprites want 100 pixels per unit, no mipmaps and a full-rect
        /// mesh; the two plates also need their 9-slice borders.</summary>
        static void ImportArt()
        {
            Import("bunting", Vector4.zero);
            Import("grass_strip", Vector4.zero);
            Import("cloud", Vector4.zero);
            Import("ui_hill", Vector4.zero);
            Import("ui_icon_levels", Vector4.zero);
            Import("ui_icon_sound_on", Vector4.zero);
            Import("ui_icon_sound_off", Vector4.zero);
            Import("ui_pill", new Vector4(60f, 60f, 60f, 60f));
            Import("ui_chip", new Vector4(60f, 71f, 60f, 60f));   // left, bottom, right, top

            foreach (string piece in new[] { "title_logo", "title_mascot", "title_play", "title_record",
                                             "title_chip_levels", "title_chip_sound_on", "title_chip_sound_off" })
                Import(Title + piece, Vector4.zero);
        }

        const string BackgroundPath = ArtDir + "/" + Title + "title_bg.jpg";

        /// <summary>A full-screen painting (jpg): compressed, since it is big and
        /// has no sharp edges, and kept at full size up to 4096.</summary>
        internal static Sprite LoadPicture(string path)
        {
            if (AssetImporter.GetAtPath(path) is TextureImporter importer
                && (importer.textureType != TextureImporterType.Sprite || importer.maxTextureSize != 4096
                    || importer.mipmapEnabled))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 4096;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        internal static void Import(string name, Vector4 border)
        {
            string path = $"{ArtDir}/{name}.png";
            if (!File.Exists(path)) return;
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) return;

            if (importer.textureType == TextureImporterType.Sprite
                && importer.spriteImportMode == SpriteImportMode.Single
                && Mathf.Approximately(importer.spritePixelsPerUnit, 100f)
                && importer.spriteBorder == border
                && importer.alphaIsTransparency
                && !importer.mipmapEnabled)
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.spriteBorder = border;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
        }
    }
}
