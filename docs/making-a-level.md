# Making a level

![The editor](level-editor.png)

1. Start Jaded, load a save and press **F10**.
2. Click **New**, name the level and pick a theme.
3. Choose something on the left and place it. Left mouse places, right mouse erases. Point at a picture to see what it is.
4. Press **F10** to play, and **F10** again to go back to the editor.

**Help** lists the rest of the keys. **T** is worth knowing: it plays from wherever the mouse is, so you don't have to run through the whole level to test the end.

Outside the editor, walk left at the start of level 1 to play your level, or press **F9**. Your place in the real game is kept.

`example-objects.txt` and `example-enemies.txt` have one of everything in them. Look at them with **Open**.

## What fits

- The player is 1 tile wide and 2 tall.
- Steps of up to 4 tiles and gaps of up to 7 are comfortable without a dash.
- The start and exit go near the left and right edges, on the ground. The player walks in and out through the nearest edge.
- The smallest level is 32 x 18 tiles and the largest is 400 x 400.

## Things that aren't obvious

- You can only swim after dashing into water.
- Warp bubbles only work while swimming.
- Bubbles and zipline ends work in twos. The leftmost pairs up with the next one to its right, and so on. The editor draws a dotted line between them.
- Vents only lift you while you're gliding, so put a glider before them.
- One crumble block is already 7 tiles wide.
- Icicles don't fall by themselves. You have to dash or slam into them.

## Sharing

Every level is a text file in `Jaded\BepInEx\plugins\JadedCustomLevels\levels`. **Open**, then **Show folder**, takes you there. Send the file to someone who has the mod, and they put it in the same folder.

Each save keeps the version before it as a `.bak` file.

## Editing the file by hand

Open it in Notepad. The map is at the bottom, one character per tile. Press F9 in the game to play your changes. If there's a mistake, the game says what it is.

Above the map are the settings:

```
name: My level
theme: snow          snow ice forest jungle lab ravine sand abyss ruins palace
background: open     open or wall
decorations: on      on or off
```

(Leave out the notes on the right.)

| Tiles | | Objects | | Enemies | | | |
|---|---|---|---|---|---|---|---|
| `.` | Air | `C` | Checkpoint | `B` | Brrmite | `N` | Stinger |
| `#` | Ground | `d` | Dash target | `P` | Peakling | `R` | Proto |
| `=` | Platform | `r` | Dash crystal | `S` | Phyxnic Soldier | `W` | Phyxnic Watcher |
| `^` | Spikes | `i` | Icicle | `U` | Phyxnic Scout | `T` | Thorn Mech |
| `~` | Pit | `b` | Crumble block | `G` | Frost Guard | `Y` | Phyxnic Sentry |
| `w` | Water | `v` | Vent | `D` | Stosian Drone | `K` | Stosian Striker |
| `E` | Start | `u` | Glider | `M` | Stosian Bombardier | `F` | Boulderfish |
| `X` | Exit | `n` | Cannon | `L` | Mole | `J` | Slammerhead |
| | | `o` | Warp bubble | `H` | Stinger Hive | `A` | Sealine |
| | | `z` | Zipline end | | | | |
