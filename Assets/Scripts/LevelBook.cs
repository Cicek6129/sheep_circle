namespace SheepCircle
{
    /// <summary>
    /// The authored levels, easiest first, and the endless run after them.
    ///
    /// Every level was checked with a solver that replays the game's own rules
    /// frame by frame (ArtSource/level_solver.py). For each level it finds the
    /// best order of taps and reports the narrowest timing window that order
    /// has to hit; the comments give that window. It shrinks from about a
    /// second on level 1 to about 0.2 s on level 15, while the ring speeds up
    /// and fills up. Edit a level, run the solver again: a level it cannot
    /// clear cannot be cleared by a player either.
    ///
    /// The scene keeps its own copy (GameManager.levels, so they can be tried
    /// out in the inspector). Bump <see cref="Version"/> to roll a change out
    /// to the scene; the editor setup copies the book over it.
    /// </summary>
    public static class LevelBook
    {
        public const int Version = 2;

        /// <summary>Endless play cycles through these, from level 8 on.</summary>
        const int LoopFrom = 7;
        /// <summary>Each time round the loop the ring turns this much faster...</summary>
        const float LoopSpeedUp = 4f;
        /// <summary>...up to this: past it the windows get too narrow to hit.</summary>
        const float MaxSpeed = 72f;

        public static LevelData[] Levels() => new[]
        {
            // 1: 3 on the ring, 4 to send; narrowest window 950 ms
            Make(35f,
                 new[] { "Koyun", "Tavuk", "Koyun" },
                 new[] { 7f, 113f, 243f },
                 new[] { "Tavuk", "Koyun", "Koyun", "Koyun" }),
            // 2: 4 on the ring, 5 to send; narrowest window 717 ms
            Make(38f,
                 new[] { "Tavuk", "Koyun", "Koyun", "Koyun" },
                 new[] { 78f, 194f, 303f, 356f },
                 new[] { "Koyun", "Koyun", "Koyun", "Keci", "Koyun" }),
            // 3: 4 on the ring, 5 to send, 1 shepherd; narrowest window 650 ms
            Make(40f,
                 new[] { "Keci", "Koyun", "Keci", "Koyun" },
                 new[] { 132f, 164f, 195f, 316f },
                 new[] { "Keci", "Keci", "Koyun", "Koyun", "Koyun", "Coban" }),
            // 4: 5 on the ring, 6 to send; narrowest window 583 ms
            Make(42f,
                 new[] { "Inek", "Tavuk", "Keci", "Keci", "Koyun" },
                 new[] { 145f, 190f, 211f, 305f, 357f },
                 new[] { "Tavuk", "Tavuk", "Keci", "Tavuk", "Keci", "Inek" }),
            // 5: 5 on the ring, 6 to send, 1 shepherd; narrowest window 533 ms
            Make(45f,
                 new[] { "Inek", "Koyun", "Tavuk", "Tavuk", "Keci" },
                 new[] { 24f, 155f, 216f, 303f, 322f },
                 new[] { "Koyun", "Tavuk", "Koyun", "Inek", "Coban", "Koyun", "Tavuk" }),
            // 6: 6 on the ring, 6 to send; narrowest window 483 ms
            Make(47f,
                 new[] { "Tavuk", "Inek", "Tavuk", "Inek", "Tavuk", "Inek" },
                 new[] { 119f, 193f, 249f, 304f, 334f, 360f },
                 new[] { "Tavuk", "Inek", "Tavuk", "Koyun", "Keci", "Koyun" }),
            // 7: 6 on the ring, 7 to send, 1 shepherd; narrowest window 433 ms
            Make(49f,
                 new[] { "Koyun", "Koyun", "Koyun", "Inek", "Keci", "Tavuk" },
                 new[] { 7f, 75f, 113f, 225f, 316f, 342f },
                 new[] { "Koyun", "Keci", "Coban", "Koyun", "Keci", "Koyun", "Tavuk", "Keci" }),
            // 8: 7 on the ring, 6 to send; narrowest window 367 ms
            Make(51f,
                 new[] { "Koyun", "Keci", "Keci", "Koyun", "Koyun", "Keci", "Tavuk" },
                 new[] { 5f, 112f, 137f, 183f, 242f, 295f, 341f },
                 new[] { "Tavuk", "Inek", "Tavuk", "Keci", "Koyun", "Tavuk" }),
            // 9: 6 on the ring, 8 to send, 1 shepherd; narrowest window 350 ms
            Make(53f,
                 new[] { "Keci", "Tavuk", "Keci", "Tavuk", "Keci", "Koyun" },
                 new[] { 16f, 121f, 147f, 181f, 208f, 347f },
                 new[] { "Keci", "Tavuk", "Koyun", "Inek", "Tavuk", "Coban", "Keci", "Keci", "Keci" }),
            // 10: 7 on the ring, 8 to send, 1 shepherd; narrowest window 300 ms
            Make(55f,
                 new[] { "Keci", "Tavuk", "Keci", "Keci", "Inek", "Koyun", "Koyun" },
                 new[] { 17f, 40f, 95f, 158f, 198f, 244f, 290f },
                 new[] { "Tavuk", "Tavuk", "Coban", "Koyun", "Tavuk", "Keci", "Tavuk", "Tavuk", "Koyun" }),
            // 11: 7 on the ring, 7 to send; narrowest window 300 ms
            Make(57f,
                 new[] { "Keci", "Tavuk", "Koyun", "Tavuk", "Koyun", "Koyun", "Koyun" },
                 new[] { 55f, 72f, 98f, 200f, 232f, 319f, 350f },
                 new[] { "Keci", "Keci", "Tavuk", "Tavuk", "Koyun", "Tavuk", "Tavuk" }),
            // 12: 7 on the ring, 8 to send, 1 shepherd; narrowest window 250 ms
            Make(59f,
                 new[] { "Inek", "Inek", "Tavuk", "Keci", "Keci", "Koyun", "Tavuk" },
                 new[] { 36f, 65f, 93f, 162f, 182f, 210f, 238f },
                 new[] { "Koyun", "Tavuk", "Coban", "Tavuk", "Tavuk", "Koyun", "Koyun", "Koyun", "Tavuk" }),
            // 13: 8 on the ring, 7 to send, 1 shepherd; narrowest window 233 ms
            Make(61f,
                 new[] { "Keci", "Koyun", "Keci", "Keci", "Koyun", "Koyun", "Inek", "Koyun" },
                 new[] { 26f, 70f, 100f, 129f, 152f, 205f, 236f, 355f },
                 new[] { "Tavuk", "Keci", "Koyun", "Coban", "Koyun", "Tavuk", "Koyun", "Tavuk" }),
            // 14: 8 on the ring, 8 to send, 1 shepherd; narrowest window 233 ms
            Make(63f,
                 new[] { "Keci", "Koyun", "Tavuk", "Tavuk", "Inek", "Tavuk", "Tavuk", "Keci" },
                 new[] { 16f, 38f, 69f, 92f, 119f, 248f, 339f, 356f },
                 new[] { "Koyun", "Inek", "Koyun", "Tavuk", "Tavuk", "Coban", "Koyun", "Keci", "Tavuk" }),
            // 15: 8 on the ring, 8 to send, 2 shepherds; narrowest window 217 ms
            Make(65f,
                 new[] { "Inek", "Keci", "Inek", "Inek", "Keci", "Koyun", "Tavuk", "Tavuk" },
                 new[] { 10f, 41f, 101f, 134f, 229f, 291f, 319f, 340f },
                 new[] { "Koyun", "Tavuk", "Tavuk", "Coban", "Koyun", "Keci", "Tavuk", "Coban", "Tavuk", "Keci" }),
        };

        /// <summary>Level <paramref name="level"/> (0-based) beyond the authored
        /// ones: levels 8 to the last again, a little faster each time round.</summary>
        public static LevelData Endless(LevelData[] authored, int level)
        {
            // A scene trimmed to a few levels loops all of them.
            int from = authored.Length > LoopFrom ? LoopFrom : 0;
            int span = authored.Length - from;
            int past = level - authored.Length;
            LevelData source = authored[from + past % span];
            int lap = past / span + 1;
            return new LevelData
            {
                ringSpeed = System.Math.Min(MaxSpeed, source.ringSpeed + LoopSpeedUp * lap),
                explicitInitialAnimals = source.explicitInitialAnimals,
                explicitInitialAngles = source.explicitInitialAngles,
                explicitQueueAnimals = source.explicitQueueAnimals,
            };
        }

        static LevelData Make(float speed, string[] ring, float[] angles, string[] queue) => new LevelData
        {
            ringSpeed = speed,
            initialAnimalCount = ring.Length,
            explicitInitialAnimals = ring,
            explicitInitialAngles = angles,
            explicitQueueAnimals = queue,
        };
    }
}
