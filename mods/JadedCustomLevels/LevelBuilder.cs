using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using Object = UnityEngine.Object;

namespace JadedCustomLevels
{
    // Empties a real level as it loads and builds a LevelFile in its place.
    public static class LevelBuilder
    {
        public const float Tile = 0.5f;
        public static readonly Vector2 DoorSize = new Vector2(1f, 12f);

        // Runs before anything in the scene has started, so the game sets itself up around the new layout.
        public static Painter Build(LevelFile level, Scene scene, bool editing)
        {
            Transform[] roots = Resources.FindObjectsOfTypeAll<Transform>()
                .Where(t => t.parent == null && t.gameObject.scene == scene).ToArray();
            Transform grid = Root(roots, "Grid");
            Transform walls = Root(roots, "WallGrid");
            Transform rooms = Root(roots, "Rooms");
            Transform doors = Root(roots, "SceneBounds");
            var kept = new[] { grid, walls, rooms, doors, Root(roots, "GameController") };

            Tilemap realGround = grid.GetComponentsInChildren<Tilemap>(true).FirstOrDefault(m => m.name == "Ground");
            if (realGround != null) Decor.Take(level.Theme, roots, realGround);
            foreach (Transform root in roots)
                if (!kept.Contains(root) && root.name != "EventSystem") Remove(root.gameObject);

            var painter = new Painter(level, grid, walls, new Decor(level, scene));
            painter.PaintAll();
            BuildRoom(level, rooms);

            Vector2 entrance = DoorPosition(level, 'E', 4);
            Vector2 exit = DoorPosition(level, 'X', level.Width - 5);
            PlaceDoor(level, doors.Find("SceneBoundA"), entrance);
            PlaceDoor(level, doors.Find("SceneBoundB"), exit);

            Vector2 start = StaticDataCW.SpawnAtCP == -2 ? StaticDataCW.MenuSpawnPos : entrance;
            StaticDataCW.CurrentCheckpointScene = scene.name;
            if (StaticDataCW.Dying)
            {
                start = StaticDataCW.CurrentCheckpointPos;
            }
            else
            {
                StaticDataCW.CurrentCheckpointPos = entrance;
                StaticDataCW.CurrentCheckpointID = -1;
            }

            if (!editing)
            {
                painter.PaintWater(grid);
                var enemies = new GameObject("Enemies"); // hives look this name up to add their stingers to it
                SceneManager.MoveGameObjectToScene(enemies, scene);
                enemies.AddComponent<Spawner>().Begin(level, doors, start);
            }
            return painter;
        }

        // Level 1 has a door on its left, but it was shrunk to nothing.
        public static void OpenLeftDoor(Scene scene)
        {
            Transform door = Resources.FindObjectsOfTypeAll<Transform>()
                .FirstOrDefault(t => t.name == "SceneBoundA" && t.gameObject.scene == scene);
            if (door == null) return;
            var box = door.GetComponent<BoxCollider2D>();
            box.size = new Vector2(1f, 8f);
            box.offset = new Vector2(-2f, 2f);
        }

        // The middle of a player standing on the bottom of this tile.
        public static Vector2 Stand(Vector2Int tile) => new Vector2((tile.x + 0.5f) * Tile, tile.y * Tile + 0.5f);

        public static Vector2 Position(Piece piece, Vector2Int tile)
        {
            float x = (tile.x + 0.5f) * Tile;
            if (piece.Sit == Sit.Ceiling) return new Vector2(x, (tile.y + 1) * Tile);
            if (piece.Sit == Sit.Middle) return new Vector2(x, (tile.y + 0.5f) * Tile);

            float feet = 0.5f;
            if (piece.Kind == Kind.Enemy && Library.Get(piece) != null)
            {
                var body = Library.Get(piece).GetComponent<BoxCollider2D>();
                if (body != null) feet = Mathf.Max(feet, body.size.y / 2f - body.offset.y);
            }
            return new Vector2(x, tile.y * Tile + feet);
        }

        private static Transform Root(Transform[] roots, string name)
        {
            return roots.FirstOrDefault(t => t.name == name)
                ?? roots.FirstOrDefault(t => t.name.StartsWith(name + " "))
                ?? throw new Exception("The level has no '" + name + "'.");
        }

        // The editor can open a level with a door missing, but the game can't load one.
        private static Vector2 DoorPosition(LevelFile level, char symbol, int fallback)
        {
            return Stand(level.Find(symbol).DefaultIfEmpty(new Vector2Int(fallback, level.Height / 2)).First());
        }

        // The door goes a few tiles past the symbol, towards the nearest side. The game starts the player in it and
        // walks them in. It stays shut until the Spawner opens it, because the player passes through
        // the bottom left corner of the map on the first frames.
        private static void PlaceDoor(LevelFile level, Transform door, Vector2 position)
        {
            float side = position.x > level.Width * Tile / 2f ? 1f : -1f;
            door.position = position;
            door.localScale = Vector3.one;
            var box = door.GetComponent<BoxCollider2D>();
            box.size = Vector2.zero;
            box.offset = new Vector2(side * 3f, 4f);
        }

        // While a level is locked, a barrier stands just inside each door.
        public static float BarrierX(LevelFile level, char door)
        {
            float x = Stand(level.Find(door).First()).x;
            return x + (x > level.Width * Tile / 2f ? 2f : -2f);
        }

        public static bool BetweenDoors(LevelFile level, Vector2Int cell)
        {
            float x = Stand(cell).x, one = BarrierX(level, 'E'), other = BarrierX(level, 'X');
            return x > Mathf.Min(one, other) && x < Mathf.Max(one, other);
        }

        private static void BuildRoom(LevelFile level, Transform rooms)
        {
            RoomConfigureCW[] all = rooms.GetComponentsInChildren<RoomConfigureCW>(true);
            RoomConfigureCW room = all[0];
            foreach (RoomConfigureCW other in all.Skip(1)) Remove(other.gameObject);
            foreach (RoomBoundaryCW edge in rooms.GetComponentsInChildren<RoomBoundaryCW>(true)) Remove(edge.gameObject);
            foreach (Transform child in room.transform) Remove(child.gameObject);

            float width = level.Width * Tile, height = level.Height * Tile;
            room.transform.position = Vector3.zero;
            room.transform.localScale = Vector3.one;
            var area = room.GetComponent<PolygonCollider2D>();
            area.offset = Vector2.zero;
            area.pathCount = 1;
            area.SetPath(0, new[] { new Vector2(0, 0), new Vector2(width, 0), new Vector2(width, height), new Vector2(0, height) });

            room.enemies = new GameObject[0];
            room.wavesEnemies = new GameObject[0];
            room.AssociatedRoomBounds = new GameObject[0];
            room.enemiesActive = 0;
            room.isClearable = false;
            room.spawnWaves = false;
            room.individualWaves = false;
            room.cyprusOverride = false;
        }

        internal static void Remove(GameObject unwanted)
        {
            unwanted.SetActive(false); // Destroy waits until the end of the frame, and the game would still find it
            Object.Destroy(unwanted);
        }
    }
}
