using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace JadedCustomLevels
{
    // Adds everything that moves, once the new ground is solid enough to stand on.
    public class Spawner : MonoBehaviour
    {
        private LevelFile level;
        private int nextCheckpoint = 1000; // clear of the real ones, which count from 0

        public void Begin(LevelFile level, Transform doors, Vector2 start)
        {
            this.level = level;
            StartCoroutine(Spawn(doors, start));
        }

        private IEnumerator Spawn(Transform doors, Vector2 start)
        {
            for (int i = 0; i < 4; i++) yield return null;

            // By now the game has given each door a child that does the actual detecting, so open both.
            foreach (string door in new[] { "SceneBoundA", "SceneBoundB" })
                foreach (BoxCollider2D box in doors.Find(door).GetComponentsInChildren<BoxCollider2D>(true))
                    box.size = LevelBuilder.DoorSize;

            var player = FindObjectOfType<PlayerControllerCW>();
            if (player != null) StartCoroutine(FixStart(player, start));

            foreach (Piece piece in level.PiecesUsed().Where(p => p.Scene != null))
            {
                try
                {
                    Place(piece);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError("Couldn't place " + piece.Name + ": " + e);
                }
            }
        }

        private static IEnumerator FixStart(PlayerControllerCW player, Vector2 start)
        {
            // The game measured the starting height while the real level's ground was still there.
            player.transform.position = new Vector2(player.transform.position.x, start.y);
            player.GetComponent<Rigidbody2D>().velocity = Vector2.zero;

            // Spikes send the player to wherever they entered the room, which is inside the entrance door.
            // Hold it at the entrance until they have walked in.
            var walkingIn = Traverse.Create(player).Field<bool>("delayedWalkIn2");
            for (float t = 0f; t < 10f && player != null; t += Time.deltaTime)
            {
                player.spikePoint = start;
                if (t > 0.5f && !walkingIn.Value) break;
                yield return null;
            }
        }

        private void Place(Piece piece)
        {
            GameObject original = Library.Get(piece) ?? throw new Exception("It was never copied from " + piece.Scene + ".");
            List<Vector2Int> cells = level.Find(piece.Symbol);
            if (piece.Symbol == 'v')
            {
                foreach (RectInt area in Rectangles(cells)) PlaceVent(original, area);
            }
            else if (piece.Paired)
            {
                for (int i = 0; i + 1 < cells.Count; i += 2) PlacePair(piece, original, cells[i], cells[i + 1]);
            }
            else
            {
                foreach (Vector2Int cell in cells) PlaceOne(piece, original, cell);
            }
        }

        private void PlaceOne(Piece piece, GameObject original, Vector2Int cell)
        {
            GameObject copy = Instantiate(original, LevelBuilder.Position(piece, cell), original.transform.rotation, transform);
            copy.name = piece.Name + " " + cell.x + "," + cell.y;

            var enemy = copy.GetComponent<EnemyDisablerCW>();
            if (enemy != null)
            {
                // Still tied to the room it was copied from.
                enemy.attachedObjects = new GameObject[0];
                enemy.roomBox = null;
                enemy.inLockedRoom = false;
                enemy.dontRevive = false;
            }
            var checkpoint = copy.GetComponent<CheckpointCW>();
            if (checkpoint != null)
            {
                copy.tag = "Checkpoint";
                checkpoint.checkpointNum = nextCheckpoint++;
                checkpoint.manuallyHide = false;
            }
            copy.SetActive(true);
        }

        private void PlacePair(Piece piece, GameObject original, Vector2Int a, Vector2Int b)
        {
            GameObject copy = Instantiate(original, Vector3.zero, original.transform.rotation, transform);
            copy.transform.localScale = Vector3.one;
            copy.transform.GetChild(0).position = LevelBuilder.Position(piece, a);
            copy.transform.GetChild(1).position = LevelBuilder.Position(piece, b);
            copy.SetActive(true);
        }

        private void PlaceVent(GameObject original, RectInt area)
        {
            Vector2 size = (Vector2)area.size * LevelBuilder.Tile;
            Vector2 corner = (Vector2)area.position * LevelBuilder.Tile;
            GameObject copy = Instantiate(original, corner + size / 2f, original.transform.rotation, transform);
            copy.transform.localScale = Vector3.one;
            var box = copy.GetComponent<BoxCollider2D>();
            box.offset = Vector2.zero;
            box.size = size;
            copy.SetActive(true);
        }

        // Cells have to be sorted left to right, then upwards, as LevelFile.Find returns them.
        private static IEnumerable<RectInt> Rectangles(List<Vector2Int> cells)
        {
            var left = new HashSet<Vector2Int>(cells);
            foreach (Vector2Int start in cells)
            {
                if (!left.Contains(start)) continue;
                int width = 1, height = 1;
                while (left.Contains(start + new Vector2Int(0, height))) height++;
                while (Enumerable.Range(0, height).All(y => left.Contains(start + new Vector2Int(width, y)))) width++;

                var area = new RectInt(start.x, start.y, width, height);
                left.RemoveWhere(area.Contains);
                yield return area;
            }
        }
    }
}
