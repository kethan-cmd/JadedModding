using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace JadedSpeedrun
{
    // Stands between the game and the keyboard while the game is frozen, stepped or replayed.
    //
    // The game reads its keys every drawn frame, even when time is stopped, so a press made while frozen
    // would be used up before the frame it was meant for. Here a "live" frame is one that moves the game on.
    // On a live frame the game sees which keys are held, and a key counts as just pressed if it wasn't held
    // on the live frame before. On every other frame it sees nothing new. A replay swaps the keyboard and
    // mouse for the recorded ones.
    //
    // Only the game's own bound keys go through this, so other mods' hotkeys keep working. Controllers don't.
    [HarmonyPatch(typeof(Input))]
    internal static class Inputs
    {
        private static bool real;       // let the next question through to Unity
        private static int frame = -1;  // the drawn frame the tables below are for
        private static bool live = true, nextLive = true;
        private static Dictionary<KeyCode, bool> now = new Dictionary<KeyCode, bool>(), before = new Dictionary<KeyCode, bool>();
        private static readonly HashSet<KeyCode> gameKeys = new HashSet<KeyCode>();

        private static bool Active => Tas.Instance != null && (Tas.Instance.Holding || Replay.Busy);

        internal static bool RealDown(KeyCode key)
        {
            real = true;
            try { return Input.GetKeyDown(key); }
            finally { real = false; }
        }

        private static bool RealHeld(KeyCode key)
        {
            real = true;
            try { return Input.GetKey(key); }
            finally { real = false; }
        }

        private static Vector3 RealMouse()
        {
            real = true;
            try { return Input.mousePosition; }
            finally { real = false; }
        }

        private static void Begin()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            live = nextLive;
            foreach (KeyCode key in StaticDataCW.Keys.Values)
                if (key != KeyCode.None) gameKeys.Add(key);
            if (!live) return;
            var spare = before;
            before = now;
            now = spare;
            now.Clear();
        }

        private static bool Held(KeyCode key)
        {
            if (now.TryGetValue(key, out bool held)) return held;
            if (!live || Replay.Waiting) return false;
            held = Replay.Playing ? Replay.Held(key) : RealHeld(key);
            now[key] = held;
            return held;
        }

        [HarmonyPatch(nameof(Input.GetKey), typeof(KeyCode)), HarmonyPrefix]
        private static bool GetKey(KeyCode key, ref bool __result)
        {
            if (real || !Active) return true;
            Begin();
            if (!gameKeys.Contains(key)) return true;
            __result = Held(key);
            return false;
        }

        [HarmonyPatch(nameof(Input.GetKeyDown), typeof(KeyCode)), HarmonyPrefix]
        private static bool GetKeyDown(KeyCode key, ref bool __result)
        {
            if (real || !Active) return true;
            Begin();
            if (!gameKeys.Contains(key)) return true;
            __result = live && Held(key) && !(before.TryGetValue(key, out bool was) && was);
            return false;
        }

        [HarmonyPatch(nameof(Input.GetKeyUp), typeof(KeyCode)), HarmonyPrefix]
        private static bool GetKeyUp(KeyCode key, ref bool __result)
        {
            if (real || !Active) return true;
            Begin();
            if (!gameKeys.Contains(key)) return true;
            __result = live && !Held(key) && before.TryGetValue(key, out bool was) && was;
            return false;
        }

        [HarmonyPatch(nameof(Input.mousePosition), MethodType.Getter), HarmonyPrefix]
        private static bool MousePosition(ref Vector3 __result)
        {
            if (real || !Replay.Playing) return true;
            __result = Replay.Mouse;
            return false;
        }

        // Called once a frame after the game has read its keys. frozen: the next frame will not move the game on.
        internal static void EndFrame(bool frozen)
        {
            Begin();
            if (live && Replay.Recording)
            {
                var held = new List<KeyCode>();
                foreach (KeyCode key in gameKeys)
                    if (Held(key)) held.Add(key);
                Replay.Add(held.ToArray(), RealMouse());
            }
            else if (live && Replay.Playing) Replay.Next();
            Replay.Arm();
            nextLive = !frozen && !(Replay.Busy && Loading());
            if (!Active)
            {
                now.Clear();
                before.Clear();
            }
        }

        // Starts the next frame with no memory of the keys, so anything held then counts as just pressed.
        internal static void Forget()
        {
            now.Clear();
            before.Clear();
        }

        private static bool Loading() => Object.FindObjectOfType<LoadingScreenCW>() != null;
    }
}
