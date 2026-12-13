using UnityEngine;

namespace JadedCustomLevels
{
    // A small picture of a level, with one pixel for each tile.
    internal static class Preview
    {
        private static readonly Color32 Spikes = new Color32(225, 225, 230, 255);
        private static readonly Color32 Water = new Color32(70, 130, 215, 255);
        private static readonly Color32 Pit = new Color32(20, 16, 26, 255);
        private static readonly Color32 Door = new Color32(95, 230, 170, 255);
        private static readonly Color32 Enemy = new Color32(240, 90, 90, 255);
        private static readonly Color32 Other = new Color32(250, 220, 120, 255);

        public static Texture2D Of(LevelFile level)
        {
            var picture = new Texture2D(level.Width, level.Height) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            for (int x = 0; x < level.Width; x++)
                for (int y = 0; y < level.Height; y++)
                    picture.SetPixel(x, y, ColorOf(level, level.At(x, y)));
            picture.Apply();
            return picture;
        }

        private static Color32 ColorOf(LevelFile level, char symbol)
        {
            switch (symbol)
            {
                case '.':
                case 'v':
                    return level.Theme.Sky;
                case '#':
                case '=':
                    return level.Theme.Earth;
                case '^':
                    return Spikes;
                case 'w':
                    return Water;
                case '~':
                    return Pit;
                case 'E':
                case 'X':
                    return Door;
                default:
                    return Piece.Of(symbol).Kind == Kind.Enemy ? Enemy : Other;
            }
        }
    }
}
