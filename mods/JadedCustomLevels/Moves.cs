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

        private const float SwingTime = 0.4f; // charging starts once the swing is over, so ordinary attacks don't set it off
        private const float ChargingSpeed = 0.5f; // how fast the player walks meanwhile, compared to normal

        private const int SpinHits = 3; // the game has 4, one for each stage
        private const int LastSpinStage = 5; // where the game ends the spin

        private static bool holding; // attack has been held since the last swing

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
        // Keeping attack held after a swing charges it, and the game does the rest when the key is let go.
        [HarmonyPatch("Update"), HarmonyPostfix]
        private static void ChargeSpin(PlayerControllerCW __instance, float ___attackStamp, ref float ___spinChargeStamp, float __state)
        {
            if (!Playing || !CustomLevel.Level.ChargedSpin || !AttackHeld())
            {
                holding = false;
                return;
            }
            if (___attackStamp != __state) holding = true;
            if (!holding || StaticDataCW.Time < ___attackStamp + SwingTime) return;
            holding = false;
            __instance.chargingSpin = true;
            ___spinChargeStamp = StaticDataCW.Time;
        }

        private static bool AttackHeld()
        {
            return Input.GetKey(StaticDataCW.Keys["Attack"]) || Input.GetKey(StaticDataCW.Keys["CtrlAttack"]) || TriggerInputCW.GetTrigger("CtrlAttack");
        }

        [HarmonyPatch("FixedUpdate"), HarmonyPrefix]
        private static void BeforeFixedUpdate(PlayerControllerCW __instance, ref int ___spinAttackStage, ref float ___inputDisableTimer, out float __state)
        {
            if (Playing && __instance.spinAttacking && ___spinAttackStage == SpinHits + 1)
            {
                ___spinAttackStage = LastSpinStage;
                ___inputDisableTimer -= 0.2f * (LastSpinStage - 1 - SpinHits); // 0.2 seconds for each hit left out
            }
            __state = __instance.xspeed;
            if (Playing && __instance.chargingSpin) __instance.xspeed *= ChargingSpeed;
            Unbind(__instance);
        }

        // Finalizers run even if the game's code throws, so the keys always come back.
        [HarmonyPatch("Update"), HarmonyFinalizer]
        private static void AfterUpdate() => Rebind();

        [HarmonyPatch("FixedUpdate"), HarmonyFinalizer]
        private static void AfterFixedUpdate(PlayerControllerCW __instance, float __state)
        {
            __instance.xspeed = __state;
            Rebind();
        }

        [HarmonyPatch("CheckGroundedWallJump"), HarmonyPrefix]
        private static bool FindWall(ref bool __result)
        {
            if (!Playing || (CustomLevel.Level.Without & Moves.WallJump) == 0) return true;
            __result = false;
            return false;
        }
    }
}
