using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace JadedCustomLevels
{
    // A set of connected levels in one file. docs/making-a-level.md describes the file.
    // A level on its own, in a .txt file, counts as a map with one level.
    public class Map
    {
        public const string Extension = ".jadedmap";
        private const string Heading = "jaded map 1", Divider = "--- level ---"; // no line of a level looks like these
        private const int MaxLevels = 99, MaxBytes = 5000000;

        public string Path;
        public string Title = "Untitled", Author = "", About = "";
        public int Version = 1;
        public string Id; // the same in every version of a map, whatever the file is called
        public bool Single;
        public readonly List<LevelFile> Levels = new List<LevelFile>();

        private bool shared; // since the last change. The next change makes a new version
        private string oldPath; // set when a new title changes the file's name

        public static string NewId() => Guid.NewGuid().ToString("N");

        public string FileName => System.IO.Path.GetFileName(Path);

        // What progress is stored under.
        public string Key => Single ? "file " + FileName : Id;

        public static Map New(string title, string author, LevelFile first)
        {
            var map = new Map { Title = title, Author = author, Id = NewId() };
            map.Path = FreePath(Plugin.MapFolder, title, Extension);
            map.Add(first);
            return map;
        }

        public static Map Load(string path)
        {
            if (!File.Exists(path)) throw new Exception("The file isn't there anymore.");
            if (new FileInfo(path).Length > MaxBytes) throw new Exception("The file is too big to be a map.");
            string[] lines = File.ReadAllLines(path);
            var map = new Map { Path = path };
            if (!path.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
            {
                map.Single = true;
                map.Add(LevelFile.Read(lines));
                map.Title = map.Levels[0].Name;
                return map;
            }

            if (lines.Length == 0 || !lines[0].StartsWith("jaded map ")) throw new Exception("This isn't a Jaded map.");
            if (lines[0].Trim() != Heading) throw new Exception("This map needs a newer version of the mod.");
            List<int> starts = Enumerable.Range(0, lines.Length).Where(i => lines[i].TrimEnd() == Divider).ToList();
            if (starts.Count == 0) throw new Exception("The map has no levels.");
            if (starts.Count > MaxLevels) throw new Exception("The map has more than " + MaxLevels + " levels.");
            map.ReadHeader(lines.Skip(1).Take(starts[0] - 1));
            for (int i = 0; i < starts.Count; i++)
            {
                int end = i + 1 < starts.Count ? starts[i + 1] : lines.Length;
                try
                {
                    map.Add(LevelFile.Read(lines.Skip(starts[i] + 1).Take(end - starts[i] - 1)));
                }
                catch (Exception e)
                {
                    throw new Exception("Level " + (i + 1) + ": " + e.Message);
                }
            }
            return map;
        }

        private void ReadHeader(IEnumerable<string> lines)
        {
            foreach (string line in lines)
            {
                int colon = line.IndexOf(':');
                if (colon < 0) continue;
                string value = line.Substring(colon + 1).Trim();
                switch (line.Substring(0, colon))
                {
                    case "title":
                        Title = Shorten(value, 60);
                        break;
                    case "author":
                        Author = Shorten(value, 40);
                        break;
                    case "about":
                        About = Shorten(value, 200);
                        break;
                    case "version":
                        int.TryParse(value, out Version);
                        break;
                    case "id":
                        Id = value;
                        break;
                    case "shared":
                        shared = value == "yes";
                        break;
                }
            }
            if (string.IsNullOrEmpty(Id)) Id = "file " + FileName; // written by hand
        }

        private static string Shorten(string text, int length) => text.Length <= length ? text : text.Substring(0, length);

        public void Save() => Save(false);

        private void Save(bool sharing)
        {
            if (Single)
            {
                WriteSafely(Path, Levels[0].Lines());
                return;
            }
            if (shared && !sharing) Version++;
            shared = sharing;
            var lines = new List<string>
            {
                Heading, "title: " + Title, "author: " + Author, "about: " + About,
                "version: " + Version, "id: " + Id, "shared: " + (shared ? "yes" : "no"),
            };
            foreach (LevelFile level in Levels)
            {
                lines.Add("");
                lines.Add(Divider);
                lines.AddRange(level.Lines());
            }
            WriteSafely(Path, lines);
            if (oldPath != null && File.Exists(oldPath)) File.Delete(oldPath);
            oldPath = null;
        }

        // Finish writing the new file before touching the old one, in case the game dies halfway.
        private static void WriteSafely(string path, IEnumerable<string> lines)
        {
            string temp = path + ".new";
            File.WriteAllLines(temp, lines);
            if (File.Exists(path))
            {
                File.Copy(path, path + ".bak", true);
                File.Delete(path);
            }
            File.Move(temp, path);
        }

        public void MarkShared()
        {
            if (!Single) Save(true);
        }

        public void SetTitle(string title)
        {
            if (title == Title) return;
            Title = title;
            if (oldPath != null && System.IO.Path.GetFileName(oldPath) == SafeName(title) + Extension)
            {
                Path = oldPath; // changed back
                oldPath = null;
                return;
            }
            if (oldPath == null) oldPath = Path;
            Path = FreePath(Plugin.MapFolder, title, Extension);
        }

        // Why this map can't be played from start to end, or null if it can.
        public string Problem()
        {
            foreach (LevelFile level in Levels)
            {
                string problem = level.Problem();
                if (problem != null) return level.Name + ": " + problem;
            }
            return null;
        }

        // The level that a level's exit leads to, or null if that is the end.
        public LevelFile After(LevelFile level)
        {
            if (Single)
            {
                if (level.Next == "") return null;
                // Never outside the levels folder, because the file may come from someone else.
                if (System.IO.Path.GetFileName(level.Next) != level.Next) throw new Exception("'" + level.Next + "' can't be a level.");
                string path = System.IO.Path.Combine(Plugin.Folder, level.Next);
                if (!File.Exists(path)) throw new Exception("Can't play " + level.Next + ": the file isn't in the levels folder.");
                return Load(path).Levels[0];
            }
            if (level.Next == LevelFile.End) return null;
            if (level.Next == "") return Levels.ElementAtOrDefault(Levels.IndexOf(level) + 1);
            return Find(level.Next) ?? throw new Exception("This map has no level called " + level.Next + ".");
        }

        public LevelFile Find(string name) => Levels.Find(l => l.Name == name);

        public void Add(LevelFile level, int at = -1)
        {
            level.Map = this;
            if (level.Name == "") level.Name = "Untitled";
            if (!Single) level.Name = FreeName(level.Name);
            Levels.Insert(at < 0 ? Levels.Count : at, level);
        }

        public bool Full => Levels.Count >= MaxLevels;

        public void Remove(LevelFile level)
        {
            Levels.Remove(level);
            foreach (LevelFile other in Levels.Where(l => l.Next == level.Name)) other.Next = "";
        }

        public void Rename(LevelFile level, string name)
        {
            foreach (LevelFile other in Levels.Where(l => l.Next == level.Name)) other.Next = name;
            level.Name = name;
        }

        // Exits find levels by name, so two can't share one.
        public bool NameTaken(string name, LevelFile except = null)
        {
            return name == LevelFile.End || Levels.Any(l => l != except && l.Name == name);
        }

        private string FreeName(string name)
        {
            string free = name;
            for (int i = 2; NameTaken(free); i++) free = name + " (" + i + ")";
            return free;
        }

        // Copies a single level, and every level its exit leads on to, into a new map.
        public Map MakeMap(string author)
        {
            var files = new List<string>();
            var found = new List<LevelFile>();
            for (LevelFile level = Levels[0]; level != null && !files.Contains(level.Map.FileName) && found.Count < MaxLevels; level = After(level))
            {
                files.Add(level.Map.FileName);
                found.Add(level);
            }
            string last = found.Last().Next; // only set if the levels go round in a circle
            var map = New(Title, author, found[0].Clone());
            foreach (LevelFile level in found.Skip(1)) map.Add(level.Clone());
            foreach (LevelFile level in map.Levels) level.Next = "";
            int back = files.IndexOf(last);
            if (back >= 0) map.Levels.Last().Next = map.Levels[back].Name;
            return map;
        }

        public static string FreePath(string folder, string title, string extension)
        {
            string name = SafeName(title);
            string path = System.IO.Path.Combine(folder, name + extension);
            for (int i = 2; File.Exists(path); i++) path = System.IO.Path.Combine(folder, name + " " + i + extension);
            return path;
        }

        private static string SafeName(string title)
        {
            char[] bad = System.IO.Path.GetInvalidFileNameChars();
            string name = new string(title.Take(60).Select(c => bad.Contains(c) ? '-' : c).ToArray()).Trim(' ', '.');
            if (name.Length == 0) return "Map";
            return ReservedNames.Contains(name.Split('.')[0].ToUpperInvariant()) ? name + " map" : name;
        }

        // Windows doesn't allow files with these names.
        private static readonly string[] ReservedNames = new[] { "CON", "PRN", "AUX", "NUL" }
            .Concat(Enumerable.Range(1, 9).SelectMany(i => new[] { "COM" + i, "LPT" + i })).ToArray();

        public bool SameLevels(Map other)
        {
            return Levels.SelectMany(l => l.Lines()).SequenceEqual(other.Levels.SelectMany(l => l.Lines()));
        }

        // A copy of its own, with nothing tying it to this one.
        public Map Copy(string title)
        {
            Map copy;
            if (Single)
            {
                copy = new Map { Single = true, Title = title, Path = FreePath(Plugin.Folder, title, ".txt") };
                copy.Add(Levels[0].Clone());
                copy.Levels[0].Name = title;
                return copy;
            }
            copy = New(title, Author, Levels[0].Clone());
            copy.About = About;
            foreach (LevelFile level in Levels.Skip(1)) copy.Add(level.Clone());
            return copy;
        }
    }
}
