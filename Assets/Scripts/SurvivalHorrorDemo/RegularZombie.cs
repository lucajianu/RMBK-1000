using UnityEngine;

// Standard shambling enemy. Detects player, chases, and attacks. ALSO the only enemy that
// feeds on corpses: when hurt below a threshold, it will break off, run to a nearby corpse,
// and eat it to heal — until full, the corpse is used up, time runs out, or it's attacked.
namespace SurvivalHorrorDemo
{
    public class RegularZombie : EnemyBase
    {
        [Header("Corpse feeding")]
        public float lowHpFraction      = 0.35f; // starts looking for food below this HP fraction
        public float corpseDetectRadius = 12f;
        public float feedHealPerSecond  = 10f;
        public float feedDuration       = 4f;

        bool   _feeding;
        float  _feedTimer;
        Corpse _corpse;

        protected override void Awake()
        {
            base.Awake();
            if (moveSpeed == 2.5f) moveSpeed = 2f; // slightly slower than the rusher
        }

        protected override void Update()
        {
            if (IsDead) return;
            // Feeding overrides normal chase, but never while frozen.
            if (!IsFrozen && HandleFeeding()) return;
            base.Update();
        }

        // Returns true while busy seeking/eating a corpse.
        bool HandleFeeding()
        {
            if (_feeding)
            {
                if (_corpse == null || _corpse.Depleted || _feedTimer <= 0f || currentHealth >= maxHealth)
                { StopFeeding(); return false; }

                float d = Vector3.Distance(transform.position, _corpse.transform.position);
                if (d > attackDistance + 0.6f)
                {
                    MoveToPosition(_corpse.transform.position);
                }
                else
                {
                    StopMovement();
                    _feedTimer -= Time.deltaTime;
                    Heal(_corpse.Consume(feedHealPerSecond * Time.deltaTime));
                }
                return true;
            }

            // Only start feeding when hurt and a corpse is within reach.
            if (currentHealth >= maxHealth * lowHpFraction) return false;
            Corpse c = NearestCorpse();
            if (c == null) return false;
            _corpse = c; _feeding = true; _feedTimer = feedDuration;
            return true;
        }

        Corpse NearestCorpse()
        {
            Corpse best = null; float bestD = corpseDetectRadius;
            var all = Corpse.All;
            for (int i = 0; i < all.Count; i++)
            {
                Corpse c = all[i];
                if (c == null || c.Depleted) continue;
                float dd = Vector3.Distance(transform.position, c.transform.position);
                if (dd < bestD) { bestD = dd; best = c; }
            }
            return best;
        }

        void StopFeeding() { _feeding = false; _corpse = null; }

        // Being attacked interrupts feeding.
        public override void TakeDamage(float amount, Vector3 hitPoint, GameObject attacker)
        {
            base.TakeDamage(amount, hitPoint, attacker);
            if (_feeding) StopFeeding();
        }
    }
}
