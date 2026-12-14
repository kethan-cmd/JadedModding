using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace JadedCustomLevels
{
    public partial class Editor
    {
        private enum Dialog { None, Map, New, AddLevel, Level, Help, Leave }

        public static readonly string[] ThemeNames = Theme.All.Select(t => t.Name).ToArray();
        private static readonly string SizeLimits =
            LevelFile.MinWidth + " x " + LevelFile.MinHeight + " to " + LevelFile.MaxSize + " x " + LevelFile.MaxSize;

        private Dialog dialog = Dialog.None;
        private string nameText = "", widthText = "", heightText = "";
        private int themeChoice, nextChoice;
        private List<string> nextChoices; // what LevelFile.Next can be
        private bool wallChoice, decorChoice, lockChoice, spinChoice;
        private Moves withoutChoice;
        private Modifiers modifierChoice;

        private void Show(Dialog shown)
        {
            dialog = shown;
            themeChoice = Theme.All.IndexOf(level.Theme);
            switch (shown)
            {
                case Dialog.New:
                    nameText = "Level " + (map.Levels.Count + 1);
                    widthText = "80";
                    heightText = "28";
                    break;
                case Dialog.Level:
                    nameText = level.Name;
                    wallChoice = level.Wall;
                    decorChoice = level.Decorated;
                    lockChoice = level.Locked;
                    withoutChoice = level.Without;
                    spinChoice = level.ChargedSpin;
                    modifierChoice = level.Modifiers;
                    nextChoices = new List<string> { "" };
                    if (map.Single)
                    {
                        nextChoices.AddRange(MapScreen.MapFiles(Plugin.Folder, ".txt").Select(Path.GetFileName).OrderBy(f => f));
                    }
                    else
                    {
                        nextChoices.Add(LevelFile.End);
                        nextChoices.AddRange(map.Levels.Select(l => l.Name));
                    }
                    if (!nextChoices.Contains(level.Next)) nextChoices.Add(level.Next); // not here yet, but keep it
                    nextChoice = nextChoices.IndexOf(level.Next);
                    break;
                case Dialog.Map:
                    nameText = map.Title;
                    authorText = map.Author;
                    aboutText = map.About;
                    listScroll = Vector2.zero;
                    sureToRemove = false;
                    break;
                case Dialog.AddLevel:
                    listScroll = Vector2.zero;
                    others = OtherLevels();
                    break;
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
                case Dialog.Map:
                    DrawWindow("Map", 400, map.Single ? 80 : 310, MapDialog);
                    break;
                case Dialog.AddLevel:
                    DrawWindow("Copy from another map", 340, 250, AddLevelDialog);
                    break;
                case Dialog.Level:
                    DrawWindow("Level", 340, 354, LevelDialog);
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

        public static string TextRow(string label, string text, int length)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, Ui.Label, GUILayout.Width(60f));
            text = GUILayout.TextField(text, length, Ui.Field);
            GUILayout.EndHorizontal();
            return text;
        }

        private void NameAndTheme()
        {
            nameText = TextRow("Name", nameText, 40);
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
            GUILayout.BeginHorizontal();
            if (WideButton("Create")) Create();
            if (WideButton("Cancel")) Show(Dialog.Map);
            GUILayout.EndHorizontal();
        }

        private void Create()
        {
            string name = nameText.Trim();
            if (name.Length == 0)
                Say("Give the level a name.");
            else if (!int.TryParse(widthText, out int width) || !int.TryParse(heightText, out int height) || !LevelFile.FitsLimits(width, height))
                Say("The size can be " + SizeLimits + ".");
            else if (map.NameTaken(name))
                Say(NameTaken);
            else
                Insert(LevelFile.Blank(name, width, height, Theme.All[themeChoice]));
        }

        private void LevelDialog()
        {
            NameAndTheme();
            GUILayout.BeginHorizontal();
            wallChoice = GUILayout.Toggle(wallChoice, "Back wall: " + (wallChoice ? "on" : "off"), Ui.Button);
            decorChoice = GUILayout.Toggle(decorChoice, "Plants and rocks: " + (decorChoice ? "on" : "off"), Ui.Button);
            GUILayout.EndHorizontal();
            lockChoice = GUILayout.Toggle(lockChoice, "Doors locked until every enemy is beaten: " + (lockChoice ? "on" : "off"), Ui.Button);
            GUILayout.Space(4f);
            GUILayout.Label("Moves the player can use", Ui.Label);
            GUILayout.BeginHorizontal();
            MoveToggle("Jump", Moves.Jump);
            MoveToggle("Wall jump", Moves.WallJump);
            MoveToggle("Dash", Moves.Dash);
            MoveToggle("Attack", Moves.Attack);
            MoveToggle("Slam", Moves.Slam);
            spinChoice = GUILayout.Toggle(spinChoice, "Charged spin", Ui.Button);
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
            GUILayout.Label("Modifiers", Ui.Label);
            GUILayout.BeginHorizontal();
            ModifierToggle("Charged spin hits 4 times, not 3", Modifiers.FullSpin);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            ModifierToggle("No dash cancel", Modifiers.NoDashCancel);
            ModifierToggle("No infinite dash", Modifiers.NoInfiniteDash);
            GUILayout.EndHorizontal();
            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Exit leads to", Ui.Label, GUILayout.Width(70f));
            if (GUILayout.Button("<", Ui.Button, GUILayout.Width(20f))) nextChoice--;
            if (GUILayout.Button(">", Ui.Button, GUILayout.Width(20f))) nextChoice++;
            nextChoice = (nextChoice + nextChoices.Count) % nextChoices.Count;
            GUILayout.Label(NextText(nextChoices[nextChoice]), Ui.Label);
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
            if (WideButton("Cancel")) CloseDialog();
            GUILayout.EndHorizontal();
        }

        private string NextText(string next)
        {
            if (next == LevelFile.End || (map.Single && next == "")) return "nowhere, it's the end";
            if (next != "") return next;
            LevelFile following = map.Levels.ElementAtOrDefault(map.Levels.IndexOf(level) + 1);
            return following == null ? "the next level. There isn't one, so it's the end" : "the next level (" + following.Name + ")";
        }

        private void MoveToggle(string name, Moves move)
        {
            bool on = GUILayout.Toggle((withoutChoice & move) == 0, name, Ui.Button);
            withoutChoice = on ? withoutChoice & ~move : withoutChoice | move;
        }

        private void ModifierToggle(string name, Modifiers modifier)
        {
            bool on = (modifierChoice & modifier) != 0;
            on = GUILayout.Toggle(on, name + ": " + (on ? "on" : "off"), Ui.Button);
            modifierChoice = on ? modifierChoice | modifier : modifierChoice & ~modifier;
        }

        private void SizeButtons(string side, int left = 0, int right = 0, int top = 0, int bottom = 0)
        {
            GUILayout.Label(side, Ui.Label, GUILayout.Width(36f));
            foreach (int amount in new[] { -10, -1, 1, 10 })
            {
                if (!GUILayout.Button(amount.ToString("+0;-0"), Ui.Button, GUILayout.Width(27f))) continue;
                LevelFile.Snapshot before = level.Copy();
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
            if (!map.Single && map.NameTaken(name, level))
            {
                Say(NameTaken);
                return;
            }
            Theme theme = Theme.All[themeChoice];
            bool looksDifferent = theme != level.Theme || wallChoice != level.Wall || decorChoice != level.Decorated;
            if (looksDifferent || name != level.Name || nextChoices[nextChoice] != level.Next || lockChoice != level.Locked
                || withoutChoice != level.Without || spinChoice != level.ChargedSpin || modifierChoice != level.Modifiers) unsaved = true;
            level.Locked = lockChoice;
            level.Without = withoutChoice;
            level.ChargedSpin = spinChoice;
            level.Modifiers = modifierChoice;
            level.Next = nextChoices[nextChoice];
            map.Rename(level, name);
            if (map.Single) map.Title = name;
            level.Theme = theme;
            level.Wall = wallChoice;
            level.Decorated = decorChoice;
            Changed();
            CloseDialog();
            if (looksDifferent) CustomLevel.Edit(level); // another theme is another real level, so load again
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
            HelpRow(Plugin.MapsKey.Value.ToString(), "All your maps. Also saves");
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
            GUILayout.Label(map.Title + " has unsaved changes.", Ui.Label);
            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            if (WideButton("Save") && Save()) Leave();
            if (WideButton("Don't save")) Leave();
            if (WideButton("Cancel")) CloseDialog();
            GUILayout.EndHorizontal();
        }
    }
}
