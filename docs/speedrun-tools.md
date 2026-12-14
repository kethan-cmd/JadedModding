# Speedrun tools

`JadedSpeedrun` has two parts. Install it like any BepInEx mod: put `JadedSpeedrun.dll` in `BepInEx\plugins\JadedSpeedrun`. Settings and keys are in `BepInEx\config\jadedmodding.speedrun.cfg`.

## TAS tools

| Key | |
|---|---|
| `-` | Half speed (down to 1/16) |
| `=` | Double speed (back up to normal) |
| `\` | Freeze, or unfreeze |
| `]` | While frozen, run one frame |

Why not Cheat Engine: its speedhack slows the clock the game reads, so each frame is a different length and things that count frames, physics steps or real time get out of step with each other. These tools leave the clock alone. Every frame moves the game on by exactly 1/60 of a second (`FrameRate` in the settings), and slowing down only shows fewer of those frames each real second. So the game plays the same at 1/16 speed as at full speed, just slower.

At normal speed with nothing frozen, the tools change nothing.

## Autosplitter

It talks to LiveSplit's TCP server, so there are no memory addresses to break when the game updates.

1. In LiveSplit, right-click > Control > **Start TCP Server** (do this every time LiveSplit opens).
2. Set LiveSplit to compare against **Game Time** if you want loads removed.
3. Start a new save. The timer starts when `StartScene` loads.

| Setting | Default | |
|---|---|---|
| `SplitOn` | `level` | `level`, `section` or `door`: what counts as a split |
| `RemoveLoads` | on | Game time pauses from touching a door until the next scene has loaded |
| `StartScene` | `PrologueSection1` | Where a new save begins. To start the timer somewhere else, look in `BepInEx\LogOutput.log` for `Scene loaded:` lines and put that name here |
| `Port` | 16834 | LiveSplit's server port |

Make one split in LiveSplit for each change the setting counts. It doesn't reset by itself, apart from starting fresh when `StartScene` loads from a new save.
