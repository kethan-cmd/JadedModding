using System;
using System.IO;
using System.Linq;
using Cinemachine;
using UnityEngine;
using UnityEngine.Experimental.Rendering.Universal;

namespace JadedCustomLevels
{
    // The level editor. This file has the keys, the camera and the files; the drawing tools are in
    // EditorTools.cs, the display in EditorDisplay.cs and the windows in EditorDialogs.cs.
    public partial class Editor : MonoBehaviour
    {
        public static Editor Instance { get; private set; }

        private const float Tile = LevelBuilder.Tile;

        private LevelFile level;
        private Map map; // the one the level belongs to
        private bool unsaved;
        private string problem;

        private Camera cam;
        private Vector2 view;
        private float zoom = 7f;
        private Vector3 panFrom;
        private bool keepView;

        private bool ready;
        private int framesLoaded;

        private static string message;
        private static float messageUntil;

        private static Painter Painter => CustomLevel.Painter;

        public static void Say(string text)
        {
            message = text;
            messageUntil = Time.unscaledTime + 5f;
        }

        private void Awake() => Instance = this;

        private void Update()
        {
            if (MapScreen.IsOpen) return;
            if (CustomLevel.Busy || !CustomLevel.Editing)
            {
                ready = false;
                framesLoaded = 0;
                if (!CustomLevel.Busy) CheckKeysWhilePlaying();
                return;
            }
            if (!ready)
            {
                // Let the level's own scripts finish starting before switching things off.
                framesLoaded++;
                if (framesLoaded < 4 || Camera.main == null) return;
                if (Painter == null)
                {
                    Leave();
                    return;
                }
                TakeOver();
            }

            Time.timeScale = 0f;
            Cursor.visible = true;
            if (dialog != Dialog.None)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) CloseDialog();
            }
            else
            {
                CheckKeys();
                if (CustomLevel.Busy) return;
                MoveView();
                UseTool();
            }

            cam.orthographicSize = zoom;
            cam.transform.position = new Vector3(view.x, view.y, -10f);
            // The background hangs on the camera, so it has to grow with the view.
            cam.transform.localScale = Vector3.one * Mathf.Max(1f, zoom / 4.25f);
        }

        private void CheckKeysWhilePlaying()
        {
            if (Time.timeScale <= 0f) return; // paused
            if (Input.GetKeyDown(Plugin.EditorKey.Value))
            {
                OpenEditor();
            }
            else if (Input.GetKeyDown(Plugin.MapsKey.Value))
            {
                MapScreen.Open();
            }
        }

        private void OpenEditor()
        {
            if (FindObjectOfType<PlayerControllerCW>() == null)
            {
                Say("Load a save first, then press " + Plugin.EditorKey.Value + ".");
                return;
            }
            if (CustomLevel.Testing)
            {
                CustomLevel.Edit(CustomLevel.Level);
                return;
            }
            if (CustomLevel.Active)
            {
                Begin(CustomLevel.Level, false);
                return;
            }
            try
            {
                bool single = Plugin.LastMap.Value.EndsWith(".txt");
                Begin(Map.Load(Path.Combine(single ? Plugin.Folder : Plugin.MapFolder, Plugin.LastMap.Value)).Levels[0], false);
            }
            catch (Exception e)
            {
                Say("Couldn't open " + Plugin.LastMap.Value + ": " + e.Message + " This is a new map.");
                Begin(Map.New("New map", Plugin.Author.Value, LevelFile.Blank("Level 1", 80, 28, Theme.All[0])).Levels[0], true);
            }
        }

        public void Begin(LevelFile opened, bool isUnsaved)
        {
            level = opened;
            map = opened.Map;
            unsaved = isUnsaved;
            undo.Clear();
            redo.Clear();
            keepView = false;
            wave = 1;
            CloseDialog();
            CustomLevel.Edit(level);
        }

        // Switches off the player, the camera's own movement and the game's display.
        private void TakeOver()
        {
            ready = true;
            painting = selecting = false;

            cam = Camera.main;
            cam.rect = new Rect(0, 0, 1, 1);
            Disable(cam.GetComponent<CinemachineBrain>());
            Disable(cam.GetComponent<CameraControllerCW>());
            Disable(cam.GetComponent<PixelPerfectCamera>());
            foreach (ParallaxCW layer in cam.GetComponentsInChildren<ParallaxCW>()) layer.enabled = false;

            var player = FindObjectOfType<PlayerControllerCW>();
            if (player != null)
            {
                player.enabled = false;
                foreach (Renderer part in player.GetComponentsInChildren<Renderer>()) part.enabled = false;
                foreach (Light2D light in player.GetComponentsInChildren<Light2D>()) light.enabled = false;
            }
            // Some levels start behind one of these and fade it out, which can't happen while time is stopped.
            foreach (SpriteRenderer fade in FindObjectsOfType<SpriteRenderer>().Where(r => r.name.StartsWith("VoiceFade")))
                fade.enabled = false;
            foreach (Canvas canvas in FindObjectsOfType<Canvas>()) canvas.enabled = false;
            var manager = FindObjectOfType<SceneManagerCW>();
            if (manager != null) manager.unpausable = true;

            Painter.DisableCollisions();
            Painter.PaintAll(); // again, because the platform tiles may only have been borrowed just now
            if (!keepView) LookAt('E');
            keepView = true;
            Changed();
        }

        private static void Disable(Behaviour behaviour)
        {
            if (behaviour != null) behaviour.enabled = false;
        }

        private void LookAt(char symbol)
        {
            zoom = 7f;
            view = level.Find(symbol).Select(LevelBuilder.Stand)
                .DefaultIfEmpty(new Vector2(level.Width, level.Height) * Tile / 2f).First();
        }

        private static bool Held(KeyCode one, KeyCode other) => Input.GetKey(one) || Input.GetKey(other);
        private static bool Ctrl => Held(KeyCode.LeftControl, KeyCode.RightControl);
        private static bool Shift => Held(KeyCode.LeftShift, KeyCode.RightShift);
        private static bool Alt => Held(KeyCode.LeftAlt, KeyCode.RightAlt);

        private void CheckKeys()
        {
            if (Ctrl)
            {
                if (Input.GetKeyDown(KeyCode.S)) Save();
                if (Input.GetKeyDown(KeyCode.Y) || (Shift && Input.GetKeyDown(KeyCode.Z))) Redo();
                else if (Input.GetKeyDown(KeyCode.Z)) Undo();
                return;
            }
            for (int i = 0; i < ToolNames.Length; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) ChooseTool((Tool)i);

            if (Input.GetKeyDown(KeyCode.G)) showGrid = !showGrid;
            if (Input.GetKeyDown(KeyCode.Home)) LookAt('E');
            if (Input.GetKeyDown(KeyCode.End)) LookAt('X');
            if (Input.GetKeyDown(KeyCode.H)) Show(Dialog.Help);
            if (Input.GetKeyDown(KeyCode.Escape)) GoBack();
            if (Input.GetKeyDown(KeyCode.T)) PlayFromMouse();
            else if (Input.GetKeyDown(Plugin.EditorKey.Value)) Play(null);
            else if (Input.GetKeyDown(Plugin.MapsKey.Value)) OpenMaps();
        }

        private void GoBack()
        {
            if (selecting) selecting = false;
            else if (stamp != null) stamp = null;
            else if (tool == Tool.Copy) tool = Tool.Pencil;
            else AskLeave();
        }

        private void MoveView()
        {
            var move = Vector2.zero;
            if (!Ctrl)
            {
                if (Held(KeyCode.A, KeyCode.LeftArrow)) move.x--;
                if (Held(KeyCode.D, KeyCode.RightArrow)) move.x++;
                if (Held(KeyCode.S, KeyCode.DownArrow)) move.y--;
                if (Held(KeyCode.W, KeyCode.UpArrow)) move.y++;
            }
            float speed = zoom * (Shift ? 4f : 1.6f);
            view += move * speed * Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if (Input.GetMouseButtonDown(2)) panFrom = Input.mousePosition;
            if (Input.GetMouseButton(2))
            {
                view -= (Vector2)(Input.mousePosition - panFrom) * UnitsPerPixel;
                panFrom = Input.mousePosition;
            }

            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f && !OverPanels())
            {
                Vector2 before = MouseWorld();
                zoom = Mathf.Clamp(zoom * Mathf.Pow(0.88f, wheel), 3f, 60f);
                view += before - MouseWorld(); // so it zooms towards the mouse
            }
            view.x = Mathf.Clamp(view.x, 0f, level.Width * Tile);
            view.y = Mathf.Clamp(view.y, 0f, level.Height * Tile);
        }

        private float UnitsPerPixel => 2f * zoom / Screen.height;

        private Vector2 MouseWorld()
        {
            var middle = new Vector2(Screen.width, Screen.height) / 2f;
            return view + ((Vector2)Input.mousePosition - middle) * UnitsPerPixel;
        }

        private Vector2Int MouseCell() => Vector2Int.FloorToInt(MouseWorld() / Tile);

        private void OpenMaps()
        {
            if (!unsaved || Save()) MapScreen.Open();
        }

        private void Play(Vector2? from)
        {
            string reason = level.Problem();
            if (reason != null) Say("Can't play yet. " + reason);
            else if (!unsaved || Save()) CustomLevel.Test(from);
        }

        private void PlayFromMouse()
        {
            Vector2Int cell = MouseCell();
            bool blocked = OverPanels() || !level.Inside(cell.x, cell.y)
                || level.At(cell.x, cell.y) == '#' || level.At(cell.x, cell.y + 1) == '#';
            if (blocked) Say("Point at an empty spot in the level, then press T.");
            else Play(LevelBuilder.Stand(cell));
        }

        private bool Save()
        {
            try
            {
                map.Save();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Couldn't save: " + e);
                Say("Couldn't save: " + e.Message);
                return false;
            }
            unsaved = false;
            Plugin.LastMap.Value = map.FileName;
            Say("Saved " + map.Title + ".");
            return true;
        }

        // For the player and the level's maker, so in a whole sentence.
        public static string ExitLeadsTo(LevelFile level)
        {
            try
            {
                LevelFile next = level.Map.After(level);
                return next == null ? "It's the end." : "It leads to " + next.Name + ".";
            }
            catch (Exception e)
            {
                return e.Message;
            }
        }

        private void AskLeave()
        {
            if (unsaved) Show(Dialog.Leave);
            else Leave();
        }

        private void Leave()
        {
            CloseDialog();
            var manager = FindObjectOfType<SceneManagerCW>();
            if (manager != null) manager.unpausable = false;
            Cursor.visible = false;
            CustomLevel.Leave(null);
        }
    }
}
