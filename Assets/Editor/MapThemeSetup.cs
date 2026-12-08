using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SheepCircle.EditorTools
{
    /// <summary>
    /// Builds the board's seasons into the open scene: a MapThemes component with
    /// one theme per art folder under Assets/Art/themes (made by
    /// ArtSource/make_theme_art.py), wired to the GameManager.
    ///
    /// A theme replaces any board or decor sprite that has a file of the same name
    /// in its folder, hides the decor listed for it below and switches on its own
    /// props. Built once per version, like the title screen: bump RootName to
    /// roll out a change.
    /// </summary>
    public static class MapThemeSetup
    {
        const string RootName = "MapThemes_v3";
        const string RootPrefix = "MapThemes_";
        const string ArtDir = "Assets/Art";
        const string ThemeDir = "Assets/Art/themes";
        const int PropOrder = -4;   // with the decor, under the animals

        struct Prop
        {
            public string sprite;   // "props/palm", "kis/tree" or a plain Assets/Art name
            public float x, y, size;
            public int order;
            public float alpha;

            public Prop(string sprite, float x, float y, float size, int order = PropOrder, float alpha = 1f)
            {
                this.sprite = sprite; this.x = x; this.y = y; this.size = size; this.order = order; this.alpha = alpha;
            }
        }

        class Weather
        {
            public string sprite;
            public int count;
            public Vector2 size, velocity;
            public float jitter, sway, twinkle;
            public Color colour;
        }

        class ThemeDef
        {
            public string id, name;
            public string[] hide = new string[0];   // sprite names of decor to hide
            public List<Prop> props = new List<Prop>();
            public Weather weather;
        }

        static List<ThemeDef> Themes()
        {
            var list = new List<ThemeDef> { new ThemeDef { id = "", name = "Cayir" } };

            var autumn = new ThemeDef { id = "sonbahar", name = "Sonbahar", hide = new[] { "flower_patch" } };
            autumn.props.AddRange(new[]
            {
                new Prop("props/autumn_tree_red", -3.4f, 5.6f, 1.5f), new Prop("sonbahar/tree", 3.5f, 6.4f, 1.7f),
                new Prop("props/autumn_tree_wine", -3.9f, -6.2f, 1.5f), new Prop("props/autumn_tree_red", 3.8f, -6.8f, 1.4f),
                new Prop("sonbahar/tree", -2.7f, 7.8f, 1.1f), new Prop("props/autumn_tree_wine", 2.6f, -8.4f, 1.2f),
                new Prop("haybale", -3.8f, 1.6f, 0.75f), new Prop("haybale", 3.9f, -1.0f, 0.75f),
                new Prop("haybale", -3.0f, -7.6f, 0.75f), new Prop("haybale", 3.2f, 8.0f, 0.75f),
                new Prop("props/pumpkin", -0.15f, -1.1f, 0.42f), new Prop("props/pumpkin", -1.5f, 4.2f, 0.45f),
                new Prop("props/pumpkin", 1.7f, -4.6f, 0.45f), new Prop("props/pumpkin", -3.4f, -4.6f, 0.45f),
                new Prop("props/pumpkin", 2.9f, 4.6f, 0.45f), new Prop("props/pumpkin", -1.6f, -7.2f, 0.45f),
            });
            list.Add(autumn);

            var winter = new ThemeDef { id = "kis", name = "Kis", hide = new[] { "scarecrow", "crop_field", "flower_patch" } };
            winter.props.AddRange(new[]
            {
                new Prop("kis/tree", -3.4f, 5.6f, 1.4f), new Prop("kis/tree", 3.5f, 6.4f, 1.6f),
                new Prop("kis/tree", -3.9f, -6.2f, 1.5f), new Prop("kis/tree", 3.8f, -6.8f, 1.3f),
                new Prop("kis/tree", -2.7f, 7.6f, 1.1f), new Prop("kis/tree", 2.6f, -8.2f, 1.2f),
                new Prop("kis/tree", 4.0f, 1.0f, 0.95f), new Prop("kis/tree", -4.0f, 0.6f, 1.0f),
            });
            winter.weather = new Weather
            {
                sprite = "props/snowflake", count = 70, size = new Vector2(0.06f, 0.14f),
                velocity = new Vector2(0.15f, -0.6f), jitter = 0.2f, sway = 0.25f, twinkle = 0f,
                colour = new Color(1f, 1f, 1f, 0.9f),
            };
            list.Add(winter);

            var desert = new ThemeDef
            {
                id = "col", name = "Col",
                hide = new[] { "tree", "haybale", "well", "bush", "flower_patch", "scarecrow", "crop_field", "fence", "pond" },
            };
            desert.props.AddRange(new[]
            {
                new Prop("pond", 0.05f, -0.05f, 2.3f),
                new Prop("props/palm", -0.95f, 0.85f, 1.35f, PropOrder + 1), new Prop("props/palm", 1.0f, -0.9f, 1.25f, PropOrder + 1),
                new Prop("props/palm", -3.3f, 6.0f, 2.2f), new Prop("props/palm", 3.4f, -6.6f, 2.3f),
                new Prop("props/palm", -3.6f, -7.6f, 1.8f), new Prop("props/palm", 3.1f, 8.3f, 2.0f),
                new Prop("props/cactus", 3.8f, -3.0f, 0.78f), new Prop("props/cactus", -3.9f, 1.2f, 0.78f),
                new Prop("props/cactus", 3.9f, 1.6f, 0.78f), new Prop("props/cactus", -2.9f, -5.2f, 0.78f),
                new Prop("props/cactus", 2.2f, 5.6f, 0.78f), new Prop("props/cactus", -1.8f, 8.6f, 0.78f),
                new Prop("col/rocks", 3.8f, 5.2f, 0.8f),
            });
            list.Add(desert);

            var night = new ThemeDef { id = "gece", name = "Gece" };
            night.props.AddRange(new[]
            {
                new Prop("gece/tree", -3.4f, 5.6f, 1.4f), new Prop("gece/tree", 3.5f, 6.4f, 1.6f),
                new Prop("gece/tree", -3.9f, -6.2f, 1.5f), new Prop("gece/tree", 3.8f, -6.8f, 1.3f),
                new Prop("props/lantern_glow", 0f, 0f, 2.4f, -3, 0.45f),
            });
            var lamps = new List<Vector2>();
            for (int k = 0; k < 10; k++)
            {
                float a = (k * 36f + 18f) * Mathf.Deg2Rad;
                if (Mathf.Abs(Mathf.Cos(a)) < 0.25f) continue;   // keep the road mouths clear
                lamps.Add(new Vector2(3.55f * Mathf.Cos(a), 3.55f * Mathf.Sin(a)));
            }
            lamps.AddRange(new[]
            {
                new Vector2(-1.05f, 4.2f), new Vector2(1.05f, 4.2f), new Vector2(-1.05f, -4.2f), new Vector2(1.05f, -4.2f),
                new Vector2(-1.05f, -7.2f), new Vector2(1.05f, -7.2f), new Vector2(-1.05f, 7.4f), new Vector2(1.05f, 7.4f),
            });
            foreach (Vector2 p in lamps)
            {
                night.props.Add(new Prop("props/lantern_glow", p.x, p.y, 2.2f, -3, 0.55f));
                night.props.Add(new Prop("props/lantern", p.x, p.y, 0.42f, -2));
            }
            night.weather = new Weather
            {
                sprite = "props/firefly", count = 28, size = new Vector2(0.05f, 0.1f),
                velocity = Vector2.zero, jitter = 0.3f, sway = 0.2f, twinkle = 0.8f,
                colour = new Color(1f, 0.95f, 0.6f, 1f),
            };
            list.Add(night);

            return list;
        }

        // ------------------------------------------------------------------ entry points

        [MenuItem("SheepCircle/Harita Temalarini Yeniden Kur")]
        public static void BuildAndSave()
        {
            var gm = Object.FindFirstObjectByType<GameManager>();
            if (!Build(gm))
            {
                Debug.LogError("Sheep Circle: map themes not built. Open Game.unity first.");
                return;
            }
            EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
            EditorSceneManager.SaveScene(gm.gameObject.scene);
        }

        /// <summary>Builds the themes if the scene does not have this version yet.</summary>
        /// <returns>True when the scene was changed.</returns>
        public static bool Ensure(GameManager gm)
        {
            if (gm == null || FindRoot(gm, RootName) != null) return false;
            return Build(gm);
        }

        static GameObject FindRoot(GameManager gm, string name)
        {
            foreach (GameObject go in gm.gameObject.scene.GetRootGameObjects())
                if (go.name == name) return go;
            return null;
        }

        static bool Build(GameManager gm)
        {
            if (gm == null || !AssetDatabase.IsValidFolder(ThemeDir)) return false;

            GameObject board = null, decor = null;
            foreach (GameObject go in gm.gameObject.scene.GetRootGameObjects())
            {
                if (go.name == "Board") board = go;
                else if (go.name == "Decor") decor = go;
                else if (go.name.StartsWith(RootPrefix)) Object.DestroyImmediate(go);
            }
            if (board == null) return false;

            var pieces = new List<SpriteRenderer>(board.GetComponentsInChildren<SpriteRenderer>(true));
            var decorPieces = decor != null ? decor.GetComponentsInChildren<SpriteRenderer>(true) : new SpriteRenderer[0];
            pieces.AddRange(decorPieces);

            var root = new GameObject(RootName);
            var themes = root.AddComponent<MapThemes>();
            var so = new SerializedObject(themes);
            SerializedProperty list = so.FindProperty("themes");

            List<ThemeDef> defs = Themes();
            list.arraySize = defs.Count;
            for (int i = 0; i < defs.Count; i++)
            {
                ThemeDef def = defs[i];
                SerializedProperty t = list.GetArrayElementAtIndex(i);
                t.FindPropertyRelative("name").stringValue = def.name;

                // Swaps: any piece whose sprite has a same-named file in the theme folder.
                var swaps = new List<(SpriteRenderer, Sprite)>();
                if (def.id != "")
                {
                    foreach (SpriteRenderer r in pieces)
                    {
                        if (r.sprite == null) continue;
                        string path = $"{ThemeDir}/{def.id}/{r.sprite.name}.png";
                        if (!File.Exists(path)) continue;
                        Sprite s = ImportLike(path, AssetDatabase.GetAssetPath(r.sprite));
                        if (s != null) swaps.Add((r, s));
                    }
                }
                SerializedProperty sw = t.FindPropertyRelative("swaps");
                sw.arraySize = swaps.Count;
                for (int k = 0; k < swaps.Count; k++)
                {
                    sw.GetArrayElementAtIndex(k).FindPropertyRelative("target").objectReferenceValue = swaps[k].Item1;
                    sw.GetArrayElementAtIndex(k).FindPropertyRelative("sprite").objectReferenceValue = swaps[k].Item2;
                }

                var hidden = new List<SpriteRenderer>();
                foreach (SpriteRenderer r in decorPieces)
                    if (r.sprite != null && System.Array.IndexOf(def.hide, r.sprite.name) >= 0) hidden.Add(r);
                SerializedProperty hp = t.FindPropertyRelative("hide");
                hp.arraySize = hidden.Count;
                for (int k = 0; k < hidden.Count; k++) hp.GetArrayElementAtIndex(k).objectReferenceValue = hidden[k];

                if (def.props.Count > 0 || def.weather != null)
                {
                    GameObject extras = BuildExtras(def, root.transform);
                    t.FindPropertyRelative("extras").objectReferenceValue = extras;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            OutlineHudText();

            var gso = new SerializedObject(gm);
            SerializedProperty field = gso.FindProperty("mapThemes");
            if (field != null)
            {
                field.objectReferenceValue = themes;
                gso.ApplyModifiedPropertiesWithoutUndo();
            }
            return true;
        }

        static GameObject BuildExtras(ThemeDef def, Transform parent)
        {
            var extras = new GameObject("Extras_" + def.name);
            extras.transform.SetParent(parent, false);

            foreach (Prop p in def.props)
            {
                Sprite s = PropSprite(p.sprite);
                if (s == null)
                {
                    Debug.LogWarning($"Sheep Circle: theme prop '{p.sprite}' not found.");
                    continue;
                }
                var go = new GameObject(Path.GetFileName(p.sprite));
                go.transform.SetParent(extras.transform, false);
                go.transform.localPosition = new Vector3(p.x, p.y, 0f);
                go.transform.localScale = Vector3.one * (p.size / s.bounds.size.x);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = s;
                r.sortingOrder = p.order;
                r.color = new Color(1f, 1f, 1f, p.alpha);
            }

            if (def.weather != null)
            {
                Weather w = def.weather;
                var go = new GameObject("Weather");
                go.transform.SetParent(extras.transform, false);
                var drift = go.AddComponent<DriftingSprites>();
                var so = new SerializedObject(drift);
                so.FindProperty("sprite").objectReferenceValue = PropSprite(w.sprite);
                so.FindProperty("count").intValue = w.count;
                so.FindProperty("sizeRange").vector2Value = w.size;
                so.FindProperty("velocity").vector2Value = w.velocity;
                so.FindProperty("jitter").floatValue = w.jitter;
                so.FindProperty("sway").floatValue = w.sway;
                so.FindProperty("twinkle").floatValue = w.twinkle;
                so.FindProperty("colour").colorValue = w.colour;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            extras.SetActive(false);
            return extras;
        }

        // ------------------------------------------------------------------ hud text

        const string HudTextMaterialPath = ArtDir + "/hud_text_outline.mat";

        /// <summary>
        /// The in-game numbers and hint are white, which vanishes on snow and sand:
        /// give them a dark brown outline and a soft drop shadow on every theme.
        /// </summary>
        static void OutlineHudText()
        {
            GameObject playHud = GameObject.Find("HUD/PlayHud");
            if (playHud == null) return;

            foreach (string name in new[] { "LevelText", "Score", "ProgressText", "Best", "Hint" })
            {
                Transform t = playHud.transform.Find(name);
                var tmp = t != null ? t.GetComponent<TMPro.TextMeshProUGUI>() : null;
                if (tmp == null || tmp.font == null) continue;
                tmp.fontSharedMaterial = HudTextMaterial(tmp.font);
                tmp.fontStyle |= TMPro.FontStyles.Bold;
                Color c = tmp.color;
                tmp.color = new Color(c.r, c.g, c.b, 1f);   // some were faded, which greys them on snow
                EditorUtility.SetDirty(tmp);
            }
        }

        static Material HudTextMaterial(TMPro.TMP_FontAsset font)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(HudTextMaterialPath);
            bool created = material == null;
            if (created) material = new Material(font.material) { name = "hud_text_outline" };

            material.EnableKeyword("OUTLINE_ON");
            material.SetFloat("_OutlineWidth", 0.32f);
            material.SetFloat("_OutlineSoftness", 0f);
            material.SetColor("_OutlineColor", new Color32(0x3a, 0x22, 0x14, 0xff));
            material.SetFloat("_FaceDilate", 0.28f);
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", new Color(0.29f, 0.16f, 0.09f, 0.5f));
            material.SetFloat("_UnderlayOffsetX", 0f);
            material.SetFloat("_UnderlayOffsetY", -0.7f);
            material.SetFloat("_UnderlaySoftness", 0.3f);
            if (created) AssetDatabase.CreateAsset(material, HudTextMaterialPath);
            else EditorUtility.SetDirty(material);
            return material;
        }

        // ------------------------------------------------------------------ art import

        static Sprite PropSprite(string name)
        {
            string path = name.Contains("/") ? $"{ThemeDir}/{name}.png" : $"{ArtDir}/{name}.png";
            if (!File.Exists(path)) return null;
            if (name.Contains("/")) ImportBoard(path);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Imports a replacement exactly like the sprite it replaces, so it
        /// draws at the same world size (and tiles the same way, for the ground).</summary>
        static Sprite ImportLike(string path, string basePath)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter dst) return null;
            if (AssetImporter.GetAtPath(basePath) is not TextureImporter src) return null;

            var srcTex = AssetDatabase.LoadAssetAtPath<Texture2D>(basePath);
            var dstTex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var settings = new TextureImporterSettings();
            src.ReadTextureSettings(settings);
            if (srcTex != null && dstTex != null && srcTex.width > 0)
                settings.spritePixelsPerUnit = src.spritePixelsPerUnit * dstTex.width / srcTex.width;

            var current = new TextureImporterSettings();
            dst.ReadTextureSettings(current);
            if (dst.textureType != TextureImporterType.Sprite
                || !Mathf.Approximately(current.spritePixelsPerUnit, settings.spritePixelsPerUnit)
                || current.spriteMeshType != settings.spriteMeshType
                || current.wrapMode != settings.wrapMode
                || current.mipmapEnabled != settings.mipmapEnabled
                || dst.maxTextureSize != src.maxTextureSize)
            {
                dst.SetTextureSettings(settings);
                dst.textureType = TextureImporterType.Sprite;
                dst.spriteImportMode = SpriteImportMode.Single;
                dst.maxTextureSize = src.maxTextureSize;
                dst.textureCompression = src.textureCompression;
                dst.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>The board import: one world unit across, no mipmaps.</summary>
        static void ImportBoard(string path)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) return;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            float ppu = tex != null ? tex.width : 512f;

            if (importer.textureType == TextureImporterType.Sprite
                && importer.spriteImportMode == SpriteImportMode.Single
                && Mathf.Approximately(importer.spritePixelsPerUnit, ppu)
                && importer.alphaIsTransparency
                && !importer.mipmapEnabled)
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }
    }
}
