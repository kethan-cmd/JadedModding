using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace JadedCustomLevels
{
    // A level as a grid of symbols, one per 0.5-unit tile. docs/making-a-level.md describes the file.
    public class LevelFile
    {
        public const int MinWidth = 32, MinHeight = 18, MaxSize = 400, MaxWaves = 9;
        public const string End = "end";

        public Map Map; // the map it belongs to
        public string Name = "Untitled";
        public Theme Theme = Theme.All[0];
        public bool Wall;
        public bool Decorated = true;
        public bool Locked; // the doors stay shut until every enemy is beaten
        public Moves Without; // moves the player can't use
        public bool ChargedSpin; // the attack that was cut from the game
        public Modifiers Modifiers; // optional changes to how the moves behave

        // Where the exit leads. In a map: another level's name, End, or empty for the next level in the list.
        // In a single level: another level's file name, or empty for the real game.
        public string Next = "";

        public int Width => rows[0].Length;
        public int Height => rows.Length;

        private char[][] rows; // top row first
        // Enemies in the map are the first wave. The rest are here by wave number, so 0 and 1 stay empty.
        private Dictionary<Vector2Int, char>[] waves = NoWaves();

        private readonly List<string> comments = new List<string>();

        private static Dictionary<Vector2Int, char>[] NoWaves()
        {
            return Enumerable.Range(0, MaxWaves + 1).Select(i => new Dictionary<Vector2Int, char>()).ToArray();
        }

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

        public static LevelFile Read(IEnumerable<string> lines)
        {
            var level = new LevelFile();
            var map = new List<string>();
            bool inMap = false;
            foreach (string raw in lines)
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
            string key = line.Substring(0, colon), value = line.Substring(colon + 1).Trim();
            if (key.StartsWith("wave "))
            {
                ReadWave(key.Substring(5), value);
                return;
            }
            switch (key)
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
                case "doors":
                    Locked = OneOf(value, "locked", "open");
                    break;
                case "without":
                    Without = ReadNames(value, MoveNames, "move").Aggregate(Moves.None, (all, move) => all | move);
                    break;
                case "charged spin":
                    ChargedSpin = OneOf(value, "on", "off");
                    break;
                case "modifiers":
                    Modifiers = ReadNames(value, ModifierNames, "modifier").Aggregate(Modifiers.None, (all, modifier) => all | modifier);
                    break;
                case "next":
                    Next = value;
                    break;
                case "decorations":
                    Decorated = OneOf(value, "on", "off");
                    break;
            }
        }

        public static readonly Dictionary<Moves, string> MoveNames = new Dictionary<Moves, string>
        {
            { Moves.Jump, "jump" }, { Moves.WallJump, "wall jump" }, { Moves.Dash, "dash" }, { Moves.Attack, "attack" }, { Moves.Slam, "slam" },
        };

        public static readonly Dictionary<Modifiers, string> ModifierNames = new Dictionary<Modifiers, string>
        {
            { Modifiers.FullSpin, "full spin" },
            { Modifiers.NoDashCancel, "no dash cancel" },
            { Modifiers.NoInfiniteDash, "no infinite dash" },
        };

        public bool Has(Modifiers modifier) => (Modifiers & modifier) != 0;

        // "dash, slam" as the moves or modifiers with those names.
        private static List<T> ReadNames<T>(string value, Dictionary<T, string> names, string what)
        {
            var found = new List<T>();
            foreach (string name in value.Split(',').Select(n => n.Trim()).Where(n => n != ""))
            {
                if (!names.ContainsValue(name)) throw new Exception("There is no " + what + " called '" + name + "'. Use " + string.Join(", ", names.Values) + ".");
                found.Add(names.First(n => n.Value == name).Key);
            }
            return found;
        }

        // "B 14 5, P 25 8" is a Brrmite at 14, 5 and a Peakling at 25, 8.
        private void ReadWave(string numberText, string value)
        {
            if (!int.TryParse(numberText, out int number) || number < 2 || number > MaxWaves)
                throw new Exception("Waves are numbered from 2 to " + MaxWaves + ". The first wave is in the map.");
            foreach (string entry in value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = entry.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 3 || parts[0].Length != 1 || Piece.Of(parts[0][0])?.Kind != Kind.Enemy
                    || !int.TryParse(parts[1], out int x) || !int.TryParse(parts[2], out int y))
                    throw new Exception("Wave " + number + " has '" + entry.Trim() + "'. It should be an enemy and its position, like 'B 14 5'.");
                waves[number][new Vector2Int(x, y)] = parts[0][0];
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

        public List<string> Lines()
        {
            var lines = new List<string>
            {
                "name: " + Name,
                "theme: " + Theme.Id,
                "background: " + (Wall ? "wall" : "open"),
                "decorations: " + (Decorated ? "on" : "off"),
                "doors: " + (Locked ? "locked" : "open"),
            };
            if (Without != Moves.None) lines.Add("without: " + string.Join(", ", MoveNames.Where(m => (Without & m.Key) != 0).Select(m => m.Value)));
            if (ChargedSpin) lines.Add("charged spin: on");
            if (Modifiers != Modifiers.None) lines.Add("modifiers: " + string.Join(", ", ModifierNames.Where(m => Has(m.Key)).Select(m => m.Value)));
            if (Next != "") lines.Add("next: " + Next);
            for (int number = 2; number <= MaxWaves; number++)
                if (waves[number].Count > 0)
                    lines.Add("wave " + number + ": " + string.Join(", ", waves[number].Select(e => e.Value + " " + e.Key.x + " " + e.Key.y)));
            lines.Add("");
            lines.AddRange(comments);
            lines.Add("map:");
            lines.AddRange(rows.Select(row => new string(row)));
            return lines;
        }

        public LevelFile Clone() => Read(Lines());

        // Why the level can't be played yet, or null if it can.
        public string Problem()
        {
            int starts = Find('E').Count, exits = Find('X').Count;
            if (starts != 1) return "The level needs one start. It has " + starts + ".";
            if (exits != 1) return "The level needs one exit. It has " + exits + ".";
            Piece odd = Piece.All.Find(p => p.Paired && Find(p.Symbol).Count % 2 == 1);
            if (odd != null) return "One " + odd.Name.ToLower() + " has no partner.";
            for (int number = 1; number <= MaxWaves; number++)
            {
                foreach (var enemy in Wave(number))
                {
                    string name = "The " + Piece.Of(enemy.Value).Name + " at " + enemy.Key.x + ", " + enemy.Key.y + " in wave " + number;
                    if (!Inside(enemy.Key.x, enemy.Key.y)) return name + " is outside the map.";
                    if (At(enemy.Key.x, enemy.Key.y) == '#') return name + " is inside the ground.";
                    if (Locked && !LevelBuilder.BetweenDoors(this, enemy.Key)) return name + " is behind a locked door.";
                }
            }
            return null;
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

        public void Set(int x, int y, char symbol)
        {
            rows[Height - 1 - y][x] = symbol;
            if (symbol != '#') return;
            foreach (var wave in waves) wave.Remove(new Vector2Int(x, y));
        }

        // The number of the last wave that has anything in it.
        public int WaveCount => Mathf.Max(1, Array.FindLastIndex(waves, wave => wave.Count > 0));

        public Dictionary<Vector2Int, char> Wave(int number)
        {
            if (number > 1) return waves[number];
            var first = new Dictionary<Vector2Int, char>();
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (Piece.Enemies.Contains(At(x, y))) first[new Vector2Int(x, y)] = At(x, y);
            return first;
        }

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
            var used = new HashSet<char>(rows.SelectMany(row => row).Concat(waves.SelectMany(wave => wave.Values)));
            return Piece.All.Where(p => used.Contains(p.Symbol));
        }

        // The map and the waves at one moment, for undo.
        public class Snapshot
        {
            public char[][] Rows;
            public Dictionary<Vector2Int, char>[] Waves;

            public Snapshot Clone() => new Snapshot
            {
                Rows = Rows.Select(row => (char[])row.Clone()).ToArray(),
                Waves = Waves.Select(wave => new Dictionary<Vector2Int, char>(wave)).ToArray(),
            };
        }

        public Snapshot Copy() => new Snapshot { Rows = rows, Waves = waves }.Clone();

        public void Restore(Snapshot snapshot)
        {
            Snapshot copy = snapshot.Clone();
            rows = copy.Rows;
            waves = copy.Waves;
        }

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
            var moved = new Vector2Int(left, bottom);
            waves = waves.Select(wave => wave.Where(e => Inside(e.Key.x + left, e.Key.y + bottom))
                .ToDictionary(e => e.Key + moved, e => e.Value)).ToArray();
            return true;
        }
    }
}
