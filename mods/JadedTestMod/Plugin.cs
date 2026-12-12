using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace JadedTestMod
{
    [BepInPlugin("jadedmodding.testmod", "Jaded Test Mod", "0.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> DebugConsole;
        internal static ConfigEntry<KeyCode> NoclipKey;
        internal static ConfigEntry<KeyCode> HighJumpKey;
        internal static ConfigEntry<float> JumpMultiplier;

        private void Awake()
        {
            Log = Logger;
            DebugConsole = Config.Bind("General", "DebugConsole", true, "Turns on the developers' debug console (opened with the ` key).");
            NoclipKey = Config.Bind("Keys", "Noclip", KeyCode.F8, "Toggles noclip.");
            HighJumpKey = Config.Bind("Keys", "HighJump", KeyCode.F7, "Toggles high jump.");
            JumpMultiplier = Config.Bind("General", "JumpMultiplier", 1.5f, "Jump strength while high jump is on.");
            new Harmony("jadedmodding.testmod").PatchAll();
        }
    }

    // The game sets debugMode to false when its UI starts, so set it again afterwards.
    [HarmonyPatch(typeof(UIControllerCW), "Start")]
    internal static class EnableDebugConsole
    {
        private static void Postfix(UIControllerCW __instance)
        {
            if (!Plugin.DebugConsole.Value) return;
            __instance.debugMode = true;
            Plugin.Log.LogInfo("Debug console enabled.");
        }
    }

    [HarmonyPatch(typeof(PlayerControllerCW), "Update")]
    internal static class PlayerKeys
    {
        private const float NormalJump = 16f; // value set in PlayerControllerCW.Reset
        private static bool highJump;

        private static void Postfix(PlayerControllerCW __instance)
        {
            if (Input.GetKeyDown(Plugin.NoclipKey.Value))
            {
                __instance.EnableNoclip();
                Plugin.Log.LogInfo("Noclip: " + __instance.noclip);
            }
            if (Input.GetKeyDown(Plugin.HighJumpKey.Value))
            {
                highJump = !highJump;
                if (!highJump) __instance.jumpForce = NormalJump;
                Plugin.Log.LogInfo("High jump: " + highJump);
            }
            // The game resets jumpForce on respawn, so keep applying it.
            if (highJump) __instance.jumpForce = NormalJump * Plugin.JumpMultiplier.Value;
        }
    }
}
