using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace JadedCustomLevels
{
    // A level as a grid of symbols, one per 0.5-unit tile. docs/making-a-level.md describes the file.
    public class LevelFile
    {
        public const int MinWidth = 32, MinHeight = 18, MaxSize = 400;

        public string Path;
        public string Name = "Untitled";
        public Theme Theme = Theme.All[0];
        public bool Wall;
        public bool Decorated = true;

        public int Width => rows[0].Length;
        public int Height => rows.Length;

        private char[][] rows; // top row first
        private readonly List<string> comments = new List<string>();

        public static LevelFile Blank(string name, int width, int height, Theme theme)
        {
            const int ground = 5;
            var level = new LevelFile { Name = name, Theme = theme, rows = new char[height][] };
            for (int row = 0; row < height; row++)
                level.rows[row] = new string(row < height - ground ? '.' : '#', width).ToCharArray();
            level.Set(4, ground, 'E');
            level.Set(width - 5, ground, 'X');
            return level;
        }

        public static LevelFile Load(string path)
        {
            var level = new LevelFile { Path = path };
            var map = new List<string>();
            bool inMap = false;
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.TrimEnd();
                if (line.Length == 0) continue;
                if (inMap) map.Add(line);
                else if (line == "map:") inMap = true;
                else if (line[0] == '#') level.comments.Add(line);
                else level.ReadSetting(line);
            }
            level.ReadMap(map);
            return level;
        }

        private void ReadSetting(string line)
        {
            int colon = line.IndexOf(':');
            if (colon < 0) return;
            string value = line.Substring(colon + 1).Trim();
            switch (line.Substring(0, colon))
            {
                case "name":
                    Name = value;
                    break;
                case "theme":
                    Theme = Theme.Of(value);
                    if (Theme == null) throw new Exception("There is no theme called '" + value + "'. Use " + string.Join(", ", Theme.All.Select(t => t.Id)) + ".");
                    break;
                case "background":
                    Wall = OneOf(value, "wall", "open");
                    break;
                case "decorations":
                    Decorated = OneOf(value, "on", "off");
                    break;
            }
        }

        private static bool OneOf(string value, string yes, string no)
        {
            if (value != yes && value != no) throw new Exception("'" + value + "' should be '" + yes + "' or '" + no + "'.");
            return value == yes;
        }

        private void ReadMap(List<string> map)
        {
            if (map.Count == 0) throw new Exception("The file has no 'map:' section.");
            int width = map.Max(line => line.Length);
            if (!FitsLimits(width, map.Count))
                throw new Exception("The map is " + width + " x " + map.Count + ". It has to be from " + MinWidth + " x " + MinHeight + " to " + MaxSize + " x " + MaxSize + ".");

            rows = map.Select(line => line.PadRight(width, '.').ToCharArray()).ToArray();
            for (int row = 0; row < rows.Length; row++)
            {
                int column = Array.FindIndex(rows[row], c => Piece.Symbols.IndexOf(c) < 0);
                if (column >= 0) throw new Exception("Unknown symbol '" + rows[row][column] + "' on map row " + (row + 1) + ", column " + (column + 1) + ".");
            }
        }

        public void Save()
        {
            var lines = new List<string>
            {
                "name: " + Name,
                "theme: " + Theme.Id,
                "background: " + (Wall ? "wall" : "open"),
                "decorations: " + (Decorated ? "on" : "off"),
                "",
            };
            lines.AddRange(comments);
            lines.Add("map:");
            lines.AddRange(rows.Select(row => new string(row)));

            // Finish writing the new file before touching the old one, in case the game dies halfway.
            string temp = Path + ".new";
            File.WriteAllLines(temp, lines);
            if (File.Exists(Path))
            {
                File.Copy(Path, Path + ".bak", true);
                File.Delete(Path);
            }
            File.Move(temp, Path);
        }

        // Why the level can't be played yet, or null if it can.
        public string Problem()
        {
            int starts = Find('E').Count, exits = Find('X').Count;
            if (starts != 1) return "The level needs one start. It has " + starts + ".";
            if (exits != 1) return "The level needs one exit. It has " + exits + ".";
            Piece odd = Piece.All.Find(p => p.Paired && Find(p.Symbol).Count % 2 == 1);
            return odd == null ? null : "One " + odd.Name.ToLower() + " has no partner.";
        }

        public static bool FitsLimits(int width, int height)
        {
            return width >= MinWidth && height >= MinHeight && width <= MaxSize && height <= MaxSize;
        }

        public bool Inside(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        // y counts up from the bottom. Outside the map this repeats the nearest edge tile.
        public char At(int x, int y)
        {
            x = Mathf.Clamp(x, 0, Width - 1);
            y = Mathf.Clamp(y, 0, Height - 1);
            return rows[Height - 1 - y][x];
        }

        public void Set(int x, int y, char symbol) => rows[Height - 1 - y][x] = symbol;

        // Left to right. Pairs depend on this order.
        public List<Vector2Int> Find(char symbol)
        {
            var found = new List<Vector2Int>();
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (At(x, y) == symbol) found.Add(new Vector2Int(x, y));
            return found;
        }

        public IEnumerable<Piece> PiecesUsed()
        {
            var used = new HashSet<char>(rows.SelectMany(row => row));
            return Piece.All.Where(p => used.Contains(p.Symbol));
        }

        public char[][] Copy() => rows.Select(row => (char[])row.Clone()).ToArray();

        public void Restore(char[][] copy) => rows = copy.Select(row => (char[])row.Clone()).ToArray();

        // Negative numbers remove tiles. New space continues the ground, spikes or water at the old edge.
        public bool Resize(int left, int right, int top, int bottom)
        {
            int width = Width + left + right, height = Height + top + bottom;
            if (!FitsLimits(width, height)) return false;

            var resized = new char[height][];
            for (int row = 0; row < height; row++)
            {
                resized[row] = new char[width];
                int y = height - 1 - row - bottom;
                for (int column = 0; column < width; column++)
                {
                    int x = column - left;
                    char symbol = At(x, y);
                    bool keep = Inside(x, y) || "#^~w".IndexOf(symbol) >= 0;
                    resized[row][column] = keep ? symbol : '.';
                }
            }
            rows = resized;
            return true;
        }
    }
}
