using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SheepCircle.EditorTools
{
    /// <summary>
    /// Gives the scene's AudioManager the sound pack in Assets/Audio/sfx (made by
    /// ArtSource/make_sfx.py): tap, release, placed, crash, level_complete,
    /// game_over. Empty slots are filled automatically; the menu item rewires all.
    /// Each animal kind also gets its call, voice_&lt;animal&gt;.wav (cut by
    /// ArtSource/trim_animal_calls.py from CC0 recordings, see CREDITS.txt there),
    /// matched by the kind's name.
    /// </summary>
    public static class SfxSetup
    {
        const string Dir = "Assets/Audio/sfx";

        static readonly (string field, string file)[] Slots =
        {
            ("tapClip", "tap"), ("releaseClip", "release"), ("placedClip", "placed"),
            ("crashClip", "crash"), ("levelCompleteClip", "level_complete"), ("gameOverClip", "game_over"),
        };

        static readonly (string kind, string file)[] Voices =
        {
            ("Koyun", "voice_sheep"), ("Inek", "voice_cow"), ("Keci", "voice_goat"),
            ("Tavuk", "voice_chicken"), ("Coban", "voice_shepherd"),
        };

        [MenuItem("SheepCircle/Sesleri Bagla")]
        public static void SetupAndSave()
        {
            var am = Object.FindFirstObjectByType<AudioManager>();
            if (am == null)
            {
                Debug.LogError("Sheep Circle: no AudioManager in the open scene. Open Game.unity first.");
                return;
            }
            int wired = Wire(am, force: true) + WireVoices(Object.FindFirstObjectByType<GameManager>(), force: true);
            EditorSceneManager.MarkSceneDirty(am.gameObject.scene);
            EditorSceneManager.SaveScene(am.gameObject.scene);
            Debug.Log($"Sheep Circle: {wired} sounds wired.");
        }

        /// <summary>Fills empty clip slots.</summary>
        /// <returns>True when the scene was changed.</returns>
        public static bool Ensure(AudioManager am) => am != null && Wire(am, force: false) > 0;

        static int Wire(AudioManager am, bool force)
        {
            var so = new SerializedObject(am);
            int wired = 0;
            foreach (var (field, file) in Slots)
            {
                SerializedProperty p = so.FindProperty(field);
                if (p == null || (!force && p.objectReferenceValue != null)) continue;

                string path = $"{Dir}/{file}.wav";
                Import(path);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null || p.objectReferenceValue == clip) continue;
                p.objectReferenceValue = clip;
                wired++;
            }
            if (wired > 0) so.ApplyModifiedPropertiesWithoutUndo();
            return wired;
        }

        /// <summary>Fills empty animal voice slots.</summary>
        /// <returns>True when the scene was changed.</returns>
        public static bool EnsureVoices(GameManager gm) => gm != null && WireVoices(gm, force: false) > 0;

        static int WireVoices(GameManager gm, bool force)
        {
            if (gm == null) return 0;
            var so = new SerializedObject(gm);
            SerializedProperty kinds = so.FindProperty("kinds");
            if (kinds == null) return 0;
            int wired = 0;
            for (int i = 0; i < kinds.arraySize; i++)
            {
                SerializedProperty kind = kinds.GetArrayElementAtIndex(i);
                SerializedProperty voice = kind.FindPropertyRelative("voice");
                if (voice == null || (!force && voice.objectReferenceValue != null)) continue;

                string name = kind.FindPropertyRelative("displayName").stringValue;
                string file = System.Array.Find(Voices, v => v.kind == name).file;
                if (file == null) continue;
                string path = $"{Dir}/{file}.wav";
                Import(path);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null || voice.objectReferenceValue == clip) continue;
                voice.objectReferenceValue = clip;
                wired++;
            }
            if (wired > 0) so.ApplyModifiedPropertiesWithoutUndo();
            return wired;
        }

        /// <summary>Short effects: decompressed once, so they start without a hitch.</summary>
        static void Import(string path)
        {
            if (AssetImporter.GetAtPath(path) is not AudioImporter importer) return;
            AudioImporterSampleSettings s = importer.defaultSampleSettings;
            if (importer.forceToMono && s.loadType == AudioClipLoadType.DecompressOnLoad) return;

            importer.forceToMono = true;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.7f;
            importer.defaultSampleSettings = s;
            importer.SaveAndReimport();
        }
    }
}
