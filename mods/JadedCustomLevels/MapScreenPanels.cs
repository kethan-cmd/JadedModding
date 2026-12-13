using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;

namespace JadedCustomLevels
{
    public partial class MapScreen
    {
        private enum Panel { Details, NewMap, AddMaps, Delete }
        private enum Adding { Skip, Add, Update, AddCopy }

        // A file in the Downloads folder.
        private class Download
        {
            public Entry File;
            public Entry Existing; // the same map, if it is already here
            public string Status;
            public Adding[] Choices;
            public Adding Choice;
        }

        private Panel panel = Panel.Details;

        private LevelFile chosenLevel;
        private Texture2D picture;
        private Vector2 levelScroll;

        private string titleText, authorText;
        private int themeChoice;

        private List<Download> downloads;
        private Vector2 downloadScroll;

        private void DrawPanel(float width)
        {
            switch (panel)
            {
                case Panel.NewMap:
                    DrawNewMap();
                    break;
                case Panel.AddMaps:
                    DrawAddMaps();
                    break;
                case Panel.Delete:
                    DrawDelete();
                    break;
                default:
                    if (chosen?.Map != null) DrawDetails(width);
                    else if (chosen != null) DrawBroken();
                    break;
            }
        }

        private void ChooseLevel(LevelFile level)
        {
            chosenLevel = level;
            Destroy(picture);
            picture = level == null ? null : Preview.Of(level);
        }

        private void DrawDetails(float width)
        {
            Map map = chosen.Map;
            Progress.Record record = chosen.Record;

            Rect frame = GUILayoutUtility.GetRect(width, 90f);
            Ui.Box(frame, chosenLevel.Theme.Sky);
            if (picture != null) GUI.DrawTexture(frame, picture, ScaleMode.ScaleToFit);

            GUILayout.Label(map.Title, Ui.Label);
            if (!map.Single) GUILayout.Label((map.Author == "" ? "" : "by " + map.Author + ", ") + "version " + map.Version, Ui.Faint);
            if (map.About != "") GUILayout.Label(map.About, Ui.Label);
            if (record.Best > 0f) GUILayout.Label("Best time " + Progress.Time(record.Best), Ui.Label);
            GUILayout.Space(3f);

            levelScroll = GUILayout.BeginScrollView(levelScroll);
            if (map.Single)
            {
                if (map.Levels[0].Next != "") GUILayout.Label("Leads to " + map.Levels[0].Next, Ui.Faint);
            }
            else
            {
                for (int i = 0; i < map.Levels.Count; i++) DrawLevel(i + 1, map.Levels[i], record.Done.Contains(map.Levels[i].Name));
            }
            GUILayout.EndScrollView();
            GUILayout.Space(3f);

            LevelFile reached = Reached(map);
            GUILayout.BeginHorizontal();
            if (reached != null && WideButton("Continue from level " + (map.Levels.IndexOf(reached) + 1))) Continue();
            if (WideButton(reached == null ? "Play" : "Start over")) Play(map.Levels[0], 0f);
            if (chosenLevel != map.Levels[0] && WideButton("Play level " + (map.Levels.IndexOf(chosenLevel) + 1))) Play(chosenLevel, -1f);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (WideButton("Edit")) Edit(chosenLevel);
            if (WideButton("Share")) Share();
            if (WideButton("Copy")) CopyChosen();
            if (WideButton(record.Favorite ? "Unfavorite" : "Favorite")) ToggleFavorite();
            if (WideButton("Delete")) AskDelete();
            GUILayout.EndHorizontal();
            if (map.Single && WideButton(map.Levels[0].Next == "" ? "Make into a map" : "Make into a map, with the levels it leads to")) MakeMap();
        }

        private void DrawLevel(int number, LevelFile level, bool done)
        {
            string text = number + "  " + level.Name + (done ? "  (done)" : "");
            if (GUILayout.Toggle(level == chosenLevel, text, Ui.Row) && level != chosenLevel) ChooseLevel(level);
        }

        private void DrawBroken()
        {
            GUILayout.Label(chosen.Title + " can't be read.", Ui.Label);
            GUILayout.Label(chosen.Problem, Ui.Label);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (WideButton("Show the file")) ShowFile(chosen.Path);
            if (WideButton("Delete")) AskDelete();
            GUILayout.EndHorizontal();
        }

        private static bool WideButton(string text) => GUILayout.Button(text, Ui.Button, GUILayout.Height(18f));

        // The editor has its own copy of the map it's showing, which has to be kept in step with the file.
        private static bool OpenInEditor(Entry entry) => CustomLevel.Editing && CustomLevel.Level.Map.Path == entry.Path;

        private void Share()
        {
            Map map = chosen.Map;
            string problem = map.Problem();
            if (problem != null)
            {
                Editor.Say("Fix this before sharing. " + problem);
                return;
            }
            if (map.Single && map.Levels[0].Next != "")
            {
                Editor.Say("Make it into a map first, so the levels it leads to come along.");
                return;
            }
            if (!Try(OpenInEditor(chosen) ? (Action)CustomLevel.Level.Map.MarkShared : map.MarkShared)) return;
            ShowFile(map.Path);
            Editor.Say("Send " + map.FileName + " to anyone who has the mod.");
        }

        private static void ShowFile(string path) => Try(() => Process.Start("explorer.exe", "/select,\"" + path + "\""));

        private void CopyChosen()
        {
            string title = chosen.Map.Title;
            if (title.Length > 35) title = title.Substring(0, 35);
            Map copy = chosen.Map.Copy(title + " copy");
            if (Try(copy.Save)) Refresh(copy.Path);
        }

        private void ToggleFavorite()
        {
            chosen.Record.Favorite = !chosen.Record.Favorite;
            Progress.Save();
            Arrange();
            scrollToChosen = true;
        }

        private void MakeMap()
        {
            Map made = null;
            bool worked = Try(() =>
            {
                made = chosen.Map.MakeMap(Plugin.Author.Value);
                made.Save();
            });
            if (!worked) return;
            Refresh(made.Path);
            Editor.Say("Made a map with " + Count(made.Levels.Count, "level") + ". The single levels are still here too.");
        }

        // Shows what went wrong instead of leaving the screen half drawn.
        private static bool Try(Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
                Editor.Say(e.Message);
                return false;
            }
        }

        private void AskDelete()
        {
            if (OpenInEditor(chosen)) Editor.Say("It's open in the editor. Open another map there first.");
            else panel = Panel.Delete;
        }

        private void DrawDelete()
        {
            GUILayout.Label("Delete " + chosen.Title + "?", Ui.Label);
            GUILayout.Label("The file goes to the deleted folder, next to the maps folder. To get it back, move it out of there.", Ui.Label);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (WideButton("Delete"))
            {
                int place = shown.IndexOf(chosen);
                Entry neighbor = shown.ElementAtOrDefault(place + 1) ?? shown.ElementAtOrDefault(place - 1);
                if (Try(() => MoveToDeleted(chosen.Path))) Refresh(neighbor?.Path);
                panel = Panel.Details;
            }
            if (WideButton("Cancel")) panel = Panel.Details;
            GUILayout.EndHorizontal();
        }

        private static void MoveToDeleted(string path)
        {
            Directory.CreateDirectory(Plugin.DeletedFolder);
            File.Move(path, Map.FreePath(Plugin.DeletedFolder, Path.GetFileNameWithoutExtension(path), Path.GetExtension(path)));
        }

        private void ShowNewMap()
        {
            panel = Panel.NewMap;
            titleText = "";
            authorText = Plugin.Author.Value;
            themeChoice = 0;
        }

        private void DrawNewMap()
        {
            GUILayout.Label("New map", Ui.Label);
            GUILayout.Space(4f);
            titleText = Editor.TextRow("Title", titleText, 40);
            authorText = Editor.TextRow("Your name", authorText, 30);
            GUILayout.Space(4f);
            GUILayout.Label("Theme of the first level", Ui.Label);
            themeChoice = GUILayout.SelectionGrid(themeChoice, Editor.ThemeNames, 4, Ui.Button);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (WideButton("Create")) CreateMap();
            if (WideButton("Cancel")) panel = Panel.Details;
            GUILayout.EndHorizontal();
        }

        private void CreateMap()
        {
            string title = titleText.Trim();
            if (title == "")
            {
                Editor.Say("Give the map a title.");
                return;
            }
            Plugin.Author.Value = authorText.Trim();
            Map map = Map.New(title, Plugin.Author.Value, LevelFile.Blank("Level 1", 80, 28, Theme.All[themeChoice]));
            if (Try(map.Save)) Edit(map.Levels[0]);
        }

        private static string DownloadsFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

        private void ShowAddMaps()
        {
            panel = Panel.AddMaps;
            downloadScroll = Vector2.zero;
            downloads = new List<Download>();
            Try(() => downloads = MapFiles(DownloadsFolder, Map.Extension).Concat(MapFiles(DownloadsFolder, ".txt"))
                .Select(Read)
                // Other text files are none of our business.
                .Where(e => e.Map != null || e.Path.EndsWith(Map.Extension, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(e => e.Changed).Select(Compare).ToList());
        }

        private Download Compare(Entry file)
        {
            var download = new Download { File = file };
            if (file.Map == null)
            {
                download.Status = "Can't be read: " + file.Problem;
                download.Choices = new[] { Adding.Skip };
                return download;
            }
            download.Existing = file.Map.Single
                ? entries.Find(e => e.Map != null && e.Map.Single && e.Map.SameLevels(file.Map))
                : entries.Find(e => e.Map != null && e.Map.Id == file.Map.Id);
            if (download.Existing == null)
            {
                download.Status = "New";
                download.Choices = new[] { Adding.Add, Adding.Skip };
            }
            else if (file.Map.Single || (file.Map.Version == download.Existing.Map.Version && file.Map.SameLevels(download.Existing.Map)))
            {
                download.Status = "You already have this";
                download.Choices = new[] { Adding.Skip, Adding.AddCopy };
            }
            else
            {
                int here = download.Existing.Map.Version, there = file.Map.Version;
                download.Status = there == here ? "Different from your version " + here : "Version " + there + ". You have version " + here;
                // Keep what is there unless the new one is clearly newer.
                download.Choices = there > here
                    ? new[] { Adding.Update, Adding.AddCopy, Adding.Skip }
                    : new[] { Adding.Skip, Adding.Update, Adding.AddCopy };
            }
            download.Choice = download.Choices[0];
            return download;
        }

        private static string NameOf(Adding choice)
        {
            switch (choice)
            {
                case Adding.Add: return "Add";
                case Adding.Update: return "Replace";
                case Adding.AddCopy: return "Keep both";
                default: return "Skip";
            }
        }

        private void DrawAddMaps()
        {
            GUILayout.Label("Maps in your Downloads folder", Ui.Label);
            GUILayout.Space(3f);
            if (downloads.Count == 0)
                GUILayout.Label("There aren't any. You can also put map files in the maps folder yourself. Click Open folder below, then Refresh.", Ui.Label);
            downloadScroll = GUILayout.BeginScrollView(downloadScroll);
            foreach (Download download in downloads) DrawDownload(download);
            GUILayout.EndScrollView();

            int count = downloads.Count(d => d.Choice != Adding.Skip);
            GUILayout.BeginHorizontal();
            if (count > 0 && WideButton("Add " + Count(count, "map"))) AddChosen();
            if (WideButton("Refresh"))
            {
                Refresh(chosen?.Path);
                ShowAddMaps();
            }
            if (WideButton("Cancel")) panel = Panel.Details;
            GUILayout.EndHorizontal();
        }

        private static void DrawDownload(Download download)
        {
            GUILayout.BeginHorizontal();
            GUILayout.BeginVertical();
            GUILayout.Label(download.File.Title, Ui.Label);
            GUILayout.Label(download.File.Map == null ? download.Status : About(download.File) + ". " + download.Status, Ui.Faint);
            GUILayout.EndVertical();
            if (download.Choices.Length > 1 && GUILayout.Button(NameOf(download.Choice), Ui.Button, GUILayout.Width(64f), GUILayout.Height(18f)))
                download.Choice = download.Choices[(Array.IndexOf(download.Choices, download.Choice) + 1) % download.Choices.Length];
            GUILayout.EndHorizontal();
            GUILayout.Space(3f);
        }

        private void AddChosen()
        {
            string last = null, problem = null;
            int added = 0;
            foreach (Download download in downloads.Where(d => d.Choice != Adding.Skip))
            {
                try
                {
                    last = Add(download);
                    added++;
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError(e);
                    problem = "Couldn't add " + download.File.Title + ": " + e.Message;
                }
            }
            panel = Panel.Details;
            search = "";
            Refresh(last ?? chosen?.Path);
            Editor.Say(problem ?? "Added " + Count(added, "map") + ".");
        }

        private static string Add(Download download)
        {
            Map map = download.File.Map;
            if (download.Choice == Adding.AddCopy)
            {
                Map copy = map.Copy(map.Title);
                copy.Save();
                return copy.Path;
            }
            if (download.Choice == Adding.Update)
            {
                if (OpenInEditor(download.Existing)) throw new Exception("it's open in the editor.");
                MoveToDeleted(download.Existing.Path);
            }
            string path = map.Single
                ? Map.FreePath(Plugin.Folder, Path.GetFileNameWithoutExtension(download.File.Path), ".txt")
                : Map.FreePath(Plugin.MapFolder, map.Title, Map.Extension);
            File.Copy(download.File.Path, path);
            return path;
        }
    }
}
