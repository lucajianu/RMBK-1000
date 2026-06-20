using UnityEngine;

// Exploding zombie. Dormant until the player carries a pistol (the moment they are
// armed, this enemy activates and starts hunting). On death it detonates: AoE
// damage scaled by distance hits both the player and nearby enemies.
//
// SETUP: Builder places this in the Security Room (past the fuse door).
//        requiresPistol = true means it sleeps if player has no gun.
namespace SurvivalHorrorDemo
{
    public class ExplodingZombie : EnemyBase
    {
        [Header("Exploding Zombie")]
        public bool  requiresPistol  = true;
        public float explosionRadius = 4.5f;
        public float explosionDamage = 70f;   // at point-blank; falls off to 0 at radius edge

        PlayerInventory _playerInv;

        protected override void Awake()
        {
            base.Awake();
            killReward = 150;
        }

        protected override void Start()
        {
            base.Start();
            if (_player != null)
                _playerInv = _player.GetComponent<PlayerInventory>()
                          ?? _player.GetComponentInParent<PlayerInventory>();
        }

        // ── Override Tick: dormant until player is armed ──────────────────

        protected override void Tick(float distToPlayer)
        {
            if (requiresPistol)
            {
                // Cache inventory reference lazily
                if (_playerInv == null && _player != null)
                    _playerInv = _player.GetComponent<PlayerInventory>()
                              ?? _player.GetComponentInParent<PlayerInventory>();

                if (_playerInv == null || !_playerInv.HasItem(ItemKind.Pistol))
                    return; // sleeping — shows no reaction
            }

            base.Tick(distToPlayer);
        }

        // ── Detonate on death BEFORE base.Die() removes the GO ────────────

        public override void Die()
        {
            if (IsDead) return;
            Detonate();
            base.Die();
        }

        // ── Explosion ─────────────────────────────────────────────────────

        void Detonate()
        {
            Debug.Log($"[ExplodingZombie] '{name}' detonated at {transform.position}");
            SimpleTextUI.Instance?.ShowMessage("BOOM!", 2.5f);

            Collider[] hits = Physics.OverlapSphere(
                transform.position, explosionRadius, ~0, QueryTriggerInteraction.Ignore);

            foreach (var c in hits)
            {
                if (c.gameObject == gameObject) continue; // don't self-damage

                float dist = Vector3.Distance(transform.position, c.transform.position);
                float t    = 1f - Mathf.Clamp01(dist / explosionRadius);
                float dmg  = explosionDamage * t;
                if (dmg < 1f) continue;

                // Nearby enemies
                EnemyBase e = c.GetComponentInParent<EnemyBase>();
                if (e != null && !e.IsDead)
                {
                    e.TakeDamage(dmg, transform.position, gameObject);
                    continue;
                }

                // Player
                if (c.CompareTag("Player"))
                {
                    var ph = c.GetComponent<PlayerHealth>()
                          ?? c.GetComponentInParent<PlayerHealth>();
                    ph?.TakeDamage(dmg, transform.position, gameObject);
                }
            }
        }
    }
}
