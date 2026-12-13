using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace JadedCustomLevels
{
    // Draws a level's tiles. The game keeps what you see and what you can touch on separate tilemaps.
    public class Painter
    {
        private const int Margin = 14; // tiles that continue past each edge, so the camera never sees one

        private readonly LevelFile level;
        private readonly Decor decor;
        private readonly Dictionary<char, Sprite> pictures = new Dictionary<char, Sprite>();

        private readonly Tilemap ground, platforms, death, art, spikeArt, wall;
        private readonly Tilemap[] painted;
        private readonly TileBase solid, spikeHit, pitHit;
        private readonly TileBase groundArt, spikes, wallArt;

        public Painter(LevelFile level, Transform grid, Transform wallGrid, Decor decor)
        {
            this.level = level;
            this.decor = decor;
            Tilemap[] maps = grid.GetComponentsInChildren<Tilemap>(true);
            Tilemap[] walls = wallGrid.GetComponentsInChildren<Tilemap>(true);
            foreach (Tilemap map in maps.Concat(walls)) Library.TakeTiles(map);

            ground = Map(maps, "Ground");
            platforms = Map(maps, "Semisolid Ground");
            death = Map(maps, "Death");
            art = Map(maps, "Aesthetic");
            spikeArt = Map(maps, "SpikeAesthetic", "Spike Aesthetic");
            wall = walls[0];
            painted = new[] { ground, platforms, death, art, spikeArt };

            // These really are the names of the game's tiles.
            solid = Need("black");
            spikeHit = Need("download (15)");
            pitHit = Need("red");
            groundArt = Need(level.Theme.Ground);
            spikes = MostUsed(spikeArt) ?? Need("spike");
            wallArt = Library.Tile(level.Theme.Wall) ?? MostUsed(wall);

            foreach (Tilemap map in maps.Except(painted)) LevelBuilder.Remove(map.gameObject);
            foreach (Tilemap map in walls) map.ClearAllTiles();
        }

        // Looked up late, because they may be borrowed after the painter is made.
        private TileBase PlatformArt => Library.Tile(level.Theme.Platform);
        private static TileBase PlatformHit => Library.Tile("New Piskel (3)");
        private static TileBase WaterArt => Library.Tile("WaterBlock");

        public void PaintAll()
        {
            foreach (Tilemap map in painted) map.ClearAllTiles();
            for (int y = -Margin; y < level.Height + Margin; y++)
                for (int x = -Margin; x < level.Width + Margin; x++)
                    Paint(x, y);
            PaintWall();
            Decorate();

            var outline = spikeArt.GetComponent<TilemapOutlineCW>();
            if (outline != null) outline.boundaries = new BoundsInt(0, 0, 0, level.Width, level.Height, 1);
        }

        public void Decorate() => decor.Scatter();

        // Tiles on the edge also redraw the copies of them outside the map.
        public void Repaint(int x, int y)
        {
            int left = x == 0 ? -Margin : x;
            int right = x == level.Width - 1 ? x + Margin : x;
            int bottom = y == 0 ? -Margin : y;
            int top = y == level.Height - 1 ? y + Margin : y;
            for (int cy = bottom; cy <= top; cy++)
                for (int cx = left; cx <= right; cx++)
                    Paint(cx, cy);
        }

        private void Paint(int x, int y)
        {
            var cell = new Vector3Int(x, y, 0);
            char symbol = level.At(x, y);
            if (symbol != '#' && !level.Inside(x, y)) symbol = '.'; // only ground continues past the edge

            Set(ground, cell, symbol == '#' ? solid : null);
            Set(platforms, cell, symbol == '=' ? PlatformHit : null);
            Set(death, cell, symbol == '^' ? spikeHit : symbol == '~' ? pitHit : null);
            Set(art, cell, symbol == '#' ? groundArt : symbol == '=' ? PlatformArt : null);
            Set(spikeArt, cell, symbol == '^' ? spikes : null);
        }

        // Clearing a cell that is already empty is slow enough to notice on a big map.
        private static void Set(Tilemap map, Vector3Int cell, TileBase tile)
        {
            if (tile != null || map.HasTile(cell)) map.SetTile(cell, tile);
        }

        private void PaintWall()
        {
            wall.ClearAllTiles();
            if (!level.Wall || wallArt == null) return;
            const float tile = LevelBuilder.Tile;
            Vector3Int from = wall.WorldToCell(new Vector3(-Margin, -Margin) * tile);
            Vector3Int to = wall.WorldToCell(new Vector3(level.Width + Margin, level.Height + Margin) * tile);
            var area = new BoundsInt(from, to - from + Vector3Int.one);
            wall.SetTilesBlock(area, Enumerable.Repeat(wallArt, area.size.x * area.size.y).ToArray());
        }

        public void PaintWater(Transform grid)
        {
            List<Vector2Int> cells = level.Find('w');
            if (cells.Count == 0) return;
            // A fish or bubble takes the place of a water tile in the file. Put the water back behind it.
            foreach (Piece piece in level.PiecesUsed().Where(p => p.Kind != Kind.Tile))
                cells.AddRange(level.Find(piece.Symbol).Where(IsWet));

            GameObject water = Object.Instantiate(Library.Water, grid);
            water.name = "WaterBlock";
            water.transform.localPosition = Vector3.zero;
            var map = water.GetComponent<Tilemap>();
            foreach (Vector2Int cell in cells) map.SetTile((Vector3Int)cell, WaterArt);
            water.SetActive(true);
        }

        private bool IsWet(Vector2Int cell)
        {
            var around = new[] { cell + Vector2Int.up, cell + Vector2Int.down, cell + Vector2Int.left, cell + Vector2Int.right };
            return around.Count(c => level.At(c.x, c.y) == 'w') >= 2;
        }

        // What a single tile of this kind looks like in this theme, or null if there is nothing to see.
        public Sprite Picture(char symbol)
        {
            if (pictures.TryGetValue(symbol, out Sprite sprite)) return sprite;
            TileBase tile = symbol == '#' ? groundArt : symbol == '=' ? PlatformArt : symbol == '^' ? spikes : null;
            if (tile == null) return null;

            // Some tiles choose their picture from their neighbours, so place one far from the level and look at it.
            var away = new Vector3Int(-Margin - 5, -Margin - 5, 0);
            art.SetTile(away, tile);
            sprite = art.GetSprite(away);
            art.SetTile(away, null);
            pictures[symbol] = sprite;
            return sprite;
        }

        // Working out collisions after every brush stroke would make the editor stutter.
        public void DisableCollisions()
        {
            foreach (Collider2D collider in painted.SelectMany(m => m.GetComponents<Collider2D>())) collider.enabled = false;
        }

        private static Tilemap Map(Tilemap[] maps, params string[] names)
        {
            return maps.FirstOrDefault(m => names.Contains(m.name)) ?? throw new Exception("The level has no '" + names[0] + "' tilemap.");
        }

        private static TileBase Need(string name)
        {
            return Library.Tile(name) ?? throw new Exception("The level has no '" + name + "' tile.");
        }

        private static TileBase MostUsed(Tilemap map)
        {
            map.CompressBounds();
            return map.GetTilesBlock(map.cellBounds).Where(t => t != null)
                .GroupBy(t => t).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault();
        }
    }
}
