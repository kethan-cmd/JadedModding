using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace JadedSpeedrun
{
    // Slow motion, frame advance, savestates and replays, done inside the game instead of with Cheat Engine.
    //
    // Cheat Engine's speedhack slows the clock the game reads, so frames get long and uneven
    // and anything that counts real time, frames or physics steps falls out of step with the rest.
    // Here the game always sees the same thing: every frame is exactly 1/FrameRate seconds of game time
    // (Time.captureDeltaTime). Slowing down only shows fewer of those frames per real second.
    internal class Tas : MonoBehaviour
    {
        internal static Tas Instance;

        private int[] speeds;           // percent of normal speed, fastest first. speeds[0] is 100
        private int speed;              // which of them is in use
        private bool frozen;
        private bool stepping;          // run one frame, then freeze again
        private bool thawed;            // unfrozen this frame
        private float pausedScale = -1; // the game's own timeScale when we froze it, so its pause menu still works
        private bool applied;           // true while the frame settings below are ours
        private int savedVSync, savedFrameRate;
        private int slot = 1;
        private readonly Dictionary<int, State> states = new Dictionary<int, State>();
        private string message = "";
        private float messageUntil;

        // The game's keys go through Inputs while this is true.
        internal bool Holding => frozen || stepping;
        private bool Active => speed > 0 || frozen || Replay.Busy;

        private void Awake()
        {
            Instance = this;
            speeds = new[] { 100 }.Concat(Plugin.Speeds.Value.Split(',')
                .Select(s => int.TryParse(s.Trim(), out int percent) ? percent : 0)
                .Where(percent => percent > 0 && percent < 100).Distinct().OrderByDescending(percent => percent)).ToArray();
        }

        internal static void Say(string text)
        {
            Instance.message = text;
            Instance.messageUntil = Time.realtimeSinceStartup + 3f;
        }

        internal static string Slot(string kind, int number)
        {
            string folder = Path.Combine(BepInEx.Paths.ConfigPath, "JadedSpeedrun");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, kind + "-" + number + ".txt");
        }

        private void Update()
        {
            if (!Plugin.TasEnabled.Value)
            {
                if (Active || stepping) // switched off: back to normal
                {
                    if (Replay.Recording) Replay.StopRecording(slot);
                    if (Replay.Playing) Replay.StopPlaying();
                    stepping = false;
                    Unfreeze();
                    speed = 0;
                    Apply();
                }
                return;
            }
            if (stepping)
            {
                stepping = false;
                Freeze();
            }

            if (Inputs.RealDown(Plugin.SlowerKey.Value)) SetSpeed(Mathf.Min(speed + 1, speeds.Length - 1));
            if (Inputs.RealDown(Plugin.FasterKey.Value)) SetSpeed(Mathf.Max(speed - 1, 0));
            if (Inputs.RealDown(Plugin.PauseKey.Value))
            {
                if (frozen) Unfreeze();
                else Freeze();
                Apply();
            }
            if (frozen && Inputs.RealDown(Plugin.StepKey.Value))
            {
                Unfreeze();
                stepping = true; // this frame's update has run; the next one is the stepped frame
            }

            if (Inputs.RealDown(Plugin.SlotKey.Value))
            {
                slot = slot % 9 + 1;
                Say("Slot " + slot);
            }
            if (Inputs.RealDown(Plugin.SaveKey.Value)) SaveState();
            if (Inputs.RealDown(Plugin.LoadKey.Value)) LoadState();
            if (Inputs.RealDown(Plugin.RecordKey.Value))
            {
                if (Replay.Recording) Replay.StopRecording(slot);
                else Replay.Record(slot);
            }
            if (Inputs.RealDown(Plugin.PlayKey.Value))
            {
                if (Replay.Playing) Replay.StopPlaying();
                else Replay.Play(slot);
            }
        }

        // The game sets its speed and its physics step (0.02 s times the speed) every frame. Left alone, a freeze
        // would be undone, and a step of zero makes the physics run a burst of tiny steps. So both are put back
        // after the game has set them.
        private void LateUpdate()
        {
            if (frozen) Time.timeScale = 0f;
            if (frozen || thawed) Time.fixedDeltaTime = 0.02f * (frozen ? 1f : Time.timeScale);
            thawed = false;
            Centre();
            Inputs.EndFrame(frozen);
        }

        // A frame is meant to be one step of the game's physics, but the two are counted separately, and when they
        // line up exactly a frame can get no step or two. This nudges the length of the next frame so that it ends
        // halfway between two steps, where there is room either side. The physics steps themselves never change length.
        private void Centre()
        {
            if (!Active || frozen) return;
            int rate = Mathf.Max(1, Plugin.FrameRate.Value);
            float scale = Time.timeScale, step = Time.fixedDeltaTime, length = scale / rate;
            Time.captureDeltaTime = 1f / rate;
            if (scale <= 0f || step <= 0f || Mathf.Abs(length - step) > step * 0.01f) return; // only when a frame is one step long
            float end = Mathf.Repeat(Time.time - Time.fixedTime + length, step); // how far into a step the next frame would end
            float off = step * 0.5f - end;
            if (Mathf.Abs(off) > step * 0.3f) Time.captureDeltaTime = (length + off) / scale;
        }

        internal void SetSpeed(int value)
        {
            speed = value;
            Apply();
        }

        internal void SaveState()
        {
            if (Replay.Busy) return;
            State state = State.Capture();
            if (state == null)
            {
                Say("Nothing to save here");
                return;
            }
            states[slot] = state;
            File.WriteAllLines(Slot("state", slot), state.Lines());
            Say("Saved state " + slot);
        }

        internal void LoadState()
        {
            if (Replay.Busy) return;
            if (!states.TryGetValue(slot, out State state) && File.Exists(Slot("state", slot))) state = states[slot] = State.Read(File.ReadAllLines(Slot("state", slot)));
            if (state == null)
            {
                Say("State " + slot + " is empty");
                return;
            }
            int number = slot;
            StartCoroutine(state.Restore(false, problem => Say(problem ?? "Loaded state " + number)));
        }

        internal void Freeze()
        {
            if (frozen) return;
            frozen = true;
            pausedScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        internal void Unfreeze()
        {
            if (!frozen) return;
            frozen = false;
            thawed = true;
            Time.timeScale = pausedScale < 0 ? 1f : pausedScale;
            pausedScale = -1;
        }

        // For loading a level in the middle of a freeze. True if it was frozen.
        internal bool Thaw()
        {
            bool was = frozen;
            Unfreeze();
            return was;
        }

        internal void Refreeze()
        {
            Freeze();
            Apply();
        }

        internal void Apply()
        {
            int rate = Mathf.Max(1, Plugin.FrameRate.Value);
            if (Active)
            {
                if (!applied)
                {
                    applied = true;
                    savedVSync = QualitySettings.vSyncCount;
                    savedFrameRate = Application.targetFrameRate;
                }
                Time.captureDeltaTime = 1f / rate;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = frozen ? 30 : Mathf.Max(1, Mathf.RoundToInt(rate * speeds[speed] / 100f));
            }
            else if (applied)
            {
                applied = false;
                Time.captureDeltaTime = 0f;
                QualitySettings.vSyncCount = savedVSync;
                Application.targetFrameRate = savedFrameRate;
            }
        }

        private void OnGUI()
        {
            var parts = new List<string>();
            if (frozen) parts.Add("frozen (" + Plugin.StepKey.Value + " = 1 frame)");
            else if (speed > 0) parts.Add(speeds[speed] + "% speed");
            if (Replay.Status != "") parts.Add(Replay.Status);
            if (Time.realtimeSinceStartup < messageUntil) parts.Add(message);
            if (parts.Count > 0) GUI.Label(new Rect(8, 8, 700, 24), "TAS: " + string.Join("  |  ", parts));
        }
    }
}
