using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace SheepCircle.EditorTools
{
    /// <summary>
    /// Builds the title screen into the StartPanel of the open scene: sky and hills,
    /// bunting, logo, mascot, one large start button, the record pill and the two
    /// corner buttons (levels, sound).
    ///
    /// The layout was drawn on a 390x844 phone; the canvas is 1080 wide, so every
    /// number here is that drawing times 2.77. Logo and mascot share the space left
    /// between the bunting and the button, so they shrink together on 9:16 screens.
    ///
    /// <see cref="Ensure"/> builds once per layout version, so hand edits in the
    /// scene survive. Bump <see cref="RootName"/> to roll out a new layout, or use
    /// the menu item to throw the edits away.
    /// </summary>
    public static class TitleScreenSetup
    {
        const string ArtDir = "Assets/Art";
        const string RootName = "TitleScreen_v1";
        const string TextMaterialPath = ArtDir + "/title_button_text.mat";

        static readonly Color Sky = new Color32(0x8f, 0xd3, 0xf0, 0xff);
        static readonly Color HillLight = new Color32(0x93, 0xc4, 0x4a, 0xff);
        static readonly Color HillDark = new Color32(0x7f, 0xb2, 0x3c, 0xff);
        static readonly Color Ground = new Color32(0x6f, 0xa2, 0x33, 0xff);
        static readonly Color Brown = new Color32(0x4a, 0x2a, 0x17, 0xff);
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
            Sprite hill = Load("ui_hill"), cloud = Load("cloud"), bunting = Load("bunting"),
                   grass = Load("grass_strip"), logo = Load("logo"), mascot = Load("mascot_sheep"),
                   green = Load("button_green"), pill = Load("ui_pill"), chip = Load("ui_chip"),
                   levels = Load("ui_icon_levels"), soundOn = Load("ui_icon_sound_on"),
                   soundOff = Load("ui_icon_sound_off");

            foreach (Sprite s in new[] { hill, cloud, bunting, grass, logo, mascot, green,
                                         pill, chip, levels, soundOn, soundOff })
            {
                if (s == null)
                {
                    Debug.LogWarning($"Sheep Circle: title art missing in {ArtDir}, screen left as it was.");
                    return false;
                }
            }

            for (int i = panel.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(panel.GetChild(i).gameObject);

            if (!panel.TryGetComponent(out Image sky)) sky = panel.gameObject.AddComponent<Image>();
            sky.color = Sky;

            RectTransform root = Stretched(RootName, panel);

            // ---------------------------------------------------- backdrop

            var corner = Vector2.zero;
            Picture("HillLeft", root, hill, HillLight).rectTransform
                .Place(corner, new Vector2(277f, 426f), new Vector2(1329f, 1329f));
            Picture("HillRight", root, hill, HillDark).rectTransform
                .Place(corner, new Vector2(1025f, 260f), new Vector2(1440f, 1440f));

            Image ground = Picture("Ground", root, null, Ground);
            ground.rectTransform.anchorMin = Vector2.zero;
            ground.rectTransform.anchorMax = new Vector2(1f, 0f);
            ground.rectTransform.pivot = new Vector2(0.5f, 0f);
            ground.rectTransform.sizeDelta = new Vector2(0f, 648f);

            Picture("CloudLeft", root, cloud, Color.white).rectTransform
                .Place(new Vector2(0f, 1f), new Vector2(97f, -434f), SizeFor(cloud, 360f));
            Picture("CloudRight", root, cloud, Color.white).rectTransform
                .Place(new Vector2(1f, 1f), new Vector2(-75f, -947f), SizeFor(cloud, 415f));

            SheepCircle.Editor.PortraitMobileAutoSetup.FitEdgeStrip(Picture("Bunting", root, bunting, Color.white), top: true);
            SheepCircle.Editor.PortraitMobileAutoSetup.FitEdgeStrip(Picture("Grass", root, grass, Color.white), top: false);

            // ---------------------------------------------------- content

            RectTransform safe = Stretched("SafeArea", root);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            RectTransform hero = Stretched("Hero", safe);
            hero.offsetMin = new Vector2(0f, 714f);
            hero.offsetMax = new Vector2(0f, -299f);

            Fill(Picture("Logo", hero, logo, Color.white), 0.53f, 1f, 941f);
            Fill(Picture("Mascot", hero, mascot, Color.white), 0f, 0.48f, 637f);

            var bottomCentre = new Vector2(0.5f, 0f);

            Image play = Picture("PlayButton", safe, green, Color.white);
            play.rectTransform.Place(bottomCentre, new Vector2(0f, 534f), new Vector2(831f, 327f));
            GameSceneBuilder.SetMobileButtonDefaults(play.gameObject.AddComponent<MobileButton>(), true);

            TextMeshProUGUI label = Text("Label", play.transform, "BAŞLA", 122f, Color.white);
            label.rectTransform.Place(Middle, new Vector2(0f, 14f), new Vector2(760f, 220f));
            label.characterSpacing = 2f;
            label.fontSharedMaterial = ButtonTextMaterial(label.font);

            Image record = Picture("Record", safe, pill, Color.white);
            record.type = Image.Type.Sliced;
            record.rectTransform.Place(bottomCentre, new Vector2(0f, 293f), new Vector2(443f, 111f));

            TextMeshProUGUI best = Text("StartBest", record.transform, "REKOR  0", 50f, Brown);
            best.rectTransform.Place(Middle, Vector2.zero, new Vector2(400f, 90f));

            Image levelsButton = Chip("LevelsButton", safe, chip, levels, 90f,
                                      new Vector2(0f, 0f), 138f, out _);
            Image soundButton = Chip("TitleSoundButton", safe, chip, soundOn, 96f,
                                     new Vector2(1f, 0f), -138f, out Image soundIcon);

            var so = new SerializedObject(hud);
            so.FindProperty("startButton").objectReferenceValue = play.rectTransform;
            so.FindProperty("startBestText").objectReferenceValue = best;
            so.FindProperty("levelsButton").objectReferenceValue = levelsButton.rectTransform;
            so.FindProperty("titleSoundButton").objectReferenceValue = soundButton.rectTransform;
            so.FindProperty("titleSoundIcon").objectReferenceValue = soundIcon;
            so.FindProperty("titleSoundOnSprite").objectReferenceValue = soundOn;
            so.FindProperty("titleSoundOffSprite").objectReferenceValue = soundOff;
            so.ApplyModifiedPropertiesWithoutUndo();

            return true;
        }

        // ------------------------------------------------------------ pieces

        /// <summary>A cream square button with a brown icon, in a bottom corner.</summary>
        static Image Chip(string name, Transform parent, Sprite plate, Sprite icon, float iconSize,
                          Vector2 anchor, float x, out Image iconImage)
        {
            // The sprite carries an 11 unit drop shadow under a 166 unit face.
            Image chip = Picture(name, parent, plate, Color.white);
            chip.type = Image.Type.Sliced;
            chip.rectTransform.Place(anchor, new Vector2(x, 132.5f), new Vector2(166f, 177f));
            GameSceneBuilder.SetMobileButtonDefaults(chip.gameObject.AddComponent<MobileButton>());

            iconImage = Picture("Icon", chip.transform, icon, Color.white);
            iconImage.rectTransform.Place(Middle, new Vector2(0f, 5.5f), new Vector2(iconSize, iconSize));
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

        /// <summary>Centres an image over a vertical slice of its parent.</summary>
        static void Fill(Image img, float fromY, float toY, float width)
        {
            RectTransform rect = img.rectTransform;
            rect.anchorMin = new Vector2(0.5f, fromY);
            rect.anchorMax = new Vector2(0.5f, toY);
            rect.pivot = Middle;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, 0f);
            img.preserveAspect = true;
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
