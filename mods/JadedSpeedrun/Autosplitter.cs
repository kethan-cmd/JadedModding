using System;
using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JadedSpeedrun
{
    // Drives LiveSplit through its TCP server, so no memory addresses are needed and game updates
    // don't break it. Start: StartScene loads. Split: a door leads into a new level (or section, or scene).
    // Loads: game time is paused from the moment anything starts a load (a door, a death, the menu) until
    // the new scene is in and the game's loading screen has gone. The game holds time still that whole while.
    internal class Autosplitter : MonoBehaviour
    {
        private static readonly BlockingCollection<string> outbox = new BlockingCollection<string>();
        private static readonly Regex Parts = new Regex(@"^(?:Level(\d+)|Prologue)Section(\d+)"); // the prologue counts as a level of its own

        private static string lastScene = "";
        private static bool running;
        private static bool paused;  // LiveSplit's game time is stopped
        private static bool loading; // a scene has been asked for and isn't in yet

        private void Awake()
        {
            SceneManager.sceneLoaded += Loaded;
            new Thread(Send) { IsBackground = true, Name = "LiveSplit" }.Start();
        }

        private static void Command(string command)
        {
            if (Plugin.Splitter.Value) outbox.Add(command);
        }

        private static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return; // the level editor loads other levels next to the current one
            string name = scene.name;
            Plugin.Log.LogInfo("Scene loaded: " + name);

            if (name == Plugin.StartScene.Value && !Parts.IsMatch(lastScene))
            {
                Command("reset");
                Command("starttimer");
                Command("initgametime");
                running = true;
                paused = false;
                if (Plugin.RemoveLoads.Value && LoadingScreen()) Pause(); // still fading in
            }
            else if (running && Parts.IsMatch(name) && Parts.IsMatch(lastScene) && IsNewSplit(lastScene, name))
            {
                Command("split");
            }
            loading = false;
            lastScene = name;
        }

        private static bool LoadingScreen() => FindObjectOfType<LoadingScreenCW>() != null;

        private static void Pause()
        {
            if (!running || paused || !Plugin.RemoveLoads.Value) return;
            paused = true;
            Command("pausegametime");
        }

        private static void LoadStarted()
        {
            loading = true;
            Pause();
        }

        private void Update()
        {
            if (!paused || loading || LoadingScreen()) return;
            paused = false;
            Command("unpausegametime");
        }

        private static bool IsNewSplit(string from, string to)
        {
            Match a = Parts.Match(from), b = Parts.Match(to);
            switch (Plugin.SplitOn.Value)
            {
                case "door": return from != to;
                case "section": return a.Groups[1].Value != b.Groups[1].Value || a.Groups[2].Value != b.Groups[2].Value;
                default: return a.Groups[1].Value != b.Groups[1].Value;
            }
        }

        // Doors, deaths and the menu all change scene through the loading screen.
        [HarmonyPatch(typeof(LoadingScreenCW), "Load")]
        internal static class LoadingScreenShown
        {
            private static void Prefix(LoadSceneMode mode)
            {
                if (mode == LoadSceneMode.Single) LoadStarted();
            }
        }

        // The few loads that skip the loading screen, such as restarting a scene.
        [HarmonyPatch(typeof(SceneManager), nameof(SceneManager.LoadScene), typeof(string), typeof(LoadSceneMode))]
        internal static class SceneAsked
        {
            private static void Prefix(LoadSceneMode mode)
            {
                if (mode == LoadSceneMode.Single) LoadStarted();
            }
        }

        [HarmonyPatch(typeof(SceneManager), nameof(SceneManager.LoadScene), typeof(string))]
        internal static class SceneAskedByName
        {
            private static void Prefix() => LoadStarted();
        }

        private static void Send()
        {
            TcpClient client = null;
            foreach (string command in outbox.GetConsumingEnumerable())
            {
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    try
                    {
                        if (client == null || !client.Connected)
                        {
                            client?.Close();
                            client = new TcpClient();
                            if (!client.ConnectAsync("127.0.0.1", Plugin.Port.Value).Wait(500)) throw new Exception("timed out");
                        }
                        byte[] bytes = Encoding.UTF8.GetBytes(command + "\r\n");
                        client.GetStream().Write(bytes, 0, bytes.Length);
                        break;
                    }
                    catch (Exception e)
                    {
                        client?.Close();
                        client = null;
                        if (attempt == 1) Plugin.Log.LogWarning("LiveSplit didn't get '" + command + "' (" + e.Message + "). Is its TCP server started?");
                    }
                }
            }
        }
    }
}
