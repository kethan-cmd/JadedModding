# Speedrun tools

`JadedSpeedrun` has two parts. Install it like any BepInEx mod: put `JadedSpeedrun.dll` in `BepInEx\plugins\JadedSpeedrun`. Settings and keys are in `BepInEx\config\jadedmodding.speedrun.cfg`.

## TAS tools

| Key | |
|---|---|
| `-` | One step slower: 75%, 50%, 25%, 10%, 5%, 2% |
| `=` | One step faster, back up to normal |
| `\` | Freeze, or unfreeze |
| `]` | While frozen, run one frame |
| `F1` | Save a state to the current slot |
| `F2` | Load the state in the current slot |
| `F12` | Next slot (there are 9; states and replays share them) |
| `Insert` | Start recording a replay. Press again to stop and save it |
| `Delete` | Play the replay in the current slot. Press again to stop |

The speeds are the `Speeds` setting, so you can put in your own. The slowest ones are approximate, since the game can only show whole frames.

Why not Cheat Engine: its speedhack slows the clock the game reads, so each frame is a different length and things that count frames, physics steps or real time get out of step with each other. These tools leave the clock alone. Every frame moves the game on by exactly 1/50 of a second, which is one step of the game's physics, and slowing down only shows fewer of those frames each real second. So the game plays out the same way at any speed.

At normal speed with nothing frozen, recording or replaying, the tools change nothing.

**Frame advance.** While frozen, the game sees no key presses. Hold the keys you want, press `]`, and that one frame runs with those keys. A key counts as newly pressed if it wasn't held on the frame before.

**Savestates** hold where Prim is and everything she is doing: speed, dash, health, timers and so on. They don't hold enemies, breakable blocks or anything else in the level. Loading a state from another level takes you to that level. States are kept in `BepInEx\config\JadedSpeedrun`, so they are still there next time you play.

**Replays** are a savestate plus the keys and mouse position for every frame after it. Recording and playing both reload the level first, so it starts fresh each time, then go from the state. In a custom level the level isn't reloaded, so kill or break nothing before you start if you want the replay to match. Replays record the keyboard and mouse, not controllers, and are saved next to the states as plain text.

## Autosplitter

It talks to LiveSplit's TCP server, so there are no memory addresses to break when the game updates.

1. In LiveSplit, right-click > Control > **Start TCP Server** (do this every time LiveSplit opens).
2. Set LiveSplit to compare against **Game Time** if you want loads removed.
3. Start a new save. The timer starts when `StartScene` loads.

| Setting | Default | |
|---|---|---|
| `SplitOn` | `level` | `level`, `section` or `door`: what counts as a split |
| `RemoveLoads` | on | Game time stops the moment a door, the menu or anything else starts a load, and starts again once the loading screen has gone |
| `StartScene` | `PrologueSection1` | Where a new save begins. To start the timer somewhere else, look in `BepInEx\LogOutput.log` for `Scene loaded:` lines and put that name here |
| `Port` | 16834 | LiveSplit's server port |

Make one split in LiveSplit for each change the setting counts. It doesn't reset by itself, apart from starting fresh when `StartScene` loads from a new save.
