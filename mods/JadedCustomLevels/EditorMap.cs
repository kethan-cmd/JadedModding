using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace JadedCustomLevels
{
    // The editor's windows for the map as a whole: its title and its list of levels.
    public partial class Editor
    {
        private const string NameTaken = "This map already has a level with that name.";

        private string authorText = "", aboutText = "";
        private List<LevelFile> others; // levels from other maps, to copy from
        private Vector2 listScroll;
        private bool sureToRemove;

        private void MapDialog()
        {
            if (map.Single)
            {
                GUILayout.Label("This is a single level. Make it into a map to add more. The levels its exit leads to come along.", Ui.Label);
                GUILayout.FlexibleSpace();
                GUILayout.BeginHorizontal();
                if (WideButton("Make into a map")) MakeMap();
                if (WideButton("Cancel")) CloseDialog();
                GUILayout.EndHorizontal();
                return;
            }
            nameText = TextRow("Title", nameText, 40);
            authorText = TextRow("Made by", authorText, 30);
            aboutText = TextRow("About", aboutText, 120);
            GUILayout.Space(4f);
            GUILayout.Label("Levels. Click one to edit it.", Ui.Label);
            listScroll = GUILayout.BeginScrollView(listScroll);
            for (int i = 0; i < map.Levels.Count; i++)
            {
                LevelFile listed = map.Levels[i];
                if (GUILayout.Toggle(listed == level, (i + 1) + "  " + listed.Name, Ui.Row) && listed != level) Switch(listed);
            }
            GUILayout.EndScrollView();
            GUILayout.BeginHorizontal();
            if (WideButton("Move up")) MoveLevel(-1);
            if (WideButton("Move down")) MoveLevel(1);
            if (map.Levels.Count > 1 && WideButton(sureToRemove ? "Really remove it?" : "Remove")) RemoveLevel();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (!map.Full)
            {
                if (WideButton("New level")) GoOnTo(Dialog.New);
                if (WideButton("Duplicate") && ApplyMapDialog()) Insert(level.Clone());
                if (WideButton("Copy from another map")) GoOnTo(Dialog.AddLevel);
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (WideButton("OK") && ApplyMapDialog()) CloseDialog();
            if (WideButton("Cancel")) CloseDialog();
            GUILayout.EndHorizontal();
        }

        private bool ApplyMapDialog()
        {
            string title = nameText.Trim(), author = authorText.Trim(), about = aboutText.Trim();
            if (title == "")
            {
                Say("Give the map a title.");
                return false;
            }
            if (title == map.Title && author == map.Author && about == map.About) return true;
            if (author != map.Author) Plugin.Author.Value = author;
            map.SetTitle(title);
            map.Author = author;
            map.About = about;
            unsaved = true;
            return true;
        }

        private void GoOnTo(Dialog next)
        {
            if (ApplyMapDialog()) Show(next);
        }

        private void Switch(LevelFile to)
        {
            if (ApplyMapDialog()) Begin(to, unsaved);
        }

        // Puts a level after the one being edited, and opens it.
        private void Insert(LevelFile added)
        {
            map.Add(added, map.Levels.IndexOf(level) + 1);
            Begin(added, true);
        }

        private void MoveLevel(int by)
        {
            int from = map.Levels.IndexOf(level), to = from + by;
            if (to < 0 || to >= map.Levels.Count) return;
            map.Levels.RemoveAt(from);
            map.Levels.Insert(to, level);
            unsaved = true;
        }

        private void RemoveLevel()
        {
            if (!sureToRemove)
            {
                sureToRemove = true;
                return;
            }
            if (!ApplyMapDialog()) return;
            int place = map.Levels.IndexOf(level);
            map.Remove(level);
            Begin(map.Levels[Mathf.Min(place, map.Levels.Count - 1)], true);
        }

        private void MakeMap()
        {
            if (unsaved && !Save()) return;
            try
            {
                Begin(map.MakeMap(Plugin.Author.Value).Levels[0], true);
            }
            catch (Exception e)
            {
                Say(e.Message);
            }
        }

        private List<LevelFile> OtherLevels()
        {
            var found = new List<LevelFile>();
            var paths = MapScreen.MapFiles(Plugin.MapFolder, Map.Extension).Concat(MapScreen.MapFiles(Plugin.Folder, ".txt"));
            foreach (string path in paths.Where(p => p != map.Path))
            {
                try
                {
                    found.AddRange(Map.Load(path).Levels);
                }
                catch (Exception)
                {
                    // The map screen says what is wrong with files that can't be read.
                }
            }
            return found;
        }

        private void AddLevelDialog()
        {
            listScroll = GUILayout.BeginScrollView(listScroll);
            foreach (LevelFile other in others)
            {
                string title = other.Map.Single ? other.Name : other.Map.Title + ": " + other.Name;
                if (!GUILayout.Button(title, Ui.Row)) continue;
                LevelFile copy = other.Clone();
                copy.Next = ""; // the level it led to isn't in this map
                Insert(copy);
            }
            GUILayout.EndScrollView();
            if (WideButton("Cancel")) Show(Dialog.Map);
        }
    }
}
