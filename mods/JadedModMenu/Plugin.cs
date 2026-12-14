using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using UnityEngine;

namespace JadedModMenu
{
    // Lists every loaded mod. A mod gets a switch only if it has an on/off setting of its own:
    // a true/false setting called "Enabled". Mods without one are listed with no switch.
    [BepInPlugin("jadedmodding.modmenu", "Jaded Mod Menu", "0.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ConfigEntry<KeyCode> MenuKey;

        private void Awake()
        {
            MenuKey = Config.Bind("Keys", "Menu", KeyCode.F11, "Opens and closes the mod list.");
            // Jaded clears out BepInEx's own object, so the menu needs one hidden from it.
            var runner = new GameObject("JadedModMenu") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(runner);
            runner.AddComponent<Menu>();
        }
    }

    internal class Menu : MonoBehaviour
    {
        private class Mod
        {
            public string Name, Version;
            public List<(string Label, ConfigEntry<bool> Entry)> Switches = new List<(string, ConfigEntry<bool>)>();
        }

        private bool open;
        private List<Mod> mods;
        private Vector2 scroll;

        private void Update()
        {
            if (!Input.GetKeyDown(Plugin.MenuKey.Value)) return;
            open = !open;
            if (open) mods = FindMods(); // read fresh each time, so it sees every mod that has loaded
        }

        private static List<Mod> FindMods()
        {
            var found = new List<Mod>();
            foreach (PluginInfo info in Chainloader.PluginInfos.Values.OrderBy(p => p.Metadata.Name))
            {
                var mod = new Mod { Name = info.Metadata.Name, Version = info.Metadata.Version.ToString() };
                // The game destroys BepInEx's object, so Unity calls the plugin "null", but its settings are still there.
                ConfigFile config = ReferenceEquals(info.Instance, null) ? null : info.Instance.Config;
                if (config != null)
                {
                    foreach (var pair in config)
                    {
                        if (pair.Key.Key != "Enabled" || !(pair.Value is ConfigEntry<bool> entry)) continue;
                        string section = pair.Key.Section;
                        mod.Switches.Add((section == "General" ? "On" : section, entry));
                    }
                }
                found.Add(mod);
            }
            return found;
        }

        private void OnGUI()
        {
            if (!open || mods == null) return;
            var window = new Rect(Screen.width / 2f - 220f, Screen.height / 2f - 200f, 440f, 400f);
            GUI.Box(window, "Mods (" + Plugin.MenuKey.Value + " to close)");
            GUILayout.BeginArea(new Rect(window.x + 10f, window.y + 26f, window.width - 20f, window.height - 36f));
            scroll = GUILayout.BeginScrollView(scroll);
            foreach (Mod mod in mods)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(mod.Name + "  " + mod.Version, GUILayout.Width(210f));
                if (mod.Switches.Count == 0) GUILayout.Label("(no on/off setting)");
                foreach (var (label, entry) in mod.Switches)
                    entry.Value = GUILayout.Toggle(entry.Value, label + ": " + (entry.Value ? "on" : "off"), "button");
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
