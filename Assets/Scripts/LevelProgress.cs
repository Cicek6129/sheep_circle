using UnityEngine;

namespace SheepCircle
{
    /// <summary>
    /// The stars each level earned, kept in PlayerPrefs: the best result counts.
    /// Levels finished before stars were saved show one star, the least a
    /// finished level earns.
    /// </summary>
    public static class LevelProgress
    {
        const string StarsKey = "SheepCircle.Stars.";

        /// <summary>Stars for a level (0-based); <paramref name="bestLevel"/> is
        /// the highest unlocked level, so every level below it was finished.</summary>
        public static int StarsFor(int level, int bestLevel)
        {
            int saved = PlayerPrefs.GetInt(StarsKey + level, 0);
            if (saved == 0 && level < bestLevel) return 1;
            return Mathf.Clamp(saved, 0, 3);
        }

        /// <summary>Stars for a cleared level: three when at least two thirds of the
        /// animals landed PERFECT, two for at least a third, else one.</summary>
        public static int StarsEarned(int perfects, int total)
        {
            if (total <= 0) return 1;
            if (perfects * 3 >= total * 2) return 3;
            if (perfects * 3 >= total) return 2;
            return 1;
        }

        /// <summary>Keeps the better of the saved and the new result.</summary>
        public static void SaveStars(int level, int stars)
        {
            if (stars <= PlayerPrefs.GetInt(StarsKey + level, 0)) return;
            PlayerPrefs.SetInt(StarsKey + level, Mathf.Clamp(stars, 0, 3));
            PlayerPrefs.Save();
        }
    }
}
