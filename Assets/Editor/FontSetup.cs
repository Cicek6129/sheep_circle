using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace SheepCircle.EditorTools
{
    /// <summary>
    /// Puts the game's text in Fredoka Bold (SIL Open Font License, see
    /// Assets/Fonts/Fredoka/OFL.txt), the rounded face of the design mockups.
    ///
    /// Makes a dynamic TMP font asset from the TTF, makes it the TMP default (so
    /// text created at run time uses it too) and moves every text in the scene's
    /// HUD over. Material presets made for LiberationSans (outline, shadow) get a
    /// Fredoka twin with the same look. Safe to run again: it only changes what
    /// is not on Fredoka yet. LiberationSans stays as the fallback.
    /// </summary>
    public static class FontSetup
    {
        const string Dir = "Assets/Fonts/Fredoka";
        const string TtfPath = Dir + "/Fredoka-Bold.ttf";
        const string AssetPath = Dir + "/Fredoka-Bold SDF.asset";
        const string SettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
        const string FallbackPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        [MenuItem("SheepCircle/Yazi Tipini Fredoka Yap")]
        public static void SetupAndSave()
        {
            var hud = Object.FindFirstObjectByType<HUD>();
            Ensure(hud);
            if (hud != null)
            {
                EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
                EditorSceneManager.SaveScene(hud.gameObject.scene);
            }
            AssetDatabase.SaveAssets();
        }

        /// <returns>True when the scene was changed.</returns>
        public static bool Ensure(HUD hud)
        {
            TMP_FontAsset font = FontAsset();
            if (font == null) return false;
            MakeDefault(font);
            if (hud == null) return false;

            bool changed = false;
            var twins = new Dictionary<Material, Material>();
            foreach (TMP_Text text in hud.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.font == font && UsesAtlas(text.fontSharedMaterial, font)) continue;

                Material old = text.fontSharedMaterial;
                bool preset = old != null && text.font != null && old != text.font.material;
                text.font = font;
                text.fontSharedMaterial = preset ? Twin(old, font, twins) : font.material;
                // The face is bold already; a faux bold on top smears it.
                text.fontStyle &= ~FontStyles.Bold;
                EditorUtility.SetDirty(text);
                changed = true;
            }
            return changed;
        }

        static bool UsesAtlas(Material m, TMP_FontAsset font) =>
            m != null && font.atlasTexture != null && m.GetTexture(ShaderUtilities.ID_MainTex) == font.atlasTexture;

        /// <summary>The Fredoka copy of a preset made for another font.</summary>
        static Material Twin(Material preset, TMP_FontAsset font, Dictionary<Material, Material> made)
        {
            if (UsesAtlas(preset, font)) return preset;
            if (made.TryGetValue(preset, out Material twin)) return twin;

            string src = AssetDatabase.GetAssetPath(preset);
            string path = string.IsNullOrEmpty(src)
                ? $"{Dir}/{preset.name}_fredoka.mat"
                : src.Substring(0, src.Length - ".mat".Length) + "_fredoka.mat";

            twin = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (twin == null)
            {
                twin = new Material(preset) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(twin, path);
            }
            Material fm = font.material;
            twin.SetTexture(ShaderUtilities.ID_MainTex, fm.GetTexture(ShaderUtilities.ID_MainTex));
            twin.SetFloat(ShaderUtilities.ID_TextureWidth, fm.GetFloat(ShaderUtilities.ID_TextureWidth));
            twin.SetFloat(ShaderUtilities.ID_TextureHeight, fm.GetFloat(ShaderUtilities.ID_TextureHeight));
            twin.SetFloat(ShaderUtilities.ID_GradientScale, fm.GetFloat(ShaderUtilities.ID_GradientScale));
            twin.SetFloat(ShaderUtilities.ID_WeightNormal, fm.GetFloat(ShaderUtilities.ID_WeightNormal));
            twin.SetFloat(ShaderUtilities.ID_WeightBold, fm.GetFloat(ShaderUtilities.ID_WeightBold));
            EditorUtility.SetDirty(twin);
            made[preset] = twin;
            return twin;
        }

        static TMP_FontAsset FontAsset()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath);
            if (existing != null) return existing;

            var ttf = AssetDatabase.LoadAssetAtPath<Font>(TtfPath);
            if (ttf == null) return null;

            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                                                               AtlasPopulationMode.Dynamic, true);
            if (font == null) return null;
            font.name = "Fredoka-Bold SDF";
            AssetDatabase.CreateAsset(font, AssetPath);

            font.atlasTextures[0].name = "Fredoka-Bold Atlas";
            AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
            font.material.name = "Fredoka-Bold Material";
            AssetDatabase.AddObjectToAsset(font.material, font);

            var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackPath);
            if (fallback != null) font.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };

            // Fill the atlas with what the game writes, so first frames do not stall.
            font.TryAddCharacters("ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZQWXabcçdefgğhıijklmnoöprsştuüvyzqwx0123456789 !?.,:;/-+%()'\"");

            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        static void MakeDefault(TMP_FontAsset font)
        {
            var settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(SettingsPath);
            if (settings == null) return;
            var so = new SerializedObject(settings);
            SerializedProperty p = so.FindProperty("m_defaultFontAsset");
            if (p == null || p.objectReferenceValue == font) return;
            p.objectReferenceValue = font;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
    }
}
