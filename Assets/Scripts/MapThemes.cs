using System;
using System.Collections.Generic;
using UnityEngine;

namespace SheepCircle
{
    /// <summary>
    /// Dresses the board for the level being played: every few levels the farm
    /// changes season (autumn, winter, desert oasis, night fair), then the cycle
    /// starts over. A theme swaps the sprites of the board pieces that already
    /// exist, hides the ones that do not belong, and switches on its own props.
    /// Built by MapThemeSetup in the editor.
    /// </summary>
    public class MapThemes : MonoBehaviour
    {
        [Serializable]
        public class Swap
        {
            public SpriteRenderer target;
            public Sprite sprite;
        }

        [Serializable]
        public class Theme
        {
            public string name;
            public Swap[] swaps = new Swap[0];
            public SpriteRenderer[] hide = new SpriteRenderer[0];
            [Tooltip("Props only this theme has; active while it is shown.")]
            public GameObject extras;
        }

        [Tooltip("Theme 0 is the plain farm: no swaps, nothing hidden.")]
        [SerializeField] Theme[] themes = new Theme[0];
        [Min(1)]
        [SerializeField] int levelsPerTheme = 3;

        readonly Dictionary<SpriteRenderer, Sprite> originals = new Dictionary<SpriteRenderer, Sprite>();
        readonly HashSet<SpriteRenderer> hideable = new HashSet<SpriteRenderer>();
        int shown = -1;

        public int Count => themes.Length;
        public int Current => shown;

        void Awake()
        {
            foreach (Theme t in themes)
            {
                foreach (Swap s in t.swaps)
                    if (s.target != null && !originals.ContainsKey(s.target))
                        originals[s.target] = s.target.sprite;
                foreach (SpriteRenderer r in t.hide)
                    if (r != null) hideable.Add(r);
            }
        }

        /// <summary>The theme a level (0-based) is played in.</summary>
        public int ThemeForLevel(int level)
        {
            if (themes.Length == 0) return -1;
            return Mathf.Max(0, level) / levelsPerTheme % themes.Length;
        }

        public void ApplyForLevel(int level) => Apply(ThemeForLevel(level));

        public void Apply(int index)
        {
            if (index < 0 || index >= themes.Length || index == shown) return;
            shown = index;

            // Back to the plain farm first, so themes never stack.
            foreach (var pair in originals)
                if (pair.Key != null) pair.Key.sprite = pair.Value;
            foreach (SpriteRenderer r in hideable)
                if (r != null) r.enabled = true;

            for (int i = 0; i < themes.Length; i++)
                if (themes[i].extras != null) themes[i].extras.SetActive(i == index);

            Theme t = themes[index];
            foreach (Swap s in t.swaps)
                if (s.target != null && s.sprite != null) s.target.sprite = s.sprite;
            foreach (SpriteRenderer r in t.hide)
                if (r != null) r.enabled = false;
        }
    }
}
