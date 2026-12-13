using System;
using HarmonyLib;
using UnityEngine.SceneManagement;

namespace JadedCustomLevels
{
    [HarmonyPatch(typeof(GameInitializerCW), "Awake")]
    internal static class SwapLevel
    {
        private static bool Prefix(GameInitializerCW __instance)
        {
            if (Library.Borrowing) return false;

            Scene scene = __instance.gameObject.scene;
            if (!CustomLevel.Active)
            {
                if (scene.name == CustomLevel.Home) LevelBuilder.OpenLeftDoor(scene);
                return true;
            }
            if (scene.name != CustomLevel.Level.Theme.Scene)
            {
                CustomLevel.Cancel();
                return true;
            }

            StaticDataCW.PrevScene = ""; // otherwise coming from the next real level would start you at the exit
            CustomLevel.AllowAbilities();
            try
            {
                CustomLevel.Painter = LevelBuilder.Build(CustomLevel.Level, scene, CustomLevel.Editing);
                CustomLevel.Started();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Couldn't build the level: " + e);
                Editor.Say("Couldn't build the level. See BepInEx\\LogOutput.log.");
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(PlayerControllerCW), "ExitScene")]
    internal static class Doors
    {
        private const int Entrance = 0, Exit = 1;

        private static bool Prefix(PlayerControllerCW __instance, int ___whichBound)
        {
            if (___whichBound != Entrance && ___whichBound != Exit) return true;

            var manager = __instance.SceneManagerObj.GetComponent<SceneManagerCW>();
            if (!CustomLevel.Active)
            {
                if (___whichBound != Entrance || SceneManager.GetActiveScene().name != CustomLevel.Home) return true;
                MapScreen.OpenFromDoor();
                return false;
            }

            if (CustomLevel.Busy) return false;
            if (CustomLevel.Testing)
            {
                Editor.Say(___whichBound == Entrance ? "You left through the start." : "You reached the exit. " + Editor.ExitLeadsTo(CustomLevel.Level));
                CustomLevel.Edit(CustomLevel.Level);
            }
            else if (___whichBound == Exit)
            {
                CustomLevel.EnterNext(manager);
            }
            else
            {
                CustomLevel.EnterPrevious(manager);
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(SaveDataCW), "SaveDB")]
    internal static class GuardSave
    {
        private static void Prefix() => CustomLevel.RestoreSave();
        private static void Postfix() => CustomLevel.AllowAbilities();
    }

    [HarmonyPatch(typeof(SaveDataCW), "LoadDB")]
    internal static class GuardLoad
    {
        private static void Postfix() => CustomLevel.AllowAbilities();
    }

    // A postfix, because the game saves on its way to the menu and that save still has to be guarded.
    [HarmonyPatch(typeof(SceneManagerCW), "ReturnToMainMenu")]
    internal static class QuitToMenu
    {
        private static void Postfix() => CustomLevel.Cancel();
    }
}
