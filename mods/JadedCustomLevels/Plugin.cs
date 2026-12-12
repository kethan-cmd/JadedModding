using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace JadedCustomLevels
{
    [BepInPlugin(Id, "Jaded Custom Levels", "0.3.0")]
    public class Plugin : BaseUnityPlugin
    {
        private const string Id = "jadedmodding.customlevels";

        internal static ManualLogSource Log;
        internal static ConfigEntry<string> LevelName;
        internal static ConfigEntry<KeyCode> ReloadKey;
        internal static ConfigEntry<KeyCode> EditorKey;
        internal static string Folder;

        internal static string LevelPath => Path.Combine(Folder, LevelName.Value);

        private void Awake()
        {
            Log = Logger;
            Folder = Path.Combine(Path.GetDirectoryName(Info.Location), "levels");
            Directory.CreateDirectory(Folder);

            LevelName = Config.Bind("General", "Level", "first-level.txt", "The level to play. The editor sets this to the last level you opened.");
            ReloadKey = Config.Bind("Keys", "Reload", KeyCode.F9, "Plays the custom level, re-reading its file.");
            EditorKey = Config.Bind("Keys", "Editor", KeyCode.F10, "Opens the editor, and switches between editing and playing.");

            new Harmony(Id).PatchAll();

            // Jaded clears out BepInEx's own object, so the editor needs one that is hidden from it.
            var runner = new GameObject("JadedCustomLevels") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(runner);
            runner.AddComponent<Editor>();
        }
    }
}
