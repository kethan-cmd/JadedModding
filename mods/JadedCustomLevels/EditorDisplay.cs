using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace JadedCustomLevels
{
    public partial class Editor
    {
        private const float PanelWidth = 134f, BarHeight = 19f, StatusHeight = 15f;

        private static readonly Color PitColor = new Color32(176, 44, 52, 255);
        private static readonly Color VentColor = new Color32(160, 190, 200, 255);
        private static readonly Color WaterColor = new Color32(60, 110, 190, 255);

        private bool showGrid = true;
        private Vector2 paletteScroll;

        // Everything the tilemaps don't show while editing.
        private readonly List<(Piece Piece, Vector2Int Cell, float Alpha)> marks = new List<(Piece, Vector2Int, float)>();
        private bool marksOutdated;

        private static bool OverPanels()
        {
            Vector2 mouse = Ui.Mouse;
            return mouse.x < PanelWidth || mouse.y < BarHeight || mouse.y > Ui.Height - StatusHeight;
        }

        private void OnGUI()
        {
            if (MapScreen.IsOpen) return;
            Ui.Begin();
            if (CustomLevel.Busy || (CustomLevel.Editing && !ready))
            {
                Ui.Box(Ui.Window, Color.black);
                GUI.Label(Ui.Window, "Loading", Ui.Centered);
                return;
            }
            if (CustomLevel.Editing)
            {
                if (Event.current.type == EventType.Repaint) DrawOverlay();
                GUI.enabled = dialog == Dialog.None;
                DrawPalette();
                DrawBar();
                DrawStatus();
                GUI.enabled = true;
                if (dialog != Dialog.None) DrawDialog();
            }
            else if (CustomLevel.Testing)
            {
                GUI.Label(new Rect(Ui.Width - 124f, Ui.Height - 16f, 120f, 14f), Plugin.EditorKey.Value + ": back to the editor", Ui.RightAligned);
            }
            DrawMessage(StatusHeight + 6f);
        }

        public static void DrawMessage(float fromBottom)
        {
            if (message == null || Time.unscaledTime > messageUntil) return;
            float width = Mathf.Min(Ui.Width - 20f, Ui.Centered.CalcSize(new GUIContent(message)).x + 12f);
            var area = new Rect(Mathf.Round((Ui.Width - width) / 2f), Ui.Height - fromBottom - 16f, width, 16f);
            Ui.Box(area, Color.black);
            GUI.Label(area, message, Ui.Centered);
        }

        private Vector2 ToGui(Vector2 world)
        {
            float perUnit = Ui.Height / (2f * zoom);
            return new Vector2(Ui.Width / 2f + (world.x - view.x) * perUnit, Ui.Height / 2f - (world.y - view.y) * perUnit);
        }

        private Rect AreaToGui(float left, float bottom, float width, float height)
        {
            Vector2 topLeft = ToGui(new Vector2(left, bottom + height));
            Vector2 bottomRight = ToGui(new Vector2(left + width, bottom));
            return Rect.MinMaxRect(topLeft.x, topLeft.y, bottomRight.x, bottomRight.y);
        }

        private Rect CellsToGui(int x, int y, int width, int height) => AreaToGui(x * Tile, y * Tile, width * Tile, height * Tile);

        private void DrawOverlay()
        {
            if (marksOutdated) FindMarks();
            Rect map = CellsToGui(0, 0, level.Width, level.Height);
            DrawOutside(map);
            if (showGrid) DrawGrid(map);
            Ui.Outline(map, Color.white, Ui.Pixel);

            foreach (var mark in marks) DrawMark(mark.Piece, mark.Cell, mark.Alpha);
            foreach (Piece paired in Piece.All.Where(p => p.Paired)) DrawPairs(paired);
            if (dialog == Dialog.None && !OverPanels()) DrawTool();
        }

        private void FindMarks()
        {
            marksOutdated = false;
            marks.Clear();
            for (int y = 0; y < level.Height; y++)
            {
                for (int x = 0; x < level.Width; x++)
                {
                    char symbol = level.At(x, y);
                    var cell = new Vector2Int(x, y);
                    if (".#^=".IndexOf(symbol) < 0) marks.Add((Piece.Of(symbol), cell, IsOtherWave(cell) ? 0.3f : 1f));
                }
            }
            if (wave == 1) return;
            foreach (var enemy in level.Wave(wave)) marks.Add((Piece.Of(enemy.Value), enemy.Key, 1f));
        }

        private static void DrawOutside(Rect map)
        {
            var shade = new Color(0f, 0f, 0f, 0.55f);
            float left = Mathf.Max(0f, map.x), right = Mathf.Min(Ui.Width, map.xMax);
            float top = Mathf.Max(0f, map.y), bottom = Mathf.Min(Ui.Height, map.yMax);
            Ui.Box(Rect.MinMaxRect(0f, 0f, Ui.Width, top), shade);
            Ui.Box(Rect.MinMaxRect(0f, bottom, Ui.Width, Ui.Height), shade);
            Ui.Box(Rect.MinMaxRect(0f, top, left, bottom), shade);
            Ui.Box(Rect.MinMaxRect(right, top, Ui.Width, bottom), shade);
        }

        private void DrawGrid(Rect map)
        {
            float cell = map.width / level.Width;
            if (cell < 4f) return;
            var color = new Color(1f, 1f, 1f, 0.1f);
            for (int x = 1; x < level.Width; x++)
            {
                float at = map.x + x * cell;
                if (at > 0f && at < Ui.Width) Ui.Box(new Rect(at, map.y, Ui.Pixel, map.height), color);
            }
            for (int y = 1; y < level.Height; y++)
            {
                float at = map.y + y * cell;
                if (at > 0f && at < Ui.Height) Ui.Box(new Rect(map.x, at, map.width, Ui.Pixel), color);
            }
        }

        private void DrawMark(Piece marked, Vector2Int cell, float alpha)
        {
            const float margin = 60f; // pictures can be bigger than their tile
            Rect area = CellsToGui(cell.x, cell.y, 1, 1);
            if (area.xMax < PanelWidth - margin || area.x > Ui.Width + margin) return;
            if (area.yMax < -margin || area.y > Ui.Height + margin) return;

            switch (marked.Symbol)
            {
                case 'E':
                case 'X':
                    Rect door = CellsToGui(cell.x, cell.y, 1, 2);
                    Ui.Box(door, new Color(1f, 1f, 1f, 0.25f));
                    Ui.Outline(door, Color.white, 1f);
                    GUI.Label(new Rect(door.center.x - 20f, door.y - 13f, 40f, 12f), marked.Name, Ui.Centered);
                    break;
                case '~':
                    Ui.Box(area, Faded(PitColor));
                    break;
                case 'v':
                    Ui.Box(area, Faded(VentColor));
                    break;
                case 'w':
                    Ui.Box(area, Faded(WaterColor));
                    break;
                default:
                    DrawInPlace(marked, cell, alpha);
                    break;
            }
        }

        private static Color Faded(Color color) => new Color(color.r, color.g, color.b, 0.5f);

        // Where and how big it will be in the level.
        private void DrawInPlace(Piece shown, Vector2Int cell, float alpha)
        {
            Sprite sprite = Library.Picture(shown);
            if (sprite == null) return;
            Vector2 size = sprite.textureRect.size / sprite.pixelsPerUnit;
            Vector2 corner = (Vector2)sprite.bounds.min + sprite.textureRectOffset / sprite.pixelsPerUnit;
            Vector2 position = LevelBuilder.Position(shown, cell) + corner;
            // Enemies land on the ground as soon as the level starts, so show them there.
            if (shown.Sit == Sit.Floor) position.y = cell.y * Tile;
            Ui.Picture(AreaToGui(position.x, position.y, size.x, size.y), sprite, alpha);
        }

        private void DrawPairs(Piece paired)
        {
            List<Vector2Int> ends = level.Find(paired.Symbol);
            for (int i = 0; i + 1 < ends.Count; i += 2)
            {
                Vector2 from = ToGui(LevelBuilder.Position(paired, ends[i]));
                Vector2 to = ToGui(LevelBuilder.Position(paired, ends[i + 1]));
                int dots = Mathf.CeilToInt(Vector2.Distance(from, to) / 6f);
                for (int dot = 1; dot < dots; dot++)
                {
                    Vector2 at = Vector2.Lerp(from, to, (float)dot / dots);
                    Ui.Box(new Rect(at.x - 1f, at.y - 1f, 2f, 2f), Color.white);
                }
            }
        }

        private void DrawTool()
        {
            Vector2Int cell = MouseCell();
            if (selecting)
            {
                RectInt area = Selection(cell);
                Rect shown = CellsToGui(area.x, area.y, area.width, area.height);
                Ui.Box(shown, erasing ? new Color(1f, 0.2f, 0.2f, 0.25f) : new Color(1f, 1f, 1f, 0.25f));
                Ui.Outline(shown, Color.white, 1f);
                GUI.Label(new Rect(shown.center.x - 30f, shown.y - 13f, 60f, 12f), area.width + " x " + area.height, Ui.Centered);
            }
            else if (tool == Tool.Copy && stamp != null)
            {
                DrawStamp(cell);
            }
            else if (level.Inside(cell.x, cell.y))
            {
                if (tool == Tool.Pencil && !painting && piece.Kind != Kind.Tile) DrawInPlace(piece, cell, 0.5f);
                Ui.Outline(CellsToGui(cell.x, cell.y, 1, 1), Color.white, 1f);
            }
        }

        private void DrawStamp(Vector2Int corner)
        {
            int width = stamp.GetLength(0), height = stamp.GetLength(1);
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    if (".EX".IndexOf(stamp[x, y]) < 0) Ui.Box(CellsToGui(corner.x + x, corner.y + y, 1, 1), new Color(1f, 1f, 1f, 0.35f));
            Ui.Outline(CellsToGui(corner.x, corner.y, width, height), Color.white, 1f);
        }

        private void DrawPalette()
        {
            const int columns = 4;
            const float slot = 30f, heading = 13f;
            var groups = new[] { ("Tiles", Kind.Tile), ("Objects", Kind.Object), ("Enemies", Kind.Enemy) };
            int Rows(Kind kind) => Mathf.CeilToInt(Piece.All.Count(p => p.Kind == kind) / (float)columns);

            var panel = new Rect(0f, BarHeight, PanelWidth, Ui.Height - BarHeight - StatusHeight);
            Ui.Box(panel, Ui.Panel);
            float height = groups.Sum(g => heading + Rows(g.Item2) * slot) + 6f;
            paletteScroll = GUI.BeginScrollView(panel, paletteScroll, new Rect(0f, 0f, PanelWidth, height), GUIStyle.none, GUIStyle.none);

            float top = 1f;
            foreach (var (title, kind) in groups)
            {
                GUI.Label(new Rect(5f, top, 100f, heading), title, Ui.Label);
                if (kind == Kind.Enemy) DrawWaveChoice(top);
                top += heading;
                int i = 0;
                foreach (Piece shown in Piece.All.Where(p => p.Kind == kind))
                {
                    DrawSlot(shown, new Rect(7f + i % columns * slot, top + i / columns * slot, slot - 1f, slot - 1f));
                    i++;
                }
                top += Rows(kind) * slot;
            }
            GUI.EndScrollView();
        }

        private void DrawWaveChoice(float top)
        {
            const string about = "Each wave appears once the one before it is beaten.";
            if (GUI.Button(new Rect(66f, top, 13f, 12f), new GUIContent("<", about), Ui.Button)) ChangeWave(-1);
            GUI.Label(new Rect(79f, top, 34f, 12f), new GUIContent("Wave " + wave, about), Ui.Centered);
            if (GUI.Button(new Rect(113f, top, 13f, 12f), new GUIContent(">", about), Ui.Button)) ChangeWave(1);
        }

        private void DrawSlot(Piece shown, Rect area)
        {
            bool chosen = shown == piece;
            var content = new GUIContent("", shown.Name + " (" + shown.Symbol + "). " + shown.Help);
            if (GUI.Toggle(area, chosen, content, Ui.Button) != chosen) ChoosePiece(shown);
            if (Event.current.type != EventType.Repaint) return;

            Sprite sprite = null;
            if (shown.Kind == Kind.Tile) sprite = Painter.Picture(shown.Symbol);
            else if (shown.Symbol != 'v') sprite = Library.Picture(shown);

            if (sprite != null) Ui.PictureInside(new Rect(area.x + 3f, area.y + 3f, area.width - 6f, area.height - 6f), sprite);
            else if (shown.Symbol == '~') Ui.Box(new Rect(area.x + 6f, area.y + 6f, 17f, 17f), PitColor);
            else if (shown.Symbol == 'w') Ui.Box(new Rect(area.x + 6f, area.y + 6f, 17f, 17f), WaterColor);
            else GUI.Label(area, shown.Name, Ui.Centered);
            if (chosen) Ui.Outline(area, Color.white, 1f);
        }

        private void DrawBar()
        {
            Ui.Box(new Rect(0f, 0f, Ui.Width, BarHeight), Ui.Panel);
            GUILayout.BeginArea(new Rect(2f, 1f, Ui.Width - 4f, BarHeight - 2f));
            GUILayout.BeginHorizontal();
            if (BarButton("Play")) Play(null);
            if (BarButton("Save")) Save();
            if (BarButton("Undo")) Undo();
            if (BarButton("Redo")) Redo();
            GUILayout.Space(8f);
            for (int i = 0; i < ToolNames.Length; i++)
                if (BarToggle(ToolNames[i], tool == (Tool)i) && tool != (Tool)i) ChooseTool((Tool)i);
            GUILayout.Space(8f);
            showGrid = BarToggle("Grid", showGrid);
            GUILayout.Space(8f);
            if (BarButton("Level")) Show(Dialog.Level);
            if (BarButton("Map")) Show(Dialog.Map);
            if (BarButton("All maps")) OpenMaps();
            if (BarButton("Help")) Show(Dialog.Help);
            if (BarButton("Leave")) AskLeave();
            GUILayout.FlexibleSpace();
            GUILayout.Label((map.Single ? "" : map.Title + ", ") + level.Name + (unsaved ? " *" : ""), Ui.RightAligned);
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private static bool BarButton(string text) => GUILayout.Button(text, Ui.Button, GUILayout.ExpandWidth(false));

        private static bool BarToggle(string text, bool on) => GUILayout.Toggle(on, text, Ui.Button, GUILayout.ExpandWidth(false));

        private void DrawStatus()
        {
            var bar = new Rect(0f, Ui.Height - StatusHeight, Ui.Width, StatusHeight);
            Ui.Box(bar, Ui.Panel);

            string left = GUI.tooltip;
            Vector2Int cell = MouseCell();
            if (left == "" && !OverPanels() && level.Inside(cell.x, cell.y))
                left = cell.x + ", " + cell.y + "  " + Piece.Of(Seen(cell)).Name;
            string right = problem ?? level.Width + " x " + level.Height + ", " + level.Theme.Name;

            var text = new Rect(4f, bar.y, Ui.Width - 8f, StatusHeight);
            GUI.Label(text, left, Ui.Label);
            GUI.Label(text, right, Ui.RightAligned);
        }
    }
}
