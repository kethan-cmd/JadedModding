using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace JadedCustomLevels
{
    public partial class Editor
    {
        private enum Dialog { None, New, Open, Level, Help, Leave }

        private static readonly string[] ThemeNames = Theme.All.Select(t => t.Name).ToArray();
        private static readonly string SizeLimits =
            LevelFile.MinWidth + " x " + LevelFile.MinHeight + " to " + LevelFile.MaxSize + " x " + LevelFile.MaxSize;

        private Dialog dialog = Dialog.None;
        private string nameText = "", widthText = "", heightText = "";
        private int themeChoice;
        private bool wallChoice, decorChoice;
        private List<(string Path, string About)> files;
        private Vector2 filesScroll;

        private void Show(Dialog shown)
        {
            dialog = shown;
            themeChoice = Theme.All.IndexOf(level.Theme);
            switch (shown)
            {
                case Dialog.New:
                    nameText = "My level";
                    widthText = "80";
                    heightText = "28";
                    break;
                case Dialog.Level:
                    nameText = level.Name;
                    wallChoice = level.Wall;
                    decorChoice = level.Decorated;
                    break;
                case Dialog.Open:
                    filesScroll = Vector2.zero;
                    files = Directory.GetFiles(Plugin.Folder, "*.txt").OrderBy(f => f).Select(f => (f, Describe(f))).ToList();
                    break;
            }
        }

        private static string Describe(string path)
        {
            try
            {
                LevelFile file = LevelFile.Load(path);
                return file.Name + ", " + file.Width + " x " + file.Height;
            }
            catch (Exception e)
            {
                return "can't be read: " + e.Message;
            }
        }

        private void CloseDialog()
        {
            dialog = Dialog.None;
            GUIUtility.keyboardControl = 0;
        }

        private void DrawDialog()
        {
            switch (dialog)
            {
                case Dialog.New:
                    DrawWindow("New level", 340, 180, NewDialog);
                    break;
                case Dialog.Open:
                    DrawWindow("Open", 340, 250, OpenDialog);
                    break;
                case Dialog.Level:
                    DrawWindow("Level", 340, 210, LevelDialog);
                    break;
                case Dialog.Help:
                    DrawWindow("Help", 290, 300, HelpDialog);
                    break;
                case Dialog.Leave:
                    DrawWindow("Leave", 250, 66, LeaveDialog);
                    break;
            }
        }

        private static void DrawWindow(string title, int width, int height, Action contents)
        {
            var window = new Rect(Mathf.Round((Ui.Width - width) / 2f), Mathf.Round((Ui.Height - height) / 2f), width, height);
            Ui.Box(new Rect(window.x - 1f, window.y - 1f, width + 2f, height + 2f), Color.black);
            Ui.Box(window, Ui.Panel);
            Ui.Box(new Rect(window.x, window.y, width, 14f), Color.black);
            GUI.Label(new Rect(window.x + 4f, window.y, width, 14f), title, Ui.Label);
            GUILayout.BeginArea(new Rect(window.x + 6f, window.y + 19f, width - 12f, height - 24f));
            contents();
            GUILayout.EndArea();
        }

        private static bool WideButton(string text) => GUILayout.Button(text, Ui.Button, GUILayout.Height(17f));

        private void NameAndTheme()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Name", Ui.Label, GUILayout.Width(50f));
            nameText = GUILayout.TextField(nameText, 40, Ui.Field);
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
            GUILayout.Label("Theme", Ui.Label);
            themeChoice = GUILayout.SelectionGrid(themeChoice, ThemeNames, 5, Ui.Button);
            GUILayout.Space(4f);
        }

        private void NewDialog()
        {
            NameAndTheme();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Size", Ui.Label, GUILayout.Width(50f));
            widthText = GUILayout.TextField(widthText, 3, Ui.Field, GUILayout.Width(30f));
            GUILayout.Label("x", Ui.Label, GUILayout.Width(10f));
            heightText = GUILayout.TextField(heightText, 3, Ui.Field, GUILayout.Width(30f));
            GUILayout.Label("tiles. You can change this later.", Ui.Label);
            GUILayout.EndHorizontal();
            GUILayout.FlexibleSpace();
            SaveNotice();
            GUILayout.BeginHorizontal();
            if (WideButton("Create")) Create();
            if (WideButton("Cancel")) CloseDialog();
            GUILayout.EndHorizontal();
        }

        private void Create()
        {
            string name = nameText.Trim();
            if (name.Length == 0)
                Say("Give the level a name.");
            else if (!int.TryParse(widthText, out int width) || !int.TryParse(heightText, out int height) || !LevelFile.FitsLimits(width, height))
                Say("The size can be " + SizeLimits + ".");
            else if (!unsaved || Save())
                Begin(NewLevel(name, width, height, Theme.All[themeChoice]), true);
        }

        private void SaveNotice()
        {
            if (unsaved) GUILayout.Label("Saves " + level.Name + " first.", Ui.Label);
        }

        private void OpenDialog()
        {
            string current = Path.GetFileName(level.Path);
            filesScroll = GUILayout.BeginScrollView(filesScroll);
            foreach (var file in files)
            {
                string name = Path.GetFileName(file.Path);
                if (GUILayout.Button(name + "  (" + file.About + ")", Ui.Button) && name != current) Open(file.Path);
            }
            GUILayout.EndScrollView();
            SaveNotice();
            GUILayout.BeginHorizontal();
            if (WideButton("Show folder")) Application.OpenURL("file://" + Plugin.Folder);
            if (WideButton("Cancel")) CloseDialog();
            GUILayout.EndHorizontal();
        }

        private void Open(string path)
        {
            LevelFile opened;
            try
            {
                opened = LevelFile.Load(path);
            }
            catch (Exception e)
            {
                Say(e.Message);
                return;
            }
            if (unsaved && !Save()) return;
            Plugin.LevelName.Value = Path.GetFileName(path);
            Begin(opened, false);
        }

        private void LevelDialog()
        {
            NameAndTheme();
            GUILayout.BeginHorizontal();
            wallChoice = GUILayout.Toggle(wallChoice, "Back wall: " + (wallChoice ? "on" : "off"), Ui.Button);
            decorChoice = GUILayout.Toggle(decorChoice, "Plants and rocks: " + (decorChoice ? "on" : "off"), Ui.Button);
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
            GUILayout.Label("Size " + level.Width + " x " + level.Height + ". Add or remove tiles:", Ui.Label);
            GUILayout.BeginHorizontal();
            SizeButtons("Left", left: 1);
            GUILayout.Space(8f);
            SizeButtons("Right", right: 1);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            SizeButtons("Top", top: 1);
            GUILayout.Space(8f);
            SizeButtons("Bottom", bottom: 1);
            GUILayout.EndHorizontal();
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (WideButton("OK")) ApplyLevelDialog();
            if (WideButton("Save as copy")) SaveCopy();
            if (WideButton("Cancel")) CloseDialog();
            GUILayout.EndHorizontal();
        }

        private void SizeButtons(string side, int left = 0, int right = 0, int top = 0, int bottom = 0)
        {
            GUILayout.Label(side, Ui.Label, GUILayout.Width(36f));
            foreach (int amount in new[] { -10, -1, 1, 10 })
            {
                if (!GUILayout.Button(amount.ToString("+0;-0"), Ui.Button, GUILayout.Width(27f))) continue;
                char[][] before = level.Copy();
                if (!level.Resize(left * amount, right * amount, top * amount, bottom * amount))
                {
                    Say("The size can be " + SizeLimits + ".");
                    continue;
                }
                undo.Add(before);
                redo.Clear();
                view += new Vector2(left, bottom) * (amount * Tile);
                unsaved = true;
                Painter.PaintAll();
                Changed();
            }
        }

        private void ApplyLevelDialog()
        {
            string name = nameText.Trim();
            if (name.Length == 0)
            {
                Say("Give the level a name.");
                return;
            }
            Theme theme = Theme.All[themeChoice];
            bool looksDifferent = theme != level.Theme || wallChoice != level.Wall || decorChoice != level.Decorated;
            if (looksDifferent || name != level.Name) unsaved = true;
            level.Name = name;
            level.Theme = theme;
            level.Wall = wallChoice;
            level.Decorated = decorChoice;
            CloseDialog();
            if (looksDifferent) CustomLevel.Edit(level); // another theme is another real level, so load again
        }

        private void SaveCopy()
        {
            string name = nameText.Trim();
            level.Name = name.Length == 0 || name == level.Name ? level.Name + " copy" : name;
            level.Path = FreePath(level.Name);
            if (Save()) CloseDialog();
        }

        private void HelpDialog()
        {
            HelpRow("Left mouse", "Place, or drag to paint");
            HelpRow("Right mouse", "Erase");
            HelpRow("Alt + left mouse", "Pick up the piece under the mouse");
            HelpRow("1 to 5", "Pencil, Box, Fill, Pick, Copy");
            HelpRow("WASD or arrows", "Move. Shift is faster");
            HelpRow("Middle mouse", "Drag to move");
            HelpRow("Wheel", "Zoom");
            HelpRow("Home, End", "Go to the start or exit");
            HelpRow("Ctrl+Z, Ctrl+Y", "Undo, redo");
            HelpRow("Ctrl+S", "Save");
            HelpRow(Plugin.EditorKey.Value.ToString(), "Play, and back again. Also saves");
            HelpRow("T", "Play from the mouse");
            HelpRow("G", "Grid");
            HelpRow("Esc", "Leave");
            GUILayout.FlexibleSpace();
            if (WideButton("Close")) CloseDialog();
        }

        private static void HelpRow(string key, string meaning)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(key, Ui.Label, GUILayout.Width(95f));
            GUILayout.Label(meaning, Ui.Label);
            GUILayout.EndHorizontal();
        }

        private void LeaveDialog()
        {
            GUILayout.Label(level.Name + " has unsaved changes.", Ui.Label);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (WideButton("Save") && Save()) Leave();
            if (WideButton("Don't save")) Leave();
            if (WideButton("Cancel")) CloseDialog();
            GUILayout.EndHorizontal();
        }
    }
}
