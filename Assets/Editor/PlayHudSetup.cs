using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static SheepCircle.EditorTools.TitleScreenSetup;

namespace SheepCircle.EditorTools
{
    /// <summary>
    /// Builds the in-game top bar (design "Üst bilgi 4"): one cream bar with the
    /// levels button, "SEVİYE n" over "REKOR n" and the sound button; under it a
    /// card with one segment per animal (green placed, gold PERFECT, pale still to
    /// come) and the three stars the level is heading for; under that a line on
    /// how many PERFECT landings the next star still needs. Replaces the old
    /// column of level, big score, "n / m" and record.
    ///
    /// Built once per layout version; bump RootName to roll out a change.
    /// </summary>
    public static class PlayHudSetup
    {
        const string RootName = "TopBar_v1";
        const int Segments = 14;
        const string HintMaterialPath = "Assets/Art/hud_text_outline_fredoka.mat";
        const string HintMaterialFallback = "Assets/Art/hud_text_outline.mat";

        static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
        static readonly Vector2 Top = new Vector2(0.5f, 1f);
        static readonly Color Brown = new Color32(0x4a, 0x2a, 0x17, 0xff);
        static readonly Color SoftBrown = new Color32(0x5e, 0x3f, 0x28, 0xff);
        static readonly Color BarTint = new Color(0.95f, 0.92f, 0.85f, 1f);
        static readonly Color GreenTint = new Color32(0x8c, 0xd0, 0x4c, 0xff);
        static readonly Color SoundTint = new Color(0.97f, 0.95f, 0.90f, 1f);

        [MenuItem("SheepCircle/Ust Bilgi Barini Yeniden Kur")]
        public static void BuildAndSave()
        {
            var hud = Object.FindFirstObjectByType<HUD>();
            if (!Build(hud))
            {
                Debug.LogError("Sheep Circle: top bar not built. Open Game.unity first.");
                return;
            }
            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
            EditorSceneManager.SaveScene(hud.gameObject.scene);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Builds the bar if the scene does not have this version yet.</summary>
        /// <returns>True when the scene was changed.</returns>
        public static bool Ensure(HUD hud)
        {
            Transform playHud = hud != null ? hud.transform.Find("PlayHud") : null;
            if (playHud == null || playHud.Find(RootName) != null) return false;
            return Build(hud);
        }

        static bool Build(HUD hud)
        {
            Transform playHud = hud != null ? hud.transform.Find("PlayHud") : null;
            if (playHud == null) return false;

            Import("ui_chip", new Vector4(60f, 71f, 60f, 60f));
            Import("ui_pill", new Vector4(60f, 60f, 60f, 60f));
            foreach (string icon in new[] { "ui_icon_levels", "ui_icon_sound_on", "ui_icon_sound_off" })
                Import(icon, Vector4.zero);

            Sprite chip = Load("ui_chip"), pill = Load("ui_pill"), star = Load("score_star"),
                   levels = Load("ui_icon_levels"), soundOn = Load("ui_icon_sound_on"),
                   soundOff = Load("ui_icon_sound_off");
            foreach (Sprite s in new[] { chip, pill, star, levels, soundOn, soundOff })
            {
                if (s == null)
                {
                    Debug.LogWarning("Sheep Circle: top bar art missing in Assets/Art, bar left as it was.");
                    return false;
                }
            }

            var so = new SerializedObject(hud);
            var menuButton = so.FindProperty("menuButtonImage").objectReferenceValue as Image;
            var soundButton = so.FindProperty("soundButtonImage").objectReferenceValue as Image;
            if (menuButton == null || soundButton == null)
            {
                Debug.LogWarning("Sheep Circle: menu or sound button missing, top bar not built.");
                return false;
            }

            // An earlier version of the bar, if any: keep the buttons, drop the rest.
            Transform oldBar = playHud.Find("TopBar");
            if (oldBar != null)
            {
                menuButton.transform.SetParent(hud.transform, false);
                soundButton.transform.SetParent(hud.transform, false);
                Object.DestroyImmediate(oldBar.gameObject);
            }
            foreach (string name in new[] { "StarCard", "StarHint" })
            {
                Transform old = playHud.Find(name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
            Transform oldMarker = playHud.Find(RootName);
            if (oldMarker != null) Object.DestroyImmediate(oldMarker.gameObject);

            // The old column: the big number repeated "n / m", so both go, and the
            // level and record now live in the bar.
            foreach (string name in new[] { "LevelText", "Score", "ProgressText", "Best" })
            {
                Transform old = playHud.Find(name);
                if (old != null) old.gameObject.SetActive(false);
            }

            new GameObject(RootName, typeof(RectTransform)).transform.SetParent(playHud, false);

            // ---------------------------------------------------- bar

            Image bar = Sliced("TopBar", playHud, chip, BarTint, 1f);
            bar.rectTransform.Place(Top, new Vector2(0f, -115f), new Vector2(1020f, 170f));
            bar.transform.SetAsFirstSibling();

            // The corner buttons move into the bar; they stay what HUD and
            // GameManager know them by, so taps and hiding work as before.
            menuButton.transform.SetParent(bar.transform, false);
            menuButton.rectTransform.Place(Middle, new Vector2(-420f, 6f), new Vector2(124f, 124f));
            menuButton.sprite = chip;
            menuButton.type = Image.Type.Sliced;
            menuButton.pixelsPerUnitMultiplier = 1.6f;
            menuButton.color = GreenTint;
            menuButton.preserveAspect = false;
            Transform menuText = menuButton.transform.Find("MenuText");
            if (menuText != null) menuText.gameObject.SetActive(false);
            Picture("Icon", menuButton.transform, levels, Color.white).rectTransform
                .Place(Middle, new Vector2(0f, 6f), new Vector2(62f, 62f));

            soundButton.transform.SetParent(bar.transform, false);
            soundButton.rectTransform.Place(Middle, new Vector2(420f, 6f), new Vector2(124f, 124f));
            soundButton.sprite = chip;
            soundButton.type = Image.Type.Sliced;
            soundButton.pixelsPerUnitMultiplier = 1.6f;
            soundButton.color = SoundTint;
            soundButton.preserveAspect = false;
            Image soundIcon = Picture("Icon", soundButton.transform, soundOn, Color.white);
            soundIcon.rectTransform.Place(Middle, new Vector2(0f, 6f), new Vector2(66f, 66f));

            TextMeshProUGUI level = BarText("LevelText", bar.transform, "SEVİYE 1", 62f, Brown);
            level.rectTransform.Place(Middle, new Vector2(0f, 26f), new Vector2(560f, 72f));
            TextMeshProUGUI best = BarText("BestText", bar.transform, "REKOR 0", 34f, SoftBrown);
            best.characterSpacing = 6f;
            best.rectTransform.Place(Middle, new Vector2(0f, -32f), new Vector2(560f, 44f));

            // ---------------------------------------------------- star card

            Image card = Sliced("StarCard", playHud, chip, Color.white, 1.4f);
            card.rectTransform.Place(Top, new Vector2(0f, -304f), new Vector2(800f, 132f));

            var area = new GameObject("Segments", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(card.transform, false);
            area.Place(Middle, new Vector2(-112f, 6f), new Vector2(500f, 56f));

            var segments = new Image[Segments];
            for (int i = 0; i < Segments; i++)
            {
                Image seg = Sliced($"Seg_{i}", area, pill, Color.white, 3f);
                seg.rectTransform.Place(Middle, Vector2.zero, new Vector2(52f, 52f));
                seg.gameObject.SetActive(false);
                segments[i] = seg;
            }

            var stars = new Image[3];
            for (int k = 0; k < 3; k++)
            {
                Image s = Picture($"Star_{k}", card.transform, star, Color.white);
                s.preserveAspect = true;
                s.rectTransform.Place(Middle, new Vector2(232f + (k - 1) * 78f, 8f), new Vector2(78f, 78f));
                stars[k] = s;
            }

            // ---------------------------------------------------- hint

            TextMeshProUGUI hint = Text("StarHint", playHud, "", 40f, Color.white);
            hint.fontStyle &= ~FontStyles.Bold;
            Material outline = AssetDatabase.LoadAssetAtPath<Material>(HintMaterialPath)
                               ?? AssetDatabase.LoadAssetAtPath<Material>(HintMaterialFallback);
            if (outline != null) hint.fontSharedMaterial = outline;
            hint.rectTransform.Place(Top, new Vector2(0f, -425f), new Vector2(900f, 56f));

            so.FindProperty("levelText").objectReferenceValue = level;
            so.FindProperty("bestText").objectReferenceValue = best;
            so.FindProperty("progressText").objectReferenceValue = null;
            so.FindProperty("soundButtonIcon").objectReferenceValue = soundIcon;
            so.FindProperty("soundOnSprite").objectReferenceValue = soundOn;
            so.FindProperty("soundOffSprite").objectReferenceValue = soundOff;
            Assign(so.FindProperty("progressSegments"), segments);
            Assign(so.FindProperty("progressStars"), stars);
            so.FindProperty("progressSegmentArea").objectReferenceValue = area;
            so.FindProperty("starHintText").objectReferenceValue = hint;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        static Image Sliced(string name, Transform parent, Sprite sprite, Color color, float ppuMultiplier)
        {
            Image img = Picture(name, parent, sprite, color);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
            return img;
        }

        static TextMeshProUGUI BarText(string name, Transform parent, string value, float size, Color color)
        {
            TextMeshProUGUI t = Text(name, parent, value, size, color);
            // Fredoka is bold already; a faux bold on top smears it.
            t.fontStyle &= ~FontStyles.Bold;
            t.enableAutoSizing = true;
            t.fontSizeMin = size * 0.6f;
            t.fontSizeMax = size;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        static void Assign(SerializedProperty array, Object[] items)
        {
            array.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
    }
}
