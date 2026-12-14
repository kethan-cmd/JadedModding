# Jaded modding

Mods and guides for [Jaded](https://store.steampowered.com/app/1932570/) by ShellSnore Games. Unofficial.

- **JadedCustomLevels**: a level editor inside the game, and a screen for playing and sharing maps. Press F9.
- **JadedPlatformMod**: places platforms at the mouse. A small example.
- **JadedSpeedrun**: TAS tools (slow motion, frame advance, savestates and replays that keep the game in step, unlike Cheat Engine's speedhack) and a LiveSplit autosplitter with load removal. See [Speedrun tools](docs/speedrun-tools.md).
- **JadedModMenu**: press F11 for a list of every installed mod. Mods that have an on/off setting get a switch, which takes effect straight away.
- **JadedTestMod**: debug console, noclip and high jump. Useful while testing, and another small example.

![The level editor](docs/level-editor.png)

## Install the level editor

1. Download `JadedModLoader` from [this project's releases](https://github.com/kethan-cmd/JadedModding/releases). It is [BepInEx](https://github.com/BepInEx/BepInEx) 5, set up for Jaded.
2. In Steam, right-click Jaded > Manage > Browse local files, and unzip it there. `winhttp.dll` should end up next to `Jaded.exe`.
3. Download `JadedCustomLevels` from the same page and unzip it into the same folder.
4. Start Jaded, load a save and press F9.

To update, close Jaded and unzip the new versions over the old ones. This replaces `first-level.txt` and the two examples, but not your own levels and maps.

It doesn't change any of the game's files. To remove it, delete `BepInEx\plugins\JadedCustomLevels`. Your maps are in there, so copy them out first.

## Guides

- [Making a level](docs/making-a-level.md). No coding.
- [Making a mod](docs/making-a-mod.md). Some C# helps.
- [How Jaded's levels work](docs/how-jaded-levels-work.md). Notes on the game's code.
- [Glitches and tech](docs/glitches-and-tech.md). Movement tricks mods should keep working.

## Building

The mod in the releases is built from the code here. To build it yourself, do the setup in [Making a mod](docs/making-a-mod.md), then run `dotnet build mods\JadedCustomLevels`.
