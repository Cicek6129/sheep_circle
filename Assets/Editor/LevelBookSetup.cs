using UnityEditor;

namespace SheepCircle.EditorTools
{
    /// <summary>
    /// Copies the levels in <see cref="LevelBook"/> into the scene's
    /// GameManager whenever the book's version is newer than the copy, so a
    /// retuned level set reaches the game without hand-editing the inspector.
    /// </summary>
    public static class LevelBookSetup
    {
        /// <returns>True when the scene was changed.</returns>
        public static bool Ensure(GameManager game)
        {
            if (game == null || game.LevelBookVersion == LevelBook.Version) return false;
            Undo.RecordObject(game, "Copy level book");
            game.CopyLevelBook();
            EditorUtility.SetDirty(game);
            return true;
        }
    }
}
