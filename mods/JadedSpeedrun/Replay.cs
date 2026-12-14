using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace JadedSpeedrun
{
    // A replay is a savestate and then, for every frame after it, which keys were held and where the mouse was.
    // Playing it loads the state and feeds those back in. Recording and playing both start from a fresh copy
    // of the level and run at the steady TAS frame rate, so the same inputs meet the same game each time.
    internal static class Replay
    {
        private struct Frame
        {
            public KeyCode[] Held;
            public Vector3 Mouse;
        }

        private static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        private static List<Frame> frames = new List<Frame>();
        private static State start;
        private static int at;
        private static bool starting;         // loading the state before a recording or a replay
        private static bool armRecord, armPlay; // begin in a few frames
        private static int armIn;

        internal static bool Recording { get; private set; }
        internal static bool Playing { get; private set; }
        internal static bool Busy => Recording || Playing || starting || armRecord || armPlay;
        internal static bool Waiting => starting || armRecord || armPlay; // the game gets no keys meanwhile
        internal static string Status => Recording ? "recording, frame " + frames.Count : Playing ? "replay, frame " + at + " of " + frames.Count : starting ? "getting ready" : "";

        internal static bool Held(KeyCode key) => at < frames.Count && Array.IndexOf(frames[at].Held, key) >= 0;
        internal static Vector3 Mouse => frames.Count == 0 ? Vector3.zero : frames[Mathf.Min(at, frames.Count - 1)].Mouse;

        internal static void Add(KeyCode[] held, Vector3 mouse) => frames.Add(new Frame { Held = held, Mouse = mouse });

        internal static void Next()
        {
            if (++at < frames.Count) return;
            Playing = false;
            Tas.Instance.Apply();
            Tas.Say("Replay finished");
        }

        // Recording and playing begin at the end of a frame, so the first frame they see is a whole one, and a few
        // frames after the state is loaded, so the frame timing has settled the same way every time.
        internal static void Arm()
        {
            if ((!armRecord && !armPlay) || --armIn > 0) return;
            Recording = armRecord;
            Playing = armPlay;
            armRecord = armPlay = false;
            Inputs.Forget();
        }

        internal static void Record(int slot)
        {
            if (Busy) return;
            State state = State.Capture();
            if (state == null)
            {
                Tas.Say("Nothing to record here");
                return;
            }
            Begin(state, () =>
            {
                start = state;
                frames = new List<Frame>();
                armRecord = true;
                armIn = 4;
                Tas.Say("Recording replay " + slot);
            });
        }

        internal static void StopRecording(int slot)
        {
            Recording = false;
            Tas.Instance.Apply();
            var lines = start.Lines();
            lines.Add("frames");
            lines.AddRange(frames.Select(f => f.Mouse.x.ToString("R", Plain) + " " + f.Mouse.y.ToString("R", Plain) + "|" + string.Join(",", f.Held.Select(k => ((int)k).ToString(Plain)))));
            File.WriteAllLines(Tas.Slot("replay", slot), lines);
            Tas.Say("Saved replay " + slot + " (" + frames.Count + " frames)");
        }

        internal static void Play(int slot)
        {
            if (Busy) return;
            string path = Tas.Slot("replay", slot);
            if (!File.Exists(path))
            {
                Tas.Say("Replay " + slot + " is empty");
                return;
            }
            string[] lines = File.ReadAllLines(path);
            int split = Array.IndexOf(lines, "frames");
            State state = split < 0 ? null : State.Read(lines.Take(split));
            if (state == null)
            {
                Tas.Say("Replay " + slot + " can't be read");
                return;
            }
            var read = new List<Frame>();
            foreach (string line in lines.Skip(split + 1))
            {
                string[] parts = line.Split('|');
                string[] mouse = parts[0].Split(' ');
                read.Add(new Frame
                {
                    Mouse = new Vector3(float.Parse(mouse[0], Plain), float.Parse(mouse[1], Plain), 0f),
                    Held = parts[1].Length == 0 ? new KeyCode[0] : parts[1].Split(',').Select(k => (KeyCode)int.Parse(k, Plain)).ToArray(),
                });
            }
            if (read.Count == 0)
            {
                Tas.Say("Replay " + slot + " has no frames");
                return;
            }
            Begin(state, () =>
            {
                start = state;
                frames = read;
                at = 0;
                armPlay = true;
                armIn = 4;
                Tas.Say("Playing replay " + slot);
            });
        }

        internal static void StopPlaying()
        {
            Playing = false;
            Tas.Instance.Apply();
            Tas.Say("Replay stopped");
        }

        private static void Begin(State state, Action ready)
        {
            starting = true;
            Tas.Instance.Apply();
            Tas.Instance.StartCoroutine(state.Restore(true, problem =>
            {
                starting = false;
                if (problem == null) ready();
                else Tas.Say(problem);
                Tas.Instance.Apply();
            }));
        }
    }
}
