# Making a mod

This goes from nothing installed to a working mod that makes you jump higher. You need Windows and the Steam version of Jaded. Knowing a little C# helps.

## How it works

Jaded is made in Unity, and its code is C# in one file: `Jaded_Data\Managed\Assembly-CSharp.dll`. C# files like that can be turned back into readable code, so you can look up how anything in the game works.

You don't change that file. **BepInEx** loads your mod, a DLL of your own, when the game starts. **Harmony**, which comes with BepInEx, lets your code run before or after any method in the game. Delete your DLL and the game is back to normal.

## Setup

You only do this once.

**1. BepInEx.** Download `BepInEx_win_x64_5.4.x.zip` from [its releases page](https://github.com/BepInEx/BepInEx/releases). Take version 5, not 6. In Steam, right-click Jaded, then Manage > Browse local files. Unzip it there, so that `winhttp.dll` is next to `Jaded.exe`. Start the game once and close it. There should now be a `BepInEx\LogOutput.log`.

To see the log live, open `BepInEx\config\BepInEx.cfg`, find `[Logging.Console]` and set `Enabled = true`.

**2. The .NET SDK**, which builds your code. Get version 8 from [Microsoft](https://dotnet.microsoft.com/download/dotnet/8.0), or run:

```powershell
winget install Microsoft.DotNet.SDK.8
```

**3. ILSpy**, for reading the game's code. Get it from [its releases page](https://github.com/icsharpcode/ILSpy/releases).

**4. This project.** Put it anywhere. If your Jaded isn't in `C:\Program Files (x86)\Steam`, change `JadedDir` in `mods\Directory.Build.props`.

## Your first mod

### Find the code

Open `Assembly-CSharp.dll` in ILSpy, press Ctrl+Shift+F and search for `jumpForce`. It belongs to `PlayerControllerCW`, the player. Right-click it and choose Analyze to see where it is used, and you'll find this in the `Reset` method, which runs whenever the player spawns:

```csharp
jumpForce = 16f;
```

So the plan is: after `Reset` runs, set it to something higher.

### Write it

Make a folder `mods\HighJump` with two files.

`HighJump.csproj`. The shared settings are in `Directory.Build.props`, so this is all it needs:

```xml
<Project Sdk="Microsoft.NET.Sdk" />
```

`Plugin.cs`:

```csharp
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

[BepInPlugin("yourname.highjump", "High Jump", "1.0.0")]
public class Plugin : BaseUnityPlugin
{
    internal static ConfigEntry<float> JumpForce;

    private void Awake()
    {
        JumpForce = Config.Bind("General", "JumpForce", 24f, "The game uses 16.");
        new Harmony("yourname.highjump").PatchAll();
        Logger.LogInfo("High Jump loaded");
    }
}

[HarmonyPatch(typeof(PlayerControllerCW), "Reset")]
internal static class JumpHigher
{
    private static void Postfix(PlayerControllerCW __instance)
    {
        __instance.jumpForce = Plugin.JumpForce.Value;
    }
}
```

- `BepInPlugin` is the mod's ID, name and version. The ID has to be different from every other mod's.
- `Awake` runs once, when the game starts.
- `PatchAll` switches on every class marked `HarmonyPatch`.
- `Postfix` means after. `__instance` (two underscores) is the player that `Reset` ran on.
- `Config.Bind` puts the number in `BepInEx\config\yourname.highjump.cfg`, so people can change it without code.

### Build it

Close Jaded first, because Windows won't replace a DLL that is in use. Then, from the project's folder:

```powershell
dotnet build mods\HighJump
```

That also copies the mod to `BepInEx\plugins\HighJump`. Start the game, load a save and jump. `LogOutput.log` should say `High Jump loaded`.

From here it's the same loop every time: find the code, patch it, build, try it.

## More you can do in a patch

**Stop the original.** Use `Prefix`, which runs before it, and return false:

```csharp
private static bool Prefix()
{
    return false; // the game's method doesn't run
}
```

**Change what a method returns:** `private static void Postfix(ref bool __result)`.

**Read a private field:** add a parameter with three underscores and the field's name. `int ___whichBound` gets the player's private `whichBound`. Add `ref` to change it.

**Do something every frame:** patch `PlayerControllerCW.Update`. This is also where to check keys, with `Input.GetKeyDown(KeyCode.F7)`.

`JadedTestMod` and `JadedPlatformMod` are short and cover keys, settings and patches. Read those before `JadedCustomLevels`, which is much bigger.

## Where things are in the game's code

Most of the game's own classes end in `CW`.

| Class | What it does |
|---|---|
| `PlayerControllerCW` | The player: moving, fighting, health, dying |
| `GameInitializerCW` | Sets up a level when it loads |
| `SceneManagerCW` | Changing level, pausing |
| `StaticDataCW` | The list of levels, key settings, checkpoint |
| `SaveDataCW`, `Game` | Saving, and what is in a save |
| `EnemyDisablerCW` | Health and death for every enemy |
| `BrrmiteCW`, `MoleCW`... | One per enemy |
| `UIControllerCW` | Health display, debug console |

[How Jaded's levels work](how-jaded-levels-work.md) goes further into levels.

## When it doesn't work

Look in `BepInEx\LogOutput.log` first. It's rewritten each time the game starts.

| Problem | Likely cause |
|---|---|
| Your mod isn't in the log | The DLL isn't in `BepInEx\plugins`, or `LogOutput.log` is old and BepInEx isn't starting |
| `Undefined target method` | The class or method name in `HarmonyPatch` is wrong |
| `Ambiguous match` | Two methods share that name. Add the parameter types: `[HarmonyPatch(typeof(X), "Y", new[] { typeof(bool) })]` |
| `NullReferenceException` | Something doesn't exist yet. There's no player in the menu, for example |
| The build can't copy the DLL | Jaded is still running |

Three things about Jaded that cost us time:

- `Update` in your plugin class never runs, because the game removes the object BepInEx puts plugins on. Patch a game method instead, or make your own object the way `JadedCustomLevels\Plugin.cs` does.
- Pausing sets `Time.timeScale` to 0, which also stops `WaitForSeconds`. Use `WaitForSecondsRealtime` if you need it to keep going.
- Back up your saves before testing anything that touches them. They're in `%USERPROFILE%\AppData\LocalLow\ShellSnore Games\Jaded`.

## A switch in the mod list

JadedModMenu (F11) gives a mod an on/off switch if it has a true/false setting called `Enabled`. Put it in the `General` section for one switch named "On", or in another section to name the switch after it, the way JadedSpeedrun has `TAS` and `Autosplitter`. Your mod has to check the setting itself, so read `.Value` each time rather than once at startup:

```csharp
internal static ConfigEntry<bool> Enabled;
// in Awake:
Enabled = Config.Bind("General", "Enabled", true, "Turns the mod on or off.");
// in a patch:
if (!Plugin.Enabled.Value) return;
```

Mods without one are still listed, just with no switch.

## Sharing your mod

Zip the DLL from `BepInEx\plugins\YourMod` and tell people to install BepInEx and put it in `BepInEx\plugins`.

Share your own code, not the game's. That means no `Assembly-CSharp.dll`, no decompiled code and no art files taken from the game. Anyone with Jaded can open their own copy in ILSpy.
