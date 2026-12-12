using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace JadedCustomLevels
{
    // Puts a theme's own plants and rocks along the ground.
    public class Decor
    {
        private class Item
        {
            public SpriteRenderer Look;
            public Vector3 Scale;
            public float Sink; // how far it reaches into the ground
        }

        private const int Chance = 30; // percent of ground tiles that try to start a decoration

        private static readonly Dictionary<string, List<Item>> known = new Dictionary<string, List<Item>>();

        private readonly LevelFile level;
        private readonly GameObject holder = new GameObject("Decorations");

        public Decor(LevelFile level, Scene scene)
        {
            this.level = level;
            SceneManager.MoveGameObjectToScene(holder, scene);
        }

        // Has to run before the real level is emptied.
        public static void Take(Theme theme, IEnumerable<Transform> roots, Tilemap ground)
        {
            if (known.ContainsKey(theme.Id)) return;
            var items = new List<Item>();
            var decals = roots.Where(t => t.name.StartsWith("Decal")).SelectMany(t => t.GetComponentsInChildren<SpriteRenderer>());
            foreach (SpriteRenderer decal in decals)
            {
                if (!Suitable(decal) || items.Any(i => i.Look.sprite == decal.sprite)) continue;
                if (!FindSink(decal, ground, out float sink)) continue;
                items.Add(new Item { Look = Keep(decal), Scale = decal.transform.lossyScale, Sink = Mathf.Max(0f, sink) });
            }
            known[theme.Id] = items;
        }

        // Skips flat, huge, see-through and rotated decals, which look wrong anywhere but their own spot.
        private static bool Suitable(SpriteRenderer decal)
        {
            if (decal.sprite == null || !decal.enabled || decal.color.a < 0.9f) return false;
            if (decal.transform.rotation != Quaternion.identity || decal.transform.lossyScale.y < 0f) return false;
            Vector3 size = decal.bounds.size;
            return size.x >= 0.3f && size.x <= 4f && size.y >= 0.2f && size.y <= 4.5f;
        }

        // Only decals that stand on the ground are used: somewhere near the bottom there must be ground with air above it.
        private static bool FindSink(SpriteRenderer decal, Tilemap ground, out float sink)
        {
            float x = decal.transform.position.x;
            for (sink = -0.1f; sink <= 0.45f; sink += 0.05f)
            {
                float surface = decal.bounds.min.y + sink;
                bool groundBelow = ground.HasTile(ground.WorldToCell(new Vector3(x, surface - 0.02f)));
                bool airAbove = !ground.HasTile(ground.WorldToCell(new Vector3(x, surface + 0.1f)));
                if (groundBelow && airAbove) return true;
            }
            return false;
        }

        private static SpriteRenderer Keep(SpriteRenderer decal)
        {
            var copy = new GameObject("Decoration");
            copy.SetActive(false);
            Object.DontDestroyOnLoad(copy);
            var look = copy.AddComponent<SpriteRenderer>();
            look.sprite = decal.sprite;
            look.sharedMaterial = decal.sharedMaterial;
            look.color = decal.color;
            look.sortingLayerID = decal.sortingLayerID;
            look.sortingOrder = decal.sortingOrder;
            return look;
        }

        public void Scatter()
        {
            foreach (Transform old in holder.transform) Object.Destroy(old.gameObject);
            if (!level.Decorated || !known.TryGetValue(level.Theme.Id, out List<Item> items) || items.Count == 0) return;

            for (int y = 0; y < level.Height - 2; y++)
            {
                for (int x = 0; x < level.Width; x++)
                {
                    int roll = Hash(x, y);
                    if (roll % 100 >= Chance) continue;

                    Item item = items[roll / 100 % items.Count];
                    float width = item.Look.sprite.bounds.size.x * Mathf.Abs(item.Scale.x);
                    int tiles = Mathf.Max(1, Mathf.CeilToInt(width / LevelBuilder.Tile - 0.3f));
                    if (!Enumerable.Range(x, tiles).All(i => IsOpenGround(i, y))) continue;

                    Place(item, (x + tiles / 2f) * LevelBuilder.Tile, (y + 1) * LevelBuilder.Tile, roll % 2 == 0);
                    x += tiles;
                }
            }
        }

        private void Place(Item item, float x, float surface, bool flip)
        {
            GameObject copy = Object.Instantiate(item.Look.gameObject, holder.transform);
            copy.GetComponent<SpriteRenderer>().flipX = flip;
            copy.transform.localScale = item.Scale;
            Bounds sprite = item.Look.sprite.bounds;
            float middle = sprite.center.x * item.Scale.x * (flip ? -1f : 1f);
            copy.transform.position = new Vector3(x - middle, surface - item.Sink - sprite.min.y * item.Scale.y);
            copy.SetActive(true);
        }

        private bool IsOpenGround(int x, int y)
        {
            const string blocking = "#^~=w";
            return level.Inside(x, y) && level.At(x, y) == '#'
                && blocking.IndexOf(level.At(x, y + 1)) < 0
                && blocking.IndexOf(level.At(x, y + 2)) < 0;
        }

        // Not random, so a tree doesn't move every time you edit something nearby.
        private static int Hash(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return (int)((h ^ (h >> 16)) & 0x7fffffff);
        }
    }
}
