# Making a level

![The editor](level-editor.png)

Levels live in **maps**. A map is one file with any number of connected levels in it.

1. Start Jaded, load a save and press **F9** for the map screen.
2. Click **New map**, give it a title, pick a theme and click **Create**.
3. Choose something on the left and place it. Left mouse places, right mouse erases. Point at a picture to see what it is.
4. Press **F10** to play, and **F10** again to go back to the editor.

**Help** lists the rest of the keys. **T** is worth knowing: it plays from wherever the mouse is, so you don't have to run through the whole level to test the end.

`example-objects.txt` and `example-enemies.txt` have one of everything in them. They're in the list on the map screen. Choose one and click **Edit**.

## The map screen

![The map screen](map-screen.png)

Press **F9**, or walk left at the start of level 1. Your place in the real game is kept.

- **Play**, or **Continue** from the level you reached. Click a level in the list to start from there instead. Best times only count runs from the first level.
- **Favorite** keeps a map at the top.
- **Copy** makes a second version you can change freely.
- **Delete** moves the file to the `deleted` folder next to `maps`, so you can get it back.

The arrow keys, Enter and Esc work too, and so does a controller.

In the editor, F9 saves and opens this screen.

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
- A sawblade runs along the floor it's placed on and turns around at walls and ledges. Placed in mid-air, it stays still.
- Tires bounce the player about 9 tiles up and don't hurt.
- Turrets can't be destroyed. Each one fires every second in the direction it points.

## Waves and locked doors

Enemies you place normally are wave 1. To add more, press **>** next to **Enemies** on the left and place the enemies for wave 2, and so on up to wave 9. Each wave appears once the one before it is beaten. While you edit a later wave, the first wave's enemies are faded. Everything else in the level is shared by all the waves.

To keep the player in until they win, click **Level** and turn on **Doors locked until every enemy is beaten**. This works with or without extra waves.

Dying or touching spikes starts the fight again from wave 1, like in the real game. Enemies also die on spikes and in pits.

## Changing what the player can do

Click **Level** to turn off jumping, wall jumping, dashing, attacking or slamming for that level. Check that it can still be finished: without a dash you can't swim, ride ziplines or use dash targets. Cannons still work.

**Charged spin** is the other way round. It's an attack that was cut from the game, and it's off unless you turn it on. Hold attack for about a second and let go. It works on the ground and in the air.

**Modifiers** are optional extras that change how a move behaves. They are all off unless you turn them on.

- **Charged spin hits 4 times, not 3.** The spin in the game's code hits 4 times, and this mod normally stops it after 3. Turn this on to get all 4 back.
- **No dash cancel.** Normally you can start a dash and then let go without dashing, which gives a jump a little extra height. This turns that off.
- **No infinite dash.** Turns off the controller trick that gives your dash straight back.

Turning **Dash** off still leaves dash canceling, since it never actually dashes: the dash key slows time, and letting go does nothing more. Add **No dash cancel** to take the key away completely.

## More than one level

Click **Map** in the editor. There you can add levels, move them up and down, remove them, copy them from your other maps, and change the map's title and description.

Each exit leads to the next level in the list, and the last one ends the map. To skip around, click **Level** and change **Exit leads to**. Walking back out through a level's start returns the player to the exit they came from.

Playing from the editor with F10 only plays the level you're editing. To play the whole map, use F9.

## Single levels

Levels from before version 0.4.0 are `.txt` files with one level in them. They still work, and are under **Single levels** on the map screen. **Make into a map** puts a level into a map, along with any levels its exit leads to. The old files stay as they are.

## Sharing

On the map screen, click **Share**. This shows the map's file, which ends in `.jadedmap`. Send that to anyone who has the mod.

To add a map someone sent you, download it and click **Add maps**. That lists the maps in your Downloads folder. If you already have an older version, you can replace it or keep both.

If you change a map after sharing it, its version number goes up, so people can tell which is newer.

Each save keeps the version before it as a `.bak` file.

## Editing the file by hand

Click **Open folder** on the map screen and open the file in Notepad. The map screen reads the files again each time you open it. If there's a mistake, it says what it is.

A `.jadedmap` starts with the map's own settings, followed by its levels. Leave `id` alone, because that's how the game knows two files are versions of the same map.

```
jaded map 1
title: My map
author: Me
about: A short description
version: 1
id: 5f0c...
shared: no

--- level ---
(the first level)

--- level ---
(the second level)
```

In each level, the grid comes last, one character per tile. Above it are the settings:

```
name: My level
theme: snow          snow ice forest jungle lab ravine sand abyss ruins palace
background: open     open or wall
decorations: on      on or off
doors: open          open or locked
without: dash, slam  moves to turn off: jump, wall jump, dash, attack, slam
charged spin: on     on or off
modifiers: full spin optional extras: full spin, no dash cancel, no infinite dash
next: The cave       the level the exit leads to, or end. Leave this line out for the next level in the file
wave 2: B 40 5, P 52 8    enemies in wave 2, and their tiles counted from the bottom left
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
| | | `s` | Sawblade | | | | |
| | | `t` | Tire | | | | |
| | | `4` `6` `8` `2` | Turret facing left, right, up, down | | | | |
