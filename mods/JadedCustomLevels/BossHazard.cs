using UnityEngine;

namespace JadedCustomLevels
{
    // The sawblades and tires from Troth's boss fight. The game's own script for them only works inside that room,
    // so this moves them instead. Their attack script still does the damage and the bouncing.
    public class BossHazard : MonoBehaviour
    {
        private const float Speed = 5f, Pause = 0.5f; // the same as in the boss fight
        private const float HitAgain = 0.6f; // a hit only counts on first touch, so let go this often

        private GameObject prefab, current;
        private bool tire;
        private float left, right, direction = 1f, wait, sinceLetGo;

        public void Begin(LevelFile level, Vector2Int cell, bool tire)
        {
            this.tire = tire;
            prefab = Resources.Load<GameObject>("Prefabs/TrothSaw");
            left = right = transform.position.x;
            if (tire) return;
            int from = cell.x, to = cell.x;
            while (Rolls(level, from - 1, cell.y)) from--;
            while (Rolls(level, to + 1, cell.y)) to++;
            left -= (cell.x - from) * LevelBuilder.Tile;
            right += (to - cell.x) * LevelBuilder.Tile;
        }

        // Saws run along the floor, and stop at walls and ledges.
        private static bool Rolls(LevelFile level, int x, int y)
        {
            return level.Inside(x, y) && level.At(x, y) != '#' && "#=".IndexOf(level.At(x, y - 1)) >= 0;
        }

        private void FixedUpdate()
        {
            // The game removes every attack when the player dies or touches spikes.
            if (current == null)
            {
                if (PlayerControllerCW.resetting > 0 || PlayerControllerCW.spikeResetting > 0) return;
                current = Create();
            }

            var circle = current.GetComponent<CircleCollider2D>();
            sinceLetGo += Time.fixedDeltaTime;
            circle.enabled = sinceLetGo < HitAgain;
            if (!circle.enabled) sinceLetGo = 0f;

            if (right - left > 0.1f) Roll();
        }

        private void Roll()
        {
            wait -= Time.fixedDeltaTime;
            if (wait > 0f) return;
            Vector3 position = current.transform.position;
            position.x = Mathf.Clamp(position.x + direction * Speed * Time.fixedDeltaTime, left, right);
            current.transform.position = position;
            if (position.x > left && position.x < right) return;
            direction = position.x >= right ? -1f : 1f;
            wait = Pause;
            Face();
        }

        private void Face()
        {
            current.GetComponent<SpriteRenderer>().flipX = direction < 0f;
            current.GetComponent<EnemyAttackCW>().dir = direction; // which way it knocks the player
        }

        private GameObject Create()
        {
            GameObject made = Instantiate(prefab, transform.position, Quaternion.identity, transform);
            made.GetComponent<TrothSawCW>().enabled = false;
            foreach (Transform sparks in made.transform) Destroy(sparks.gameObject);
            current = made;
            direction = 1f;
            wait = 0f;
            var attack = made.GetComponent<EnemyAttackCW>();
            if (tire)
            {
                made.GetComponent<Animator>().runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("Animator/TrothTire");
                made.AddComponent<TireBounce>();
                attack.dir = 2f; // straight up
                attack.damage = 0f;
                attack.knockbackValue = 17f;
                attack.ignoreInvincibility = true;
                attack.dontGrantInvincibility = true;
            }
            else
            {
                Face();
            }
            return made;
        }
    }

    public class TireBounce : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            GetComponent<Animator>().Play("TireBounce", 0, 0f);
            SceneManagerCW.PlaySound("Troth Tire Bounce");
        }
    }
}
