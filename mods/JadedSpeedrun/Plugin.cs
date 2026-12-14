using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace JadedSpeedrun
{
    [BepInPlugin("jadedmodding.speedrun", "Jaded Speedrun Tools", "0.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;

        // TAS
        internal static ConfigEntry<KeyCode> SlowerKey, FasterKey, PauseKey, StepKey;
        internal static ConfigEntry<int> FrameRate;
        internal static ConfigEntry<bool> TasEnabled;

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
            SlowerKey = Config.Bind("TAS", "Slower", KeyCode.Minus, "Halves the game speed (down to 1/16).");
            FasterKey = Config.Bind("TAS", "Faster", KeyCode.Equals, "Doubles the game speed (up to normal).");
            PauseKey = Config.Bind("TAS", "Pause", KeyCode.Backslash, "Freezes the game for frame advance. Press again to let it run.");
            StepKey = Config.Bind("TAS", "Step", KeyCode.RightBracket, "While frozen, runs exactly one frame.");
            FrameRate = Config.Bind("TAS", "FrameRate", 60, "Game frames per second while the TAS tools are slowing or freezing the game. Each frame moves the game on by exactly 1/FrameRate seconds.");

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
