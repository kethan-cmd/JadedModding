using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JadedCustomLevels
{
    // A custom level borrows a real level's scene. This keeps track of when that is happening,
    // and stops it from changing the player's save.
    public static class CustomLevel
    {
        // The real level whose left side leads to the custom level, and where leaving it brings you back.
        public const string Home = "Level1Section1Scene1";

        public static bool Active { get; private set; }
        public static bool Editing { get; private set; }
        public static bool Testing { get; private set; } // playing from the editor
        public static bool Busy { get; private set; }
        public static LevelFile Level { get; private set; }
        public static Painter Painter;

        private static float spikeX, spikeY;
        private static int furthestCheckpoint, furthestScene, sceneNumber, abilities;
        private static string sceneName;

        public static void Enter(SceneManagerCW manager, bool homeOnFailure)
        {
            LevelFile level;
            try
            {
                level = LevelFile.Load(Plugin.LevelPath);
                string problem = level.Problem();
                if (problem != null) throw new Exception(problem);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Can't play " + Plugin.LevelPath + ": " + e.Message);
                Editor.Say("Can't play " + Plugin.LevelName.Value + ": " + e.Message);
                if (homeOnFailure)
                {
                    Cancel();
                    manager.ChangeScene(Home, false);
                }
                return;
            }
            Go(level, false, false, null, manager);
        }

        public static void Edit(LevelFile level) => Go(level, true, false, null, null);

        public static void Test(Vector2? from) => Go(Level, false, true, from, null);

        private static void Go(LevelFile level, bool editing, bool testing, Vector2? spawn, SceneManagerCW manager)
        {
            if (Busy) return;
            Busy = true;
            Editor.Instance.StartCoroutine(Travel(level, editing, testing, spawn, manager));
        }

        private static IEnumerator Travel(LevelFile level, bool editing, bool testing, Vector2? spawn, SceneManagerCW manager)
        {
            Time.timeScale = 0f;
            yield return null; // let the loading screen draw
            yield return Library.Load(editing ? Library.AllScenes() : Library.ScenesFor(level));

            if (!Active) RememberSave();
            Active = true;
            Editing = editing;
            Testing = testing;
            Level = level;
            AllowAbilities();

            if (spawn != null)
            {
                StaticDataCW.SpawnAtCP = -2; // "use MenuSpawnPos"
                StaticDataCW.MenuSpawnPos = spawn.Value;
            }
            Open(level.Theme.Scene, manager);

            if (manager == null)
            {
                // The new ground takes a few frames to become solid. Without the pause the player falls through it.
                for (int i = 0; i < 12; i++)
                {
                    Time.timeScale = 0f;
                    yield return null;
                }
                Time.timeScale = 1f;
            }
            Busy = false;
        }

        private static void Open(string scene, SceneManagerCW manager)
        {
            if (manager != null)
            {
                manager.ChangeScene(scene, false);
                return;
            }
            StaticDataCW.Dying = false;
            StaticDataCW.PrevScene = "";
            SceneManager.LoadScene(scene);
        }

        // Without a manager there is no fade.
        public static void Leave(SceneManagerCW manager)
        {
            Cancel();
            if (manager == null) Time.timeScale = 1f;
            Open(Home, manager);
        }

        public static void Cancel()
        {
            RestoreSave();
            Active = Editing = Testing = false;
            Painter = null;
        }

        private static void RememberSave()
        {
            Game save = Game.loadedGame;
            if (save == null) return;
            spikeX = save.currentSpikePointx;
            spikeY = save.currentSpikePointy;
            furthestCheckpoint = save.furthestCP;
            furthestScene = save.furthestScene;
            sceneNumber = save.currentSceneNum;
            sceneName = save.currentScene;
            abilities = save.abilitiesUnlocked;
        }

        public static void RestoreSave()
        {
            Game save = Game.loadedGame;
            if (!Active || save == null) return;
            save.currentSpikePointx = spikeX;
            save.currentSpikePointy = spikeY;
            save.furthestCP = furthestCheckpoint;
            save.furthestScene = furthestScene;
            save.currentSceneNum = sceneNumber;
            save.currentScene = sceneName;
            save.abilitiesUnlocked = abilities;
        }

        // A new save can't attack or dash yet (-1 and below). Custom levels shouldn't depend on that.
        public static void AllowAbilities()
        {
            Game save = Game.loadedGame;
            if (Active && save != null && save.abilitiesUnlocked < 0) save.abilitiesUnlocked = 0;
        }
    }
}
