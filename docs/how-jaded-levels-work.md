# How Jaded's levels work

Notes from reading the game's code and watching levels run. Everything here was checked in the game unless it says otherwise.

## Loading

Each level is a Unity scene that contains only the layout. `GameController` (`GameInitializerCW`) adds the rest when the scene starts: player, camera, interface, background, light and music. It picks the last three by the scene's name.

| In the scene | |
|---|---|
| `Grid` | The tilemaps |
| `WallGrid` | The wall behind everything |
| `SceneBounds` | The doors. `SceneBoundA` is the start, `SceneBoundB` the exit |
| `Rooms` | Camera areas (`RoomConfigureCW`) |
| `Checkpoints`, `Enemies`, `LevelObjects`, `Decals` | What they say |

## Tiles

A tile is 0.5 units and the art is 32 pixels per unit. What you see and what you touch are separate tilemaps:

| Tilemap | |
|---|---|
| `Ground` | Solid, layer 8 |
| `UnWallJumpable Ground` | Solid without wall jumps, layer 20 |
| `Semisolid Ground` | Platforms, tag `Semisolid` |
| `Death` | Spikes and pits, tag `Death` |
| `Aesthetic`, `SpikeAesthetic` | The art |

Anything with a collider on layer 8 can be stood on. Most art tiles are `RuleTile`s, which choose their own edges and corners.

## Rooms

A room's polygon is as far as the camera can go. Entering one refills health and resets its enemies. Rooms can lock until the enemies are dead or send them in waves, which the level editor doesn't use yet.

## Enemies

An enemy is an object with the tag `Enemy`, on layer 10, with `EnemyDisablerCW` for its health and its own script for the rest. It is switched off when the player is in another room. Copying one from a loaded level works. Building one from scratch might too, but nobody has tried.

## Doors

Touching a door calls `PlayerControllerCW.ExitScene`, which loads the previous or next level in `StaticDataCW.AllScenes`. The list is rebuilt whenever a level starts.

`RoomBoundaryCW.Start` gives each door a child object that does the detecting. To resize a door after that, resize the child too.

## How custom levels get in

The game can only load scenes it shipped with. So JadedCustomLevels loads a real level, empties it and builds the text file in its place, all just before `GameInitializerCW.Awake`. The game then sets itself up around the new layout.

Enemies and objects come from other real levels. Those are loaded next to the current one, switched off before anything in them runs, copied from and unloaded.

This is what went wrong along the way, and where the fix is:

| Problem | Fix |
|---|---|
| The player passes the map's bottom left corner on the first frames and sets off a door | Doors stay shut for four frames (`Spawner`) |
| The game measures the starting height on the old level's ground | Corrected once the new ground exists (`Spawner.FixStart`) |
| Spikes send the player to `spikePoint`, which starts out inside the door | Held at the start until the player has walked in (`Spawner.FixStart`) |
| Checkpoints write to the real save | The old values are put back before each save (`CustomLevel.RestoreSave`) |
| New ground takes a few frames to become solid | Time is stopped for twelve frames (`CustomLevel.Travel`) |

## Not possible yet

- More than one room, so no locked rooms or waves
- Bosses, cutscenes, dialogue and moving platforms
- Choosing music, background or light apart from the theme
- Going from one custom level to the next

Adding another enemy or object is often one line in `Pieces.cs`.
