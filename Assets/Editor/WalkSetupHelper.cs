using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SheepCircle.EditorTools
{
    /// <summary>
    /// Gives every animal kind in the open scene its walk cycle: the frames
    /// Assets/Art/walk/&lt;body&gt;_walk_0..3.png, matched on the standing sprite's own
    /// name (sheep -> sheep_walk_0), like the knock-out sprites.
    ///
    /// The frames are cut from generated sheets kept in ArtSource/walk; they share
    /// the board import of the standing sprites, one world unit across, so a frame
    /// swaps in at exactly the size of the sprite it replaces.
    /// </summary>
    public static class WalkSetupHelper
    {
        const string WalkDir = "Assets/Art/walk";
        const int FrameCount = 4;

        [MenuItem("SheepCircle/Yurume Karelerini Bagla")]
        public static void SetupAndSave()
        {
            var gm = Object.FindFirstObjectByType<GameManager>();
            if (gm == null)
            {
                Debug.LogError("Sheep Circle: no GameManager in the open scene. Open Game.unity first.");
                return;
            }

            int wired = Wire(gm, force: true);
            EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
            EditorSceneManager.SaveScene(gm.gameObject.scene);
            Debug.Log($"Sheep Circle: walk cycle wired for {wired} kinds.");
        }

        /// <summary>Fills in kinds that have no walk frames yet.</summary>
        /// <returns>True when the scene was changed.</returns>
        public static bool Ensure(GameManager gm) => gm != null && Wire(gm, force: false) > 0;

        static int Wire(GameManager gm, bool force)
        {
            var so = new SerializedObject(gm);
            SerializedProperty kinds = so.FindProperty("kinds");
            if (kinds == null) return 0;

            int wired = 0;
            for (int i = 0; i < kinds.arraySize; i++)
            {
                SerializedProperty el = kinds.GetArrayElementAtIndex(i);
                SerializedProperty walk = el.FindPropertyRelative("walkFrames");
                var body = el.FindPropertyRelative("bodySprite").objectReferenceValue as Sprite;
                if (walk == null || body == null) continue;
                if (!force && walk.arraySize > 0) continue;

                List<Sprite> frames = LoadFrames(body.name);
                if (frames == null) continue;

                walk.arraySize = frames.Count;
                for (int f = 0; f < frames.Count; f++)
                    walk.GetArrayElementAtIndex(f).objectReferenceValue = frames[f];
                wired++;
            }

            if (wired > 0) so.ApplyModifiedPropertiesWithoutUndo();
            return wired;
        }

        /// <summary>All four frames, or null if any is missing.</summary>
        static List<Sprite> LoadFrames(string bodyName)
        {
            var frames = new List<Sprite>(FrameCount);
            for (int f = 0; f < FrameCount; f++)
            {
                string path = $"{WalkDir}/{bodyName}_walk_{f}.png";
                if (!File.Exists(path)) return null;

                Import(path);
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) return null;
                frames.Add(sprite);
            }
            return frames;
        }

        /// <summary>The board import: one world unit across, no mipmaps.</summary>
        static void Import(string path)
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
