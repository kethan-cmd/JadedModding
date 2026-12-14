using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace JadedCustomLevels
{
    [BepInPlugin(Id, "Jaded Custom Levels", "0.5.0")]
    public class Plugin : BaseUnityPlugin
    {
        private const string Id = "jadedmodding.customlevels";

        internal static ManualLogSource Log;
        internal static ConfigEntry<string> LastMap;
        internal static ConfigEntry<string> Author;
        internal static ConfigEntry<KeyCode> MapsKey;
        internal static ConfigEntry<KeyCode> EditorKey;
        internal static string Folder;     // single levels
        internal static string MapFolder;
        internal static string DeletedFolder;

        private void Awake()
        {
            Log = Logger;
            string home = Path.GetDirectoryName(Info.Location);
            Folder = Path.Combine(home, "levels");
            MapFolder = Path.Combine(home, "maps");
            DeletedFolder = Path.Combine(home, "deleted");
            Directory.CreateDirectory(Folder);
            Directory.CreateDirectory(MapFolder);

            LastMap = Config.Bind("General", "Level", "first-level.txt", "The map or level you played or edited last.");
            Author = Config.Bind("General", "Author", "", "The name that goes on maps you make.");
            MapsKey = Config.Bind("Keys", "Maps", KeyCode.F9, "Opens the map screen.");
            EditorKey = Config.Bind("Keys", "Editor", KeyCode.F10, "Opens the editor, and switches between editing and playing.");

            new Harmony(Id).PatchAll();

            // Jaded clears out BepInEx's own object, so the editor needs one that is hidden from it.
            var runner = new GameObject("JadedCustomLevels") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(runner);
            runner.AddComponent<Editor>();
            runner.AddComponent<MapScreen>();
        }
    }
}
