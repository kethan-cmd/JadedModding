using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using BepInEx;

namespace JadedCustomLevels
{
    // What the player has done in each map. It has its own file, so the game's save stays out of it.
    public static class Progress
    {
        public class Record
        {
            public bool Favorite, Finished;
            public string Level = ""; // where Continue goes
            public readonly HashSet<string> Done = new HashSet<string>();
            public float Best;    // seconds, or 0 if there is no time yet
            public float Elapsed; // on the run that Continue picks up, or negative if it didn't start at the first level
            public long Played;   // when, in ticks
        }

        private static string Path => System.IO.Path.Combine(Paths.ConfigPath, "jadedmodding.customlevels.progress.txt");

        private static Dictionary<string, Record> records;

        public static Record Of(Map map)
        {
            if (records == null) Load();
            if (!records.TryGetValue(map.Key, out Record record)) records[map.Key] = record = new Record();
            return record;
        }

        private static void Load()
        {
            records = new Dictionary<string, Record>();
            if (!File.Exists(Path)) return;
            Record record = null;
            foreach (string line in File.ReadAllLines(Path))
            {
                if (line.StartsWith("map: ")) records[line.Substring(5)] = record = new Record();
                int colon = line.IndexOf(": ", StringComparison.Ordinal);
                if (record == null || colon < 0) continue;
                string value = line.Substring(colon + 2);
                switch (line.Substring(0, colon))
                {
                    case "favorite":
                        record.Favorite = true;
                        break;
                    case "finished":
                        record.Finished = true;
                        break;
                    case "level":
                        record.Level = value;
                        break;
                    case "done":
                        record.Done.Add(value);
                        break;
                    case "best":
                        float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out record.Best);
                        break;
                    case "elapsed":
                        float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out record.Elapsed);
                        break;
                    case "played":
                        long.TryParse(value, out record.Played);
                        break;
                }
            }
        }

        public static void Save()
        {
            var lines = new List<string>();
            foreach (var entry in records)
            {
                Record record = entry.Value;
                if (record.Played == 0 && !record.Favorite) continue;
                lines.Add("map: " + entry.Key);
                if (record.Favorite) lines.Add("favorite: yes");
                if (record.Finished) lines.Add("finished: yes");
                if (record.Level != "") lines.Add("level: " + record.Level);
                foreach (string level in record.Done) lines.Add("done: " + level);
                lines.Add("best: " + record.Best.ToString("0.00", CultureInfo.InvariantCulture));
                lines.Add("elapsed: " + record.Elapsed.ToString("0.00", CultureInfo.InvariantCulture));
                lines.Add("played: " + record.Played);
            }
            try
            {
                File.WriteAllLines(Path, lines);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Couldn't save your progress: " + e.Message);
            }
        }

        public static string Time(float seconds)
        {
            var time = TimeSpan.FromSeconds(seconds);
            return (int)time.TotalMinutes + ":" + time.Seconds.ToString("00") + "." + (time.Milliseconds / 10).ToString("00");
        }
    }
}
