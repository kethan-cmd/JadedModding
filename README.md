# Jaded modding

Mods and guides for [Jaded](https://store.steampowered.com/app/1932570/) by ShellSnore Games. Unofficial.

- **JadedCustomLevels**: a level editor inside the game. Press F10.
- **JadedPlatformMod**: places platforms at the mouse. A small example.
- **JadedTestMod**: debug console, noclip and high jump. Useful while testing, and another small example.

![The level editor](docs/level-editor.png)

## Install the level editor

1. Download `BepInEx_win_x64_5.4.x.zip` (version 5, not 6) from [BepInEx's releases](https://github.com/BepInEx/BepInEx/releases).
2. In Steam, right-click Jaded > Manage > Browse local files, and unzip it there. `winhttp.dll` should end up next to `Jaded.exe`.
3. Download `JadedCustomLevels` from [this project's releases](https://github.com/kethan-cmd/JadedModding/releases) and unzip it into the same folder.
4. Start Jaded, load a save and press F10.

It doesn't change any of the game's files. To remove it, delete `BepInEx\plugins\JadedCustomLevels`.

## Guides

- [Making a level](docs/making-a-level.md). No coding.
- [Making a mod](docs/making-a-mod.md). Some C# helps.
- [How Jaded's levels work](docs/how-jaded-levels-work.md). Notes on the game's code.

## Building

The mod in the releases is built from the code here. To build it yourself, do the setup in [Making a mod](docs/making-a-mod.md), then run `dotnet build mods\JadedCustomLevels`.
