using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace JadedCustomLevels
{
    // Brings in the enemy waves, and keeps both doors shut until they are beaten if the level is locked.
    public class Fight : MonoBehaviour
    {
        private const float SpawnDelay = 0.8f; // how long the game's own waves take to appear
        private const int GroundLayer = 8;
        private static readonly Color BarrierColor = new Color(0.886f, 1f, 0.47f);

        private LevelFile level;
        private Func<char, Vector2Int, GameObject> place;
        private Action openDoors;
        private List<EnemyDisablerCW> firstWave, enemies; // enemies is the current wave
        private readonly List<EnemyDisablerCW> later = new List<EnemyDisablerCW>(); // from every wave after the first
        private Coroutine waves;
        private RoomConfigureCW room;
        private readonly List<GameObject> barriers = new List<GameObject>();
        private bool over;

        public void Begin(LevelFile level, List<GameObject> firstWave, Func<char, Vector2Int, GameObject> place, Action openDoors)
        {
            this.level = level;
            this.place = place;
            this.openDoors = openDoors;
            room = FindObjectOfType<RoomConfigureCW>();
            this.firstWave = enemies = Scripts(firstWave);
            if (!level.Locked) openDoors();
            else if (enemies.Count > 0 || level.WaveCount > 1) StartCoroutine(Lock());
            waves = StartCoroutine(Run());
        }

        private void FixedUpdate()
        {
            // The room counts its enemies in its own way, and breaks if the count goes below zero.
            if (room != null) room.enemiesActive = room.savedEnemiesActive = 100;

            // Set when the player is put back after dying or touching spikes. The game revives everyone then.
            if (PlayerControllerCW.resetting > 0 && !over) StartAgain();
        }

        private void StartAgain()
        {
            StopCoroutine(waves);
            foreach (EnemyDisablerCW enemy in later.Where(e => e != null))
            {
                foreach (GameObject part in enemy.attachedObjects.Where(o => o != null)) Destroy(part);
                Destroy(enemy.gameObject);
            }
            later.Clear();
            enemies = firstWave;
            foreach (EnemyDisablerCW enemy in firstWave.Where(e => e != null && (e.dead || e.dying))) enemy.Revive();
            waves = StartCoroutine(Run());
        }

        private static List<EnemyDisablerCW> Scripts(IEnumerable<GameObject> objects)
        {
            return objects.Select(o => o.GetComponent<EnemyDisablerCW>()).Where(e => e != null).ToList();
        }

        private IEnumerator Run()
        {
            yield return new WaitUntil(AllBeaten);
            for (int wave = 2; wave <= level.WaveCount; wave++)
            {
                if (level.Wave(wave).Count == 0) continue;
                yield return Spawn(wave);
                yield return new WaitUntil(AllBeaten);
            }

            over = true;
            foreach (EnemyDisablerCW enemy in firstWave.Concat(later).Where(e => e != null)) enemy.dontRevive = true;
            CustomLevel.Cleared = true;
            if (level.Locked) Unlock();
        }

        private IEnumerator Spawn(int wave)
        {
            enemies = new List<EnemyDisablerCW>();
            Editor.Say("Wave " + wave + " of " + level.WaveCount);
            SceneManagerCW.PlaySound("Wave Spawn");
            var effect = Resources.Load<GameObject>("Prefabs/SpawnIn");
            foreach (var enemy in level.Wave(wave))
            {
                Vector2 position = LevelBuilder.Position(Piece.Of(enemy.Value), enemy.Key);
                Destroy(Instantiate(effect, position, Quaternion.identity, transform), 2f);
            }
            yield return new WaitForSeconds(SpawnDelay);
            enemies = Scripts(level.Wave(wave).Select(enemy => place(enemy.Value, enemy.Key)).Where(o => o != null));
            later.AddRange(enemies);
        }

        private bool AllBeaten()
        {
            bool beaten = true;
            foreach (EnemyDisablerCW enemy in enemies)
            {
                if (enemy == null) continue;
                if (!enemy.dead && Lost(enemy.transform.position)) enemy.InstaDie(true);
                if (!enemy.dead) beaten = false;
            }
            return beaten;
        }

        // Fallen somewhere the player can't follow.
        private bool Lost(Vector2 position)
        {
            Vector2Int cell = Vector2Int.FloorToInt(position / LevelBuilder.Tile);
            return cell.y < -2 || (level.Inside(cell.x, cell.y) && level.At(cell.x, cell.y) == '~');
        }

        private IEnumerator Lock()
        {
            // The player walks in through the door, so wait until they are past it.
            float left = Mathf.Min(LevelBuilder.BarrierX(level, 'E'), LevelBuilder.BarrierX(level, 'X'));
            float right = Mathf.Max(LevelBuilder.BarrierX(level, 'E'), LevelBuilder.BarrierX(level, 'X'));
            var player = FindObjectOfType<PlayerControllerCW>();
            var walkingIn = Traverse.Create(player).Field<bool>("delayedWalkIn2");
            yield return new WaitForSeconds(0.5f);
            yield return new WaitUntil(() =>
            {
                float x = player.transform.position.x;
                return over || (!walkingIn.Value && x > left + 0.75f && x < right - 0.75f);
            });
            if (over) yield break;

            SceneManagerCW.PlaySound("Room Lock");
            Traverse.Create(player).Method("SpawnScreenLock").GetValue();
            barriers.Add(Barrier('E'));
            barriers.Add(Barrier('X'));
            yield return Fade(0f, 1f);
        }

        private void Unlock()
        {
            openDoors();
            if (barriers.Count == 0) return;
            SceneManagerCW.PlaySound("Room Unlock");
            room.isCleared = true; // the game plays its unlocking effect when it sees this
            foreach (GameObject barrier in barriers) barrier.GetComponent<Collider2D>().enabled = false;
            StartCoroutine(Fade(1f, 0f));
        }

        private GameObject Barrier(char door)
        {
            const float tile = LevelBuilder.Tile;
            float x = LevelBuilder.BarrierX(level, door), height = level.Height * tile;
            bool onLeft = x < level.Width * tile / 2f;

            var barrier = new GameObject("Barrier");
            barrier.transform.SetParent(transform);
            barrier.transform.position = new Vector3(x, height / 2f);
            barrier.layer = GroundLayer;
            barrier.AddComponent<BoxCollider2D>().size = new Vector2(tile, height + 20f);

            int column = Mathf.FloorToInt(x / tile), padlock = level.Find(door)[0].y + 2;
            for (int y = 0; y < level.Height; y++)
            {
                if (level.At(column, y) == '#') continue;
                var part = Instantiate(Resources.Load<GameObject>(y == padlock ? "Prefabs/Locked1" : "Prefabs/Locked0"), barrier.transform);
                part.transform.position = new Vector3(x, (y + 0.5f) * tile);
                if (y == padlock) part.GetComponent<SpriteRenderer>().flipX = onLeft;
            }
            return barrier;
        }

        private IEnumerator Fade(float from, float to)
        {
            SpriteRenderer[] parts = barriers.SelectMany(b => b.GetComponentsInChildren<SpriteRenderer>()).ToArray();
            for (float t = 0f; t <= 1f; t += Time.deltaTime / 0.3f)
            {
                SetAlpha(parts, Mathf.Lerp(from, to, t));
                yield return null;
            }
            SetAlpha(parts, to);
        }

        private static void SetAlpha(SpriteRenderer[] parts, float alpha)
        {
            foreach (SpriteRenderer part in parts) part.color = new Color(BarrierColor.r, BarrierColor.g, BarrierColor.b, alpha);
        }
    }
}
