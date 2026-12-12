using System.Collections.Generic;
using UnityEngine;

namespace JadedCustomLevels
{
    public partial class Editor
    {
        private enum Tool { Pencil, Box, Fill, Pick, Copy }

        private static readonly string[] ToolNames = { "Pencil", "Box", "Fill", "Pick", "Copy" };
        private const int MaxUndo = 100;

        private Tool tool = Tool.Pencil;
        private Piece piece = Piece.Of('#');

        private bool painting;  // dragging the pencil
        private bool selecting; // dragging a rectangle, for Box or Copy
        private bool erasing;   // the drag started with the right button
        private Vector2Int dragStart, lastCell;
        private char[,] stamp;  // what Copy picked up, from the bottom left

        private readonly List<char[][]> undo = new List<char[][]>();
        private readonly List<char[][]> redo = new List<char[][]>();

        private char Brush => erasing ? '.' : piece.Symbol;

        private void ChooseTool(Tool chosen)
        {
            tool = chosen;
            stamp = null;
        }

        private void ChoosePiece(Piece chosen)
        {
            piece = chosen;
            if (tool == Tool.Pick || tool == Tool.Copy) ChooseTool(Tool.Pencil);
        }

        private void UseTool()
        {
            Vector2Int cell = MouseCell();
            if (painting) ContinuePainting(cell);
            else if (selecting) ContinueSelecting(cell);
            else if (!OverPanels() && (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))) Press(cell, Input.GetMouseButtonDown(1));
        }

        private void Press(Vector2Int cell, bool right)
        {
            erasing = right;
            if (!right && (tool == Tool.Pick || Alt))
            {
                if (level.Inside(cell.x, cell.y)) ChoosePiece(Piece.Of(level.At(cell.x, cell.y)));
            }
            else if (tool == Tool.Copy && right)
            {
                stamp = null;
            }
            else if (tool == Tool.Copy && stamp != null)
            {
                Paste(cell);
            }
            else if (tool == Tool.Copy || (tool == Tool.Box && (right || piece.IsArea)))
            {
                selecting = true;
                dragStart = cell;
            }
            else if (tool == Tool.Fill && (right || piece.IsArea))
            {
                Fill(cell, Brush);
            }
            else
            {
                Remember();
                painting = true;
                lastCell = cell;
                Put(cell, Brush);
            }
        }

        private bool DragButtonHeld => Input.GetMouseButton(erasing ? 1 : 0);

        private void ContinuePainting(Vector2Int cell)
        {
            if (cell != lastCell && (erasing || piece.IsArea))
            {
                // The mouse can skip tiles between frames.
                int steps = Mathf.Max(Mathf.Abs(cell.x - lastCell.x), Mathf.Abs(cell.y - lastCell.y));
                for (int i = 1; i <= steps; i++)
                    Put(Vector2Int.RoundToInt(Vector2.Lerp(lastCell, cell, (float)i / steps)), Brush);
            }
            lastCell = cell;
            if (DragButtonHeld) return;
            painting = false;
            Changed();
        }

        private void ContinueSelecting(Vector2Int cell)
        {
            if (DragButtonHeld) return;
            selecting = false;
            RectInt area = Selection(cell);
            if (tool == Tool.Copy)
            {
                Copy(area);
                return;
            }
            Remember();
            foreach (Vector2Int inside in area.allPositionsWithin) Put(inside, Brush);
            Changed();
        }

        private RectInt Selection(Vector2Int cell)
        {
            Vector2Int from = Vector2Int.Min(dragStart, cell);
            Vector2Int to = Vector2Int.Max(dragStart, cell);
            return new RectInt(from, to - from + Vector2Int.one);
        }

        private void Copy(RectInt area)
        {
            stamp = new char[area.width, area.height];
            for (int x = 0; x < area.width; x++)
                for (int y = 0; y < area.height; y++)
                    stamp[x, y] = level.Inside(area.x + x, area.y + y) ? level.At(area.x + x, area.y + y) : '.';
            Say("Copied. Left-click to paste, right-click to copy something else.");
        }

        private void Paste(Vector2Int corner)
        {
            Remember();
            for (int x = 0; x < stamp.GetLength(0); x++)
                for (int y = 0; y < stamp.GetLength(1); y++)
                    if (stamp[x, y] != 'E' && stamp[x, y] != 'X') Put(corner + new Vector2Int(x, y), stamp[x, y]);
            Changed();
        }

        private void Fill(Vector2Int start, char symbol)
        {
            if (!level.Inside(start.x, start.y)) return;
            char from = level.At(start.x, start.y);
            if (from == symbol) return;

            Remember();
            var next = new Stack<Vector2Int>();
            next.Push(start);
            while (next.Count > 0)
            {
                Vector2Int cell = next.Pop();
                if (!level.Inside(cell.x, cell.y) || level.At(cell.x, cell.y) != from) continue;
                Put(cell, symbol);
                next.Push(cell + Vector2Int.up);
                next.Push(cell + Vector2Int.down);
                next.Push(cell + Vector2Int.left);
                next.Push(cell + Vector2Int.right);
            }
            Changed();
        }

        private void Put(Vector2Int cell, char symbol)
        {
            if (!level.Inside(cell.x, cell.y) || level.At(cell.x, cell.y) == symbol) return;
            if (symbol == 'E' || symbol == 'X') // a level has one of each, so this moves it
                foreach (Vector2Int old in level.Find(symbol)) SetTile(old, '.');
            SetTile(cell, symbol);
            unsaved = true;
            marksOutdated = true;
        }

        private void SetTile(Vector2Int cell, char symbol)
        {
            level.Set(cell.x, cell.y, symbol);
            Painter.Repaint(cell.x, cell.y);
        }

        // Call after finishing an edit. The slower updates wait for this.
        private void Changed()
        {
            marksOutdated = true;
            problem = level.Problem();
            Painter.Decorate();
        }

        private void Remember()
        {
            undo.Add(level.Copy());
            if (undo.Count > MaxUndo) undo.RemoveAt(0);
            redo.Clear();
        }

        private void Undo()
        {
            if (undo.Count == 0) Say("Nothing to undo.");
            else GoTo(undo, redo);
        }

        private void Redo()
        {
            if (redo.Count == 0) Say("Nothing to redo.");
            else GoTo(redo, undo);
        }

        private void GoTo(List<char[][]> from, List<char[][]> to)
        {
            if (painting || selecting) return;
            char[][] before = level.Copy();
            char[][] after = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
            to.Add(before);
            level.Restore(after);

            if (before.Length != after.Length || before[0].Length != after[0].Length)
            {
                Painter.PaintAll();
            }
            else
            {
                for (int y = 0; y < level.Height; y++)
                    for (int x = 0; x < level.Width; x++)
                        if (before[level.Height - 1 - y][x] != level.At(x, y)) Painter.Repaint(x, y);
            }
            unsaved = true;
            Changed();
        }
    }
}
