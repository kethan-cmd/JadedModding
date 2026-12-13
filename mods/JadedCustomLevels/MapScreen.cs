using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace JadedCustomLevels
{
    // The list of maps, with everything you can do to them. This file has the list and the keys;
    // the right side of the screen is in MapScreenPanels.cs.
    public partial class MapScreen : MonoBehaviour
    {
        private enum Sorting { Name, Newest, Played }

        private class Entry
        {
            public string Path;
            public Map Map;        // null if the file can't be read
            public string Problem; // why it can't be
            public DateTime Changed;

            public string Title => Map?.Title ?? System.IO.Path.GetFileName(Path);
            public Progress.Record Record => Progress.Of(Map);
            public bool Favorite => Map != null && Record.Favorite;
            public int Group => Map == null ? 2 : Map.Single ? 1 : 0;
        }

        private const float BarHeight = 21f, RowHeight = 26f, HeadingHeight = 14f;
        private static readonly string[] SortNames = { "Name", "Newest", "Last played" };
        private static readonly string[] GroupNames = { "Maps", "Single levels", "Can't be read" };

        public static bool IsOpen { get; private set; }

        private static MapScreen instance;
        private static bool openSoon;
        private static Map showFirst;
        private static string sayFirst;

        private List<Entry> entries = new List<Entry>();
        private List<Entry> shown = new List<Entry>(); // what is left after the search, in order
        private Entry chosen;
        private string search = "";
        private Sorting sorting = Sorting.Name;
        private Vector2 listScroll;
        private bool scrollToChosen;
        private static int changedFrame; // when it last opened or closed, so one press of a key doesn't do both

        private bool fromDoor; // the player is halfway out of level 1, so closing has to bring them back in
        private bool pausableSoon; // a frame after closing, or the Esc that closed this would pause the game too
        private float oldTimeScale;
        private PlayerControllerCW player;

        private void Awake() => instance = this;

        private void OnApplicationQuit() => CustomLevel.StopRun();

        public static void Open()
        {
            if (IsOpen || CustomLevel.Busy || changedFrame == Time.frameCount) return;
            if (FindObjectOfType<PlayerControllerCW>() == null)
            {
                Editor.Say("Load a save first, then press " + Plugin.MapsKey.Value + ".");
                return;
            }
            instance.TakeOver();
        }

        public static void OpenFromDoor()
        {
            if (IsOpen) return;
            Open();
            instance.fromDoor = IsOpen;
        }

        // After a map is finished, once level 1 has loaded.
        public static void OpenAtHome(string message, Map map)
        {
            openSoon = true;
            sayFirst = message;
            showFirst = map;
        }

        private void TakeOver()
        {
            IsOpen = true;
            changedFrame = Time.frameCount;
            fromDoor = false;
            oldTimeScale = Time.timeScale;
            player = CustomLevel.Editing ? null : FindObjectOfType<PlayerControllerCW>();
            if (player != null) player.enabled = false;
            SetPausable(false);

            panel = Panel.Details;
            search = "";
            string current = CustomLevel.Active ? CustomLevel.Level.Map.Path : FullPath(Plugin.LastMap.Value);
            Refresh(showFirst?.Path ?? current);
            showFirst = null;
        }

        private static string FullPath(string file) => Path.Combine(file.EndsWith(".txt") ? Plugin.Folder : Plugin.MapFolder, file);

        private static void SetPausable(bool pausable)
        {
            var manager = FindObjectOfType<SceneManagerCW>();
            if (manager != null) manager.unpausable = !pausable;
        }

        private void Close()
        {
            GiveBack();
            if (fromDoor) FindObjectOfType<SceneManagerCW>().ChangeScene(CustomLevel.Home, false);
        }

        private void GiveBack()
        {
            IsOpen = false;
            changedFrame = Time.frameCount;
            GUIUtility.keyboardControl = 0;
            Destroy(picture);
            if (CustomLevel.Editing) return; // the editor holds on to the game itself
            Time.timeScale = oldTimeScale;
            Cursor.visible = false;
            pausableSoon = true;
            if (player != null) player.enabled = true;
        }

        private void Update()
        {
            CustomLevel.Tick();
            if (!IsOpen)
            {
                if (pausableSoon && changedFrame != Time.frameCount)
                {
                    pausableSoon = false;
                    if (!CustomLevel.Editing) SetPausable(true);
                }
                if (openSoon) OpenWhenLoaded();
                return;
            }
            Time.timeScale = 0f;
            Cursor.visible = true;
            if (changedFrame != Time.frameCount) CheckKeys();
        }

        private static void OpenWhenLoaded()
        {
            if (CustomLevel.Busy || CustomLevel.Active) return;
            if (FindObjectOfType<LoadingScreenCW>() != null || FindObjectOfType<PlayerControllerCW>() == null) return;
            openSoon = false;
            Editor.Say(sayFirst);
            Open();
        }

        private void CheckKeys()
        {
            Gamepad pad = Gamepad.current;
            if (Input.GetKeyDown(KeyCode.Escape) || (pad != null && pad.buttonEast.wasPressedThisFrame))
            {
                if (panel == Panel.Details) Close();
                else panel = Panel.Details;
            }
            else if (Input.GetKeyDown(Plugin.MapsKey.Value))
            {
                Close();
            }
            else if (panel == Panel.Details)
            {
                if (Input.GetKeyDown(KeyCode.DownArrow) || (pad != null && (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame))) Step(1);
                if (Input.GetKeyDown(KeyCode.UpArrow) || (pad != null && (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame))) Step(-1);
                if (Input.GetKeyDown(KeyCode.Return) || (pad != null && pad.buttonSouth.wasPressedThisFrame)) Continue();
            }
        }

        private void Step(int by)
        {
            if (shown.Count == 0) return;
            Choose(shown[Mathf.Clamp(shown.IndexOf(chosen) + by, 0, shown.Count - 1)]);
            scrollToChosen = true;
        }

        // Reads the folders again.
        private void Refresh(string choosePath)
        {
            entries = MapFiles(Plugin.MapFolder, Map.Extension).Concat(MapFiles(Plugin.Folder, ".txt")).Select(Read).ToList();
            Arrange();
            Choose(shown.Find(e => string.Equals(e.Path, choosePath, StringComparison.OrdinalIgnoreCase)) ?? shown.FirstOrDefault());
            scrollToChosen = true;
        }

        internal static IEnumerable<string> MapFiles(string folder, string extension)
        {
            return Directory.GetFiles(folder).Where(f => f.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
        }

        private static Entry Read(string path)
        {
            var entry = new Entry { Path = path };
            try
            {
                entry.Changed = File.GetLastWriteTime(path);
                entry.Map = Map.Load(path);
            }
            catch (Exception e)
            {
                entry.Problem = e.Message;
            }
            return entry;
        }

        private void Arrange()
        {
            IOrderedEnumerable<Entry> ordered = entries.Where(Matches).OrderBy(e => e.Group).ThenByDescending(e => e.Favorite);
            if (sorting == Sorting.Newest) ordered = ordered.ThenByDescending(e => e.Changed);
            if (sorting == Sorting.Played) ordered = ordered.ThenByDescending(e => e.Map == null ? 0 : e.Record.Played);
            shown = ordered.ThenBy(e => e.Title, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        private bool Matches(Entry entry)
        {
            string text = entry.Title + " " + entry.Map?.Author;
            return text.IndexOf(search.Trim(), StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private void Choose(Entry entry)
        {
            chosen = entry;
            ChooseLevel(entry?.Map?.Levels[0]);
            levelScroll = Vector2.zero;
        }

        // Where Continue goes, or null if there is nothing to continue.
        private static LevelFile Reached(Map map)
        {
            if (map.Single) return null;
            LevelFile level = map.Find(Progress.Of(map).Level);
            return level == map.Levels[0] ? null : level;
        }

        private void Continue()
        {
            if (chosen?.Map == null) return;
            LevelFile reached = Reached(chosen.Map);
            if (reached == null) Play(chosen.Map.Levels[0], 0f);
            else Play(reached, chosen.Record.Elapsed);
        }

        private void Play(LevelFile level, float elapsed)
        {
            string problem = level.Problem();
            if (problem != null)
            {
                Editor.Say("Can't play " + level.Name + ". " + problem);
                return;
            }
            Plugin.LastMap.Value = level.Map.FileName;
            // The editor has switched off what the game's own way of changing levels needs.
            SceneManagerCW manager = CustomLevel.Editing ? null : FindObjectOfType<SceneManagerCW>();
            GiveBack();
            Cursor.visible = false;
            CustomLevel.Play(level, elapsed, manager);
        }

        private void Edit(LevelFile level)
        {
            GiveBack();
            Plugin.LastMap.Value = level.Map.FileName;
            Editor.Instance.Begin(level, false);
        }

        private void OnGUI()
        {
            if (!IsOpen) return;
            Ui.Begin();
            Ui.Box(Ui.Window, Ui.Dark);
            DrawTop();
            float middle = Mathf.Round(Ui.Width * 0.45f);
            float height = Ui.Height - BarHeight * 2f;
            DrawList(new Rect(0f, BarHeight, middle, height));

            var side = new Rect(middle, BarHeight, Ui.Width - middle, height);
            Ui.Box(side, Ui.Panel);
            GUILayout.BeginArea(new Rect(side.x + 8f, side.y + 6f, side.width - 16f, side.height - 12f));
            DrawPanel(side.width - 16f);
            GUILayout.EndArea();

            DrawBottom();
            Editor.DrawMessage(2f);
        }

        private void DrawTop()
        {
            Ui.Box(new Rect(0f, 0f, Ui.Width, BarHeight), Ui.Panel);
            GUILayout.BeginArea(new Rect(4f, 2f, Ui.Width - 8f, BarHeight - 3f));
            GUILayout.BeginHorizontal();
            GUILayout.Label("Search", Ui.Label, GUILayout.ExpandWidth(false));
            string typed = GUILayout.TextField(search, 40, Ui.Field, GUILayout.Width(150f));
            GUILayout.Space(10f);
            GUILayout.Label("Sort by", Ui.Label, GUILayout.ExpandWidth(false));
            var sort = (Sorting)GUILayout.Toolbar((int)sorting, SortNames, Ui.Button, GUILayout.ExpandWidth(false));
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            if (typed == search && sort == sorting) return;
            search = typed;
            sorting = sort;
            Arrange();
            if (!shown.Contains(chosen)) Choose(shown.FirstOrDefault());
            listScroll = Vector2.zero;
        }

        private void DrawList(Rect area)
        {
            if (shown.Count == 0)
            {
                string reason = entries.Count == 0 ? "No maps yet. Make one, or add one you downloaded." : "No maps match.";
                GUI.Label(area, reason, Ui.Centered);
                return;
            }
            int groups = shown.Select(e => e.Group).Distinct().Count();
            var contents = new Rect(0f, 0f, area.width - 16f, shown.Count * RowHeight + groups * HeadingHeight);
            listScroll = GUI.BeginScrollView(area, listScroll, contents, false, contents.height > area.height);
            float top = 0f;
            int group = -1;
            foreach (Entry entry in shown)
            {
                if (entry.Group != group)
                {
                    group = entry.Group;
                    GUI.Label(new Rect(4f, top, contents.width, HeadingHeight), GroupNames[group], Ui.Faint);
                    top += HeadingHeight;
                }
                if (entry == chosen && scrollToChosen)
                {
                    listScroll.y = Mathf.Clamp(listScroll.y, top + RowHeight - area.height, top - HeadingHeight);
                    scrollToChosen = false;
                }
                bool visible = top + RowHeight > listScroll.y && top < listScroll.y + area.height;
                if (visible) DrawRow(entry, new Rect(2f, top, contents.width - 2f, RowHeight - 1f));
                top += RowHeight;
            }
            GUI.EndScrollView();
        }

        private void DrawRow(Entry entry, Rect row)
        {
            Event now = Event.current;
            bool doubleClick = now.type == EventType.MouseDown && now.clickCount == 2 && row.Contains(now.mousePosition);
            if (GUI.Toggle(row, entry == chosen, "", Ui.Button) && entry != chosen)
            {
                Choose(entry);
                panel = Panel.Details;
            }
            if (doubleClick && entry == chosen && panel == Panel.Details) Continue();

            float left = row.x + 5f;
            if (entry.Favorite)
            {
                GUI.DrawTexture(new Rect(left, row.y + 4f, 7f, 7f), Ui.Star);
                left += 10f;
            }
            const float side = 50f;
            GUI.Label(new Rect(left, row.y + 1f, row.xMax - left - side, 13f), entry.Title, Ui.Clipped);
            GUI.Label(new Rect(row.x + 5f, row.y + 12f, row.width - side, 12f), About(entry), Ui.FaintClipped);
            if (entry.Map != null) GUI.Label(new Rect(row.xMax - side, row.y, side - 5f, row.height), Reach(entry), Ui.RightAligned);
        }

        private static string About(Entry entry)
        {
            if (entry.Map == null) return entry.Problem;
            if (entry.Map.Single) return entry.Map.FileName;
            string author = entry.Map.Author == "" ? "" : "by " + entry.Map.Author + ", ";
            return author + Count(entry.Map.Levels.Count, "level");
        }

        private static string Reach(Entry entry)
        {
            if (entry.Record.Finished) return "Finished";
            int done = entry.Map.Levels.Count(l => entry.Record.Done.Contains(l.Name));
            return done == 0 ? "" : done + "/" + entry.Map.Levels.Count;
        }

        private static string Count(int number, string thing) => number + " " + thing + (number == 1 ? "" : "s");

        private void DrawBottom()
        {
            var bar = new Rect(0f, Ui.Height - BarHeight, Ui.Width, BarHeight);
            Ui.Box(bar, Ui.Panel);
            GUILayout.BeginArea(new Rect(4f, bar.y + 2f, Ui.Width - 8f, BarHeight - 3f));
            GUILayout.BeginHorizontal();
            if (SmallButton("New map")) ShowNewMap();
            if (SmallButton("Add maps")) ShowAddMaps();
            if (SmallButton("Open folder")) Application.OpenURL("file://" + Plugin.MapFolder);
            GUILayout.FlexibleSpace();
            if (CustomLevel.Active && !CustomLevel.Editing && SmallButton("Leave the map")) LeaveMap();
            if (SmallButton(CustomLevel.Editing ? "Back to the editor" : "Close")) Close();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private static bool SmallButton(string text) => GUILayout.Button(text, Ui.Button, GUILayout.ExpandWidth(false));

        private void LeaveMap()
        {
            GiveBack();
            CustomLevel.Leave(FindObjectOfType<SceneManagerCW>());
        }
    }
}
