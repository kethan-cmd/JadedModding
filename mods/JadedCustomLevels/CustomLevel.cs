using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
        public static bool Cleared; // every wave was beaten on this visit, so dying doesn't bring the fight back

        // The levels walked through to get here, so the start door can lead back.
        private static readonly Stack<LevelFile> trail = new Stack<LevelFile>();

        private static Map run; // the map being played, or null when it doesn't count, like in the editor
        private static float clock;
        private static bool clockRuns;

        private static float spikeX, spikeY;
        private static int furthestCheckpoint, furthestScene, sceneNumber, abilities;
        private static string sceneName;

        // Starts a map at one of its levels. A run that skips the beginning gets no time, which is a negative one here.
        public static void Play(LevelFile level, float elapsed, SceneManagerCW manager)
        {
            trail.Clear();
            StopRun();
            run = level.Map;
            clock = elapsed;
            Enter(level, false, manager);
        }

        public static void EnterNext(SceneManagerCW manager)
        {
            LevelFile next;
            try
            {
                next = Level.Map.After(Level);
                string problem = next?.Problem();
                if (problem != null) throw new Exception("Can't play " + next.Name + ". " + problem);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e.Message);
                Editor.Say(e.Message);
                Leave(manager);
                return;
            }
            if (run != null) Progress.Of(run).Done.Add(Level.Name);
            if (next == null)
            {
                Finish();
                Leave(manager);
                return;
            }
            trail.Push(Level);
            Enter(next, false, manager);
        }

        public static void EnterPrevious(SceneManagerCW manager)
        {
            if (trail.Count == 0) Leave(manager);
            else Enter(trail.Pop(), true, manager);
        }

        private static void Enter(LevelFile level, bool atExit, SceneManagerCW manager)
        {
            Vector2? spawn = null;
            if (atExit) spawn = LevelBuilder.Stand(level.Find('X').First());
            Go(level, false, false, spawn, manager);
            Cleared = atExit;
            if (run == null) return;
            Progress.Record record = Progress.Of(run);
            record.Level = level.Name;
            record.Elapsed = clock;
            record.Played = DateTime.Now.Ticks;
            Progress.Save();
        }

        private static void Finish()
        {
            if (run == null) return;
            Progress.Record record = Progress.Of(run);
            record.Finished = true;
            record.Level = "";
            record.Elapsed = 0f;
            string result = "Finished " + run.Title;
            if (clock >= 0f)
            {
                bool best = record.Best == 0f || clock < record.Best;
                result += " in " + Progress.Time(clock) + (best && record.Best > 0f ? ". That's your best time." : ".");
                if (best) record.Best = clock;
            }
            else
            {
                result += ".";
            }
            Progress.Save();
            MapScreen.OpenAtHome(result, run);
            run = null;
        }

        // Remembers the time so far, so that Continue can go on from it.
        public static void StopRun()
        {
            if (run == null) return;
            Progress.Of(run).Elapsed = clock;
            Progress.Save();
            run = null;
        }

        public static void Tick()
        {
            // The game's slow motion doesn't slow the clock, but pausing stops it.
            if (clockRuns && run != null && clock >= 0f && Time.timeScale > 0f) clock += Time.unscaledDeltaTime;
        }

        public static void Started() => clockRuns = !Editing && !Testing;

        public static void Edit(LevelFile level)
        {
            StopRun();
            Go(level, true, false, null, null);
        }

        public static void Test(Vector2? from) => Go(Level, false, true, from, null);

        private static void Go(LevelFile level, bool editing, bool testing, Vector2? spawn, SceneManagerCW manager)
        {
            if (Busy) return;
            Busy = true;
            Cleared = false;
            clockRuns = false;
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
                // The editor turned pausing off, and the game keeps it off.
                var kept = UnityEngine.Object.FindObjectOfType<SceneManagerCW>();
                if (!editing && kept != null) kept.unpausable = false;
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
            StopRun();
            clockRuns = false;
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
