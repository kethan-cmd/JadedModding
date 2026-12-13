using UnityEngine;

namespace JadedCustomLevels
{
    // Styles and helpers for the editor's display. It is drawn in whole multiples of the screen's pixels
    // and in the game's own pixel font, which only looks right at multiples of size 8.
    internal static class Ui
    {
        public static readonly Color Panel = new Color32(58, 56, 60, 255);
        public static readonly Color Text = new Color32(236, 232, 214, 255);

        public static readonly Color Dark = new Color32(38, 36, 40, 255);

        public static GUIStyle Button, Row, Label, Centered, RightAligned, Field;
        public static GUIStyle Clipped, Faint, FaintClipped; // clipped ones stay on one line and get cut off
        public static Texture2D Star;

        public static int Scale => Mathf.Max(1, Mathf.RoundToInt(Screen.height / 450f));
        public static float Width => (float)Screen.width / Scale;
        public static float Height => (float)Screen.height / Scale;
        public static float Pixel => 1f / Scale; // one real pixel
        public static Rect Window => new Rect(0, 0, Width, Height);

        public static Vector2 Mouse => new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) / Scale;

        public static void Begin()
        {
            if (Button == null || Button.normal.background == null) MakeStyles();
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
            GUI.depth = -1000;
        }

        private static void MakeStyles()
        {
            Font font = null;
            foreach (Font loaded in Resources.FindObjectsOfTypeAll<Font>())
                if (loaded.name == "Grand9K Pixel") font = loaded;

            Label = new GUIStyle
            {
                font = font,
                fontSize = 8,
                wordWrap = true,
                richText = false, // names of maps come from other people
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(2, 2, 2, 2),
                margin = new RectOffset(1, 1, 1, 1),
            };
            Label.normal.textColor = Text;
            Centered = new GUIStyle(Label) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            RightAligned = new GUIStyle(Label) { alignment = TextAnchor.MiddleRight, wordWrap = false };

            var light = new Color32(124, 120, 124, 255);
            var dark = new Color32(34, 32, 36, 255);
            Texture2D raised = Bevel(new Color32(84, 81, 86, 255), light, dark);
            Texture2D hovered = Bevel(new Color32(100, 97, 102, 255), light, dark);
            Texture2D pressed = Bevel(new Color32(44, 42, 46, 255), dark, light);

            Button = new GUIStyle(Centered)
            {
                border = new RectOffset(1, 1, 1, 1),
                padding = new RectOffset(5, 5, 2, 2),
            };
            Button.normal.background = raised;
            Button.hover.background = hovered;
            Button.active.background = pressed;
            Button.hover.textColor = Button.active.textColor = Text;
            Button.onNormal.background = Button.onHover.background = Button.onActive.background = pressed;
            Button.onNormal.textColor = Button.onHover.textColor = Button.onActive.textColor = Color.white;

            Row = new GUIStyle(Button) { alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };

            Clipped = new GUIStyle(Label) { wordWrap = false, clipping = TextClipping.Clip };
            Faint = new GUIStyle(Label);
            FaintClipped = new GUIStyle(Clipped);
            Faint.normal.textColor = FaintClipped.normal.textColor = new Color32(176, 170, 164, 255);
            Star = MakeStar();

            Field = new GUIStyle(Label)
            {
                border = new RectOffset(1, 1, 1, 1),
                padding = new RectOffset(4, 4, 2, 2),
                clipping = TextClipping.Clip,
                wordWrap = false,
            };
            Field.normal.background = pressed;
        }

        private static Texture2D MakeStar()
        {
            string[] rows = { "...#...", "...#...", "#######", ".#####.", "..###..", ".##.##.", ".#...#." };
            var texture = new Texture2D(7, 7) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 7; y++)
                for (int x = 0; x < 7; x++)
                    texture.SetPixel(x, 6 - y, rows[y][x] == '#' ? new Color32(250, 210, 90, 255) : new Color32(0, 0, 0, 0));
            texture.Apply();
            return texture;
        }

        private static Texture2D Bevel(Color face, Color topLeft, Color bottomRight)
        {
            var texture = new Texture2D(3, 3) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < 3; y++)
                for (int x = 0; x < 3; x++)
                    texture.SetPixel(x, y, x == 2 || y == 0 ? bottomRight : topLeft);
            texture.SetPixel(1, 1, face);
            texture.Apply();
            return texture;
        }

        public static void Box(Rect area, Color color)
        {
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);
        }

        public static void Outline(Rect area, Color color, float thickness)
        {
            Box(new Rect(area.x, area.y, area.width, thickness), color);
            Box(new Rect(area.x, area.yMax - thickness, area.width, thickness), color);
            Box(new Rect(area.x, area.y, thickness, area.height), color);
            Box(new Rect(area.xMax - thickness, area.y, thickness, area.height), color);
        }

        // Unity cuts the empty edges off sprites, and this draws only what is left. The area has to be in the
        // proportions of textureRect. Using the sprite's rect or bounds stretches it.
        public static void Picture(Rect area, Sprite sprite, float alpha = 1f)
        {
            Rect part = sprite.textureRect;
            Texture texture = sprite.texture;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTextureWithTexCoords(area, texture, new Rect(
                part.x / texture.width, part.y / texture.height,
                part.width / texture.width, part.height / texture.height));
            GUI.color = Color.white;
        }

        // At its own size, or smaller if it doesn't fit.
        public static void PictureInside(Rect area, Sprite sprite)
        {
            Vector2 size = sprite.textureRect.size;
            size *= Mathf.Min(1f, area.width / size.x, area.height / size.y);
            Picture(new Rect(area.center - size / 2f, size), sprite);
        }
    }
}
