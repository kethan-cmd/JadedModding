using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JadedSpeedrun
{
    // A savestate: where Prim is and everything her own code remembers (every plain value in PlayerControllerCW).
    // It does not hold enemies, breakable blocks or anything else in the level. Loading in another level,
    // or for a replay, reloads the level first so those start fresh.
    internal class State
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        private readonly Dictionary<string, string> values = new Dictionary<string, string>();

        internal string Scene => values["scene"];

        internal static bool InCustomLevel()
        {
            Type type = Type.GetType("JadedCustomLevels.CustomLevel, JadedCustomLevels");
            return type != null && (bool)type.GetProperty("Active").GetValue(null);
        }

        internal static State Capture()
        {
            var player = UnityEngine.Object.FindObjectOfType<PlayerControllerCW>();
            if (player == null) return null;
            var state = new State();
            var body = player.GetComponent<Rigidbody2D>();
            state.values["scene"] = SceneManager.GetActiveScene().name;
            state.values["custom"] = InCustomLevel() ? "1" : "0";
            state.values["clock"] = Text(StaticDataCW.Time);
            state.values["position"] = Text((Vector3)body.position);
            state.values["velocity"] = Text((Vector3)body.velocity);
            state.values["gravity"] = Text(body.gravityScale);
            state.values["ghost"] = player.GetComponent<BoxCollider2D>().isTrigger ? "1" : "0";
            if (Camera.main != null) state.values["camera"] = Text(Camera.main.transform.position);
            state.values["random"] = JsonUtility.ToJson(UnityEngine.Random.state);
            foreach (FieldInfo field in typeof(PlayerControllerCW).GetFields(Fields))
            {
                string text = Text(field.GetValue(player));
                if (text != null) state.values["." + field.Name] = text;
            }
            return state;
        }

        // Null when it worked, otherwise why not.
        internal IEnumerator Restore(bool freshLevel, Action<string> done)
        {
            bool custom = InCustomLevel();
            if (custom != (values["custom"] == "1"))
            {
                done(custom ? "That state is from the campaign. Leave the custom level first." : "That state is from a custom level. Open the level first.");
                yield break;
            }
            if (custom && SceneManager.GetActiveScene().name != Scene)
            {
                done("That state is from a different custom level.");
                yield break;
            }
            if (!custom && (freshLevel || SceneManager.GetActiveScene().name != Scene))
            {
                bool frozen = Tas.Instance.Thaw();
                SceneManager.LoadScene(Scene);
                yield return null;
                // The level needs a moment to put Prim in and finish its own setup before she can be moved.
                float limit = Time.realtimeSinceStartup + 15f;
                int settled = 0;
                while (settled < 60 && Time.realtimeSinceStartup < limit)
                {
                    if (UnityEngine.Object.FindObjectOfType<PlayerControllerCW>() != null && UnityEngine.Object.FindObjectOfType<LoadingScreenCW>() == null) settled++;
                    yield return null;
                }
                if (frozen) Tas.Instance.Refreeze();
            }
            var player = UnityEngine.Object.FindObjectOfType<PlayerControllerCW>();
            if (player == null)
            {
                done("Prim isn't in this level.");
                yield break;
            }
            Apply(player);
            done(null);
        }

        private void Apply(PlayerControllerCW player)
        {
            // The game's clock has moved on since the save, so every time Prim's code wrote down moves on with it.
            float later = StaticDataCW.Time - float.Parse(values["clock"], Plain);
            foreach (FieldInfo field in typeof(PlayerControllerCW).GetFields(Fields))
            {
                if (!values.TryGetValue("." + field.Name, out string text)) continue;
                object value = Parse(field.FieldType, text);
                if (value is float time && IsTime(field.Name)) value = time + later;
                field.SetValue(player, value);
            }
            var body = player.GetComponent<Rigidbody2D>();
            Vector3 position = (Vector3)Parse(typeof(Vector3), values["position"]);
            player.transform.position = position;
            body.position = position;
            body.velocity = (Vector3)Parse(typeof(Vector3), values["velocity"]);
            body.gravityScale = float.Parse(values["gravity"], Plain);
            player.GetComponent<BoxCollider2D>().isTrigger = values["ghost"] == "1";
            if (Camera.main != null && values.TryGetValue("camera", out string camera)) Camera.main.transform.position = (Vector3)Parse(typeof(Vector3), camera);
            UnityEngine.Random.state = JsonUtility.FromJson<UnityEngine.Random.State>(values["random"]);
        }

        private static bool IsTime(string name)
        {
            string lower = name.ToLowerInvariant();
            return lower.Contains("stamp") || lower.Contains("timer") || name == "timeEndedZip";
        }

        private static string Text(object value)
        {
            switch (value)
            {
                case bool b: return b ? "1" : "0";
                case int i: return i.ToString(Plain);
                case float f: return f.ToString("R", Plain);
                case double d: return d.ToString("R", Plain);
                case string s: return s.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\r", "");
                case Enum e: return Convert.ToInt32(e).ToString(Plain);
                case Vector2 v: return Text(v.x) + " " + Text(v.y);
                case Vector3 v: return Text(v.x) + " " + Text(v.y) + " " + Text(v.z);
                default: return null;
            }
        }

        private static object Parse(Type type, string text)
        {
            if (type == typeof(bool)) return text == "1";
            if (type == typeof(int)) return int.Parse(text, Plain);
            if (type == typeof(float)) return float.Parse(text, Plain);
            if (type == typeof(double)) return double.Parse(text, Plain);
            if (type == typeof(string)) return text.Replace("\\n", "\n").Replace("\\\\", "\\");
            if (type.IsEnum) return Enum.ToObject(type, int.Parse(text, Plain));
            string[] parts = text.Split(' ');
            if (type == typeof(Vector2)) return new Vector2(float.Parse(parts[0], Plain), float.Parse(parts[1], Plain));
            return new Vector3(float.Parse(parts[0], Plain), float.Parse(parts[1], Plain), float.Parse(parts[2], Plain));
        }

        internal List<string> Lines()
        {
            var lines = new List<string>();
            foreach (var pair in values) lines.Add(pair.Key + "=" + pair.Value);
            return lines;
        }

        internal static State Read(IEnumerable<string> lines)
        {
            var state = new State();
            foreach (string line in lines)
            {
                int split = line.IndexOf('=');
                if (split > 0) state.values[line.Substring(0, split)] = line.Substring(split + 1);
            }
            return state.values.ContainsKey("scene") && state.values.ContainsKey("position") ? state : null;
        }
    }
}
