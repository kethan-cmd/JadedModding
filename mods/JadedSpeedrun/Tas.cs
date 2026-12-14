using UnityEngine;

namespace JadedSpeedrun
{
    // Slow motion and frame advance, done inside the game instead of with Cheat Engine.
    //
    // Cheat Engine's speedhack slows the clock the game reads, so frames get long and uneven
    // and anything that counts real time, frames or physics steps falls out of step with the rest.
    // Here the game always sees the same thing: every frame is exactly 1/FrameRate seconds of game time
    // (Time.captureDeltaTime). Slowing down only shows fewer of those frames per real second.
    internal class Tas : MonoBehaviour
    {
        private int slowdown = 1;      // 1 = normal, 2 = half speed, up to 16
        private bool frozen;
        private bool stepping;          // run one frame, then freeze again
        private float pausedScale = -1; // the game's own timeScale when we froze it, so its pause menu still works
        private bool thawed;            // unfrozen this frame
        private bool applied;           // true while the frame settings below are ours
        private int savedVSync, savedFrameRate;

        private bool Active => slowdown > 1 || frozen;

        private void Update()
        {
            if (!Plugin.TasEnabled.Value)
            {
                if (Active || stepping) { stepping = false; Unfreeze(); slowdown = 1; Apply(); } // switched off: back to normal
                return;
            }
            if (stepping)
            {
                stepping = false;
                Freeze();
            }

            if (Input.GetKeyDown(Plugin.SlowerKey.Value)) SetSlowdown(Mathf.Min(slowdown * 2, 16));
            if (Input.GetKeyDown(Plugin.FasterKey.Value)) SetSlowdown(Mathf.Max(slowdown / 2, 1));
            if (Input.GetKeyDown(Plugin.PauseKey.Value))
            {
                if (frozen) Unfreeze();
                else Freeze();
                Apply();
            }
            if (frozen && Input.GetKeyDown(Plugin.StepKey.Value))
            {
                Unfreeze();
                stepping = true; // this frame's update has run; the next one is the stepped frame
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
        }

        private void SetSlowdown(int value)
        {
            slowdown = value;
            Apply();
        }

        private void Freeze()
        {
            if (frozen) return;
            frozen = true;
            pausedScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        private void Unfreeze()
        {
            if (!frozen) return;
            frozen = false;
            thawed = true;
            Time.timeScale = pausedScale < 0 ? 1f : pausedScale;
            pausedScale = -1;
        }

        private void Apply()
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
                Application.targetFrameRate = frozen ? 30 : Mathf.Max(1, rate / slowdown);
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
            if (!Active) return;
            string text = frozen ? "TAS: frozen (" + Plugin.StepKey.Value + " = 1 frame)" : "TAS: 1/" + slowdown + " speed";
            GUI.Label(new Rect(8, 8, 400, 24), text);
        }
    }
}
