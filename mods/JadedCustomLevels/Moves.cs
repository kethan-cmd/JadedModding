using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace JadedCustomLevels
{
    [Flags]
    public enum Moves { None = 0, Jump = 1, WallJump = 2, Dash = 4, Attack = 8, Slam = 16 }

    // Takes moves away by unbinding their keys, but only while the player's own code is reading them.
    // Menus and the saved key settings never notice.
    [HarmonyPatch(typeof(PlayerControllerCW))]
    internal static class MoveLimits
    {
        private static readonly (Moves Move, string Key)[] Bindings =
        {
            (Moves.Jump, "Jump"), (Moves.Jump, "CtrlJump"),
            (Moves.Dash, "Dash"), (Moves.Dash, "CtrlDash"),
            (Moves.Attack, "Attack"), (Moves.Attack, "CtrlAttack"),
            (Moves.Slam, "Special"), (Moves.Slam, "CtrlSpecial"),
        };

        private static readonly Dictionary<string, KeyCode> unbound = new Dictionary<string, KeyCode>();

        private static bool Playing => CustomLevel.Active && !CustomLevel.Editing;

        private static void Unbind(PlayerControllerCW player)
        {
            if (!Playing) return;
            Moves without = CustomLevel.Level.Without;
            if (player.inCannon) without &= ~Moves.Dash; // the dash key fires the cannon, so without it you'd be stuck
            if (without == Moves.None) return;
            foreach (var binding in Bindings)
            {
                if ((without & binding.Move) == 0 || !StaticDataCW.Keys.TryGetValue(binding.Key, out KeyCode key)) continue;
                unbound[binding.Key] = key;
                StaticDataCW.Keys[binding.Key] = KeyCode.None;
            }
        }

        private static void Rebind()
        {
            foreach (var binding in unbound) StaticDataCW.Keys[binding.Key] = binding.Value;
            unbound.Clear();
        }

        [HarmonyPatch("Update"), HarmonyPrefix]
        private static void BeforeUpdate(PlayerControllerCW __instance, float ___attackStamp, out float __state)
        {
            __state = ___attackStamp;
            Unbind(__instance);
        }

        // The charged spin was cut from the game, but only the part that starts charging is gone.
        // Holding attack after a swing charges it, and the game does the rest when the key is let go.
        [HarmonyPatch("Update"), HarmonyPostfix]
        private static void ChargeSpin(PlayerControllerCW __instance, float ___attackStamp, ref float ___spinChargeStamp, float __state)
        {
            if (!Playing || !CustomLevel.Level.ChargedSpin || ___attackStamp == __state || !AttackHeld()) return;
            __instance.chargingSpin = true;
            ___spinChargeStamp = StaticDataCW.Time;
        }

        private static bool AttackHeld()
        {
            return Input.GetKey(StaticDataCW.Keys["Attack"]) || Input.GetKey(StaticDataCW.Keys["CtrlAttack"]) || TriggerInputCW.GetTrigger("CtrlAttack");
        }

        [HarmonyPatch("FixedUpdate"), HarmonyPrefix]
        private static void BeforeFixedUpdate(PlayerControllerCW __instance) => Unbind(__instance);

        // Finalizers run even if the game's code throws, so the keys always come back.
        [HarmonyPatch("Update"), HarmonyFinalizer]
        private static void AfterUpdate() => Rebind();

        [HarmonyPatch("FixedUpdate"), HarmonyFinalizer]
        private static void AfterFixedUpdate() => Rebind();

        [HarmonyPatch("CheckGroundedWallJump"), HarmonyPrefix]
        private static bool FindWall(ref bool __result)
        {
            if (!Playing || (CustomLevel.Level.Without & Moves.WallJump) == 0) return true;
            __result = false;
            return false;
        }
    }
}
