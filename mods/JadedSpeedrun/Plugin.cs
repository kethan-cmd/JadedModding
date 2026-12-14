using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace JadedSpeedrun
{
    [BepInPlugin("jadedmodding.speedrun", "Jaded Speedrun Tools", "0.5.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        // TAS
        internal static ConfigEntry<KeyCode> SlowerKey, FasterKey, PauseKey, StepKey, SaveKey, LoadKey, SlotKey, RecordKey, PlayKey;
        internal static ConfigEntry<int> FrameRate;
        internal static ConfigEntry<bool> TasEnabled;
        internal static ConfigEntry<string> Speeds;

        // Autosplitter
        internal static ConfigEntry<bool> Splitter;
        internal static ConfigEntry<int> Port;
        internal static ConfigEntry<string> StartScene;
        internal static ConfigEntry<string> SplitOn;
        internal static ConfigEntry<bool> RemoveLoads;

        private void Awake()
        {
            Log = Logger;
            TasEnabled = Config.Bind("TAS", "Enabled", true, "Turns the TAS keys on or off.");
            SlowerKey = Config.Bind("TAS", "Slower", KeyCode.Minus, "One step slower through the Speeds list.");
            FasterKey = Config.Bind("TAS", "Faster", KeyCode.Equals, "One step faster, back up to normal.");
            PauseKey = Config.Bind("TAS", "Pause", KeyCode.Backslash, "Freezes the game for frame advance. Press again to let it run.");
            StepKey = Config.Bind("TAS", "Step", KeyCode.RightBracket, "While frozen, runs exactly one frame.");
            FrameRate = Config.Bind("TAS", "FrameRate", 50, "Game frames per second while the TAS tools are slowing, freezing, recording or replaying. At 50 every frame is exactly one step of the game's physics, which is what keeps replays in step. Change it and they can drift.");
            Speeds = Config.Bind("TAS", "Speeds", "75, 50, 25, 10, 5, 2", "The slow motion speeds, as percentages of normal speed.");
            SaveKey = Config.Bind("TAS", "SaveState", KeyCode.F1, "Saves where Prim is and what she is doing to the current slot.");
            LoadKey = Config.Bind("TAS", "LoadState", KeyCode.F2, "Goes back to the state in the current slot.");
            SlotKey = Config.Bind("TAS", "NextSlot", KeyCode.F12, "Moves to the next of the 9 slots. States and replays share them.");
            RecordKey = Config.Bind("TAS", "Record", KeyCode.Insert, "Starts recording a replay into the current slot. Press again to stop and save it.");
            PlayKey = Config.Bind("TAS", "Play", KeyCode.Delete, "Plays the replay in the current slot. Press again to stop.");

            Splitter = Config.Bind("Autosplitter", "Enabled", true, "Sends start, split and load removal to LiveSplit. In LiveSplit, right-click > Control > Start TCP Server.");
            Port = Config.Bind("Autosplitter", "Port", 16834, "LiveSplit's TCP server port (Settings > Server Port).");
            StartScene = Config.Bind("Autosplitter", "StartScene", "PrologueSection1", "The timer starts when this scene loads from a new save. PrologueSection1 is where a new save begins.");
            SplitOn = Config.Bind("Autosplitter", "SplitOn", "level", new ConfigDescription("Split when the level changes, the section changes, or on every door.", new AcceptableValueList<string>("level", "section", "door")));
            RemoveLoads = Config.Bind("Autosplitter", "RemoveLoads", true, "Pauses LiveSplit's game time while a scene loads. Compare against Game Time.");

            new Harmony("jadedmodding.speedrun").PatchAll();

            // Jaded clears out BepInEx's own object, so the tools need one hidden from it.
            var runner = new GameObject("JadedSpeedrun") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(runner);
            runner.AddComponent<Tas>();
            runner.AddComponent<Autosplitter>();
        }
    }
}
