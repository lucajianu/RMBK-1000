using UnityEngine;

// Fast enemy that explodes when close enough, dealing AoE damage and destroying itself.
// INSPECTOR SETUP:
//   - explosionDamage: base AoE damage (default 40)
//   - explosionRadius: how close triggers explosion (default 2)
//   - moveSpeed: ~4.5 (faster than zombie)
//   - Use a red-tinted Capsule to distinguish visually.
namespace SurvivalHorrorDemo
{
    public class ExplodingRusher : EnemyBase
    {
        [Header("Explosion")]
        public float explosionDamage = 40f;
        public float explosionRadius = 2f;

        bool _exploded = false;

        protected override void Awake()
        {
            base.Awake();
            killReward = 150;
            if (moveSpeed == 2.5f) moveSpeed = 4.5f;
            if (attackDistance == 1.6f) attackDistance = explosionRadius;
        }

        protected override void Tick(float distToPlayer)
        {
            if (_exploded) return;

            if (distToPlayer <= explosionRadius)
                Explode();
            else
                MoveTowardPlayer();
        }

        void Explode()
        {
            if (_exploded) return;
            _exploded = true;
            IsDead = true;

            Debug.Log($"[ExplodingRusher] BOOM at {transform.position}");
            SimpleTextUI.Instance?.ShowMessage("BOOM!", 2f);

            // AoE blast: damages the player AND nearby enemies (other zombies), falling off
            // with distance. So a rusher detonating in a crowd takes others with it.
            float blast = explosionRadius * 1.5f;
            var hits = Physics.OverlapSphere(transform.position, blast, ~0, QueryTriggerInteraction.Ignore);
            foreach (var c in hits)
            {
                if (c.gameObject == gameObject) continue; // don't hit self
                float t   = 1f - Mathf.Clamp01(Vector3.Distance(transform.position, c.transform.position) / blast);
                float dmg = explosionDamage * t;
                if (dmg < 1f) continue;

                EnemyBase e = c.GetComponentInParent<EnemyBase>();
                if (e != null && !e.IsDead) { e.TakeDamage(dmg, transform.position, gameObject); continue; }

                if (c.CompareTag("Player"))
                {
                    var ph = c.GetComponent<PlayerHealth>() ?? c.GetComponentInParent<PlayerHealth>();
                    ph?.TakeDamage(dmg, transform.position, gameObject);
                }
            }

            EnemyRegistry.Unregister(this);
            Destroy(gameObject);
        }

        // If shot before exploding, it still dies but without the explosion
        public override void Die()
        {
            if (_exploded) return;
            _exploded = true;
            base.Die();
        }
    }
}
