using UnityEngine;

// A grenade fired from the grenade launcher. Arcs with gravity and detonates on impact (or
// after a fuse). Three kinds:
//   • Standard — AoE explosion: falloff damage to enemies (and the player if too close).
//   • Freeze   — freezes every enemy in radius for a few seconds (they turn light blue).
//   • Fire     — drops a FirePool that burns enemies passing through it.
//
// Built procedurally by PlayerWeapons.FireGrenade — no prefab/Inspector wiring needed.
namespace SurvivalHorrorDemo
{
    public enum GrenadeKind { Standard, Freeze, Fire }

    public class GrenadeProjectile : MonoBehaviour
    {
        public GrenadeKind kind = GrenadeKind.Standard;
        public float fuseTime = 3f; // detonate after this even if it never hits anything

        [Header("Standard blast")]
        public float blastRadius = 4f;
        public float blastDamage = 60f;

        [Header("Freeze")]
        public float freezeRadius   = 4f;
        public float freezeDuration = 5f;

        [Header("Fire")]
        public float fireRadius           = 1.8f;
        public float fireDamagePerSecond  = 10f;
        public float fireDuration         = 3f;

        bool  _spent;
        float _age;

        void Update()
        {
            _age += Time.deltaTime;
            if (_age >= fuseTime) Detonate(transform.position);
        }

        void OnCollisionEnter(Collision c) => Detonate(c.GetContact(0).point);

        void Detonate(Vector3 point)
        {
            if (_spent) return;
            _spent = true;

            switch (kind)
            {
                case GrenadeKind.Standard: Blast(point);      break;
                case GrenadeKind.Freeze:   FreezeArea(point); break;
                case GrenadeKind.Fire:     SpawnFire(point);  break;
            }

            NoiseEventSystem.Emit(point, 35f, NoiseType.MineExplosion, gameObject);
            Destroy(gameObject);
        }

        void Blast(Vector3 point)
        {
            var hits = Physics.OverlapSphere(point, blastRadius, ~0, QueryTriggerInteraction.Ignore);
            foreach (var col in hits)
            {
                float d = Vector3.Distance(point, col.transform.position);
                float t = 1f - Mathf.Clamp01(d / blastRadius);
                float dmg = blastDamage * t;
                if (dmg < 1f) continue;

                var e = col.GetComponentInParent<EnemyBase>();
                if (e != null && !e.IsDead) { e.TakeDamage(dmg, point, gameObject); continue; }

                if (col.CompareTag("Player"))
                {
                    var ph = col.GetComponent<PlayerHealth>() ?? col.GetComponentInParent<PlayerHealth>();
                    ph?.TakeDamage(dmg * 0.5f, point, gameObject); // half damage to the thrower
                }
            }
            SimpleTextUI.Instance?.ShowMessage("BOOM!", 1.5f);
        }

        void FreezeArea(Vector3 point)
        {
            var hits = Physics.OverlapSphere(point, freezeRadius, ~0, QueryTriggerInteraction.Ignore);
            int n = 0;
            foreach (var col in hits)
            {
                var e = col.GetComponentInParent<EnemyBase>();
                if (e != null && !e.IsDead) { e.Freeze(freezeDuration); n++; }
            }
            SimpleTextUI.Instance?.ShowMessage(
                n > 0 ? $"{n} enemy frozen solid!" : "A hiss of frost — nothing caught.", 2f);
        }

        void SpawnFire(Vector3 point)
        {
            Vector3 pos = point;
            if (Physics.Raycast(point + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 4f,
                ~0, QueryTriggerInteraction.Ignore))
                pos = hit.point + Vector3.up * 0.02f;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "FirePool";
            go.transform.position = pos;
            var fp = go.AddComponent<FirePool>();
            fp.Configure(fireDamagePerSecond, fireDuration, fireRadius);
            SimpleTextUI.Instance?.ShowMessage("Flames erupt!", 1.5f);
        }
    }
}
