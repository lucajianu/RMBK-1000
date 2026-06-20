using UnityEngine;

// Projectile spat by AcidZombie. Flies straight at the target; on impact it deals a small
// direct hit and leaves an AcidPool puddle that damages the player over time. Built
// procedurally — no prefab needed.
//
// A proximity fallback in Update guards against the fast glob tunnelling through the
// player's capsule between physics steps.
namespace SurvivalHorrorDemo
{
    public class AcidGlob : MonoBehaviour
    {
        public float directDamage = 10f;
        public float speed        = 14f;
        [Tooltip("Proximity-hit radius around the player (fallback so fast globs never tunnel).")]
        public float hitRadius    = 0.4f;
        public float maxLifetime  = 5f;

        [Header("Pool left on impact")]
        public float poolDamagePerSecond = 7f;
        public float poolDuration        = 5f;
        public float poolRadius          = 1.4f;

        GameObject _player;
        bool  _spent;
        float _age;

        // Give it a direction + target. Rigidbody must already exist.
        public void Launch(Vector3 dir, GameObject player)
        {
            _player = player;
            var rb = GetComponent<Rigidbody>();
            if (rb != null) rb.linearVelocity = dir.normalized * speed;
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age >= maxLifetime) { Impact(transform.position); return; }

            // Proximity fallback: detect a near-miss on the player directly (chest height).
            if (_player != null)
            {
                float d = Vector3.Distance(transform.position, _player.transform.position + Vector3.up);
                if (d <= hitRadius + 0.5f) { HitPlayer(); Impact(transform.position); }
            }
        }

        void OnCollisionEnter(Collision c)
        {
            if (c.collider.CompareTag("Player")) HitPlayer();
            Impact(c.GetContact(0).point);
        }

        void HitPlayer()
        {
            if (_player == null) return;
            var ph = _player.GetComponent<PlayerHealth>()
                  ?? _player.GetComponentInParent<PlayerHealth>();
            ph?.TakeDamage(directDamage, transform.position, gameObject);
        }

        void Impact(Vector3 point)
        {
            if (_spent) return;
            _spent = true;
            SpawnPool(point);
            Destroy(gameObject);
        }

        void SpawnPool(Vector3 point)
        {
            // Drop the puddle to the floor beneath the impact point.
            Vector3 pos = point;
            if (Physics.Raycast(point + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 4f,
                ~0, QueryTriggerInteraction.Ignore))
                pos = hit.point + Vector3.up * 0.02f;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "AcidPool";
            go.transform.position = pos;

            var pool = go.AddComponent<AcidPool>();
            pool.Configure(poolDamagePerSecond, poolDuration, poolRadius);
        }
    }
}
