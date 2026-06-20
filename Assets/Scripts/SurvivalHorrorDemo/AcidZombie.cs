using UnityEngine;

// Acid-spitting zombie. A RANGED threat: it keeps its distance and lobs corrosive globs
// that leave damaging puddles where they land. It only closes in for a melee bite if you
// get right next to it. This forces the player to use cover and keep moving instead of just
// trading blows — expanding the encounter's solution space.
//
// SETUP: Builder places one in the final combat room (which has cover pillars). Uses
// EnemyBase movement + the project's noise/health systems.
namespace SurvivalHorrorDemo
{
    public class AcidZombie : EnemyBase
    {
        [Header("Acid Spit")]
        [Tooltip("Max range it will spit from.")]
        public float spitRange        = 16f;
        [Tooltip("Closer than this it stops spitting and tries to bite instead.")]
        public float spitMinRange     = 3.5f;
        public float spitCooldown     = 2.5f;
        public float globSpeed        = 14f;
        public float globDirectDamage = 10f;

        [Header("Acid Pool")]
        public float poolDamagePerSecond = 7f;
        public float poolDuration        = 5f;
        public float poolRadius          = 1.4f;

        float _spitTimer;
        bool  _inMelee;

        protected override void Awake()
        {
            base.Awake();
            killReward = 200;
            // Not too fast — it relies on range, not running you down.
            if (moveSpeed == 2.5f) moveSpeed = 2.2f;
            detectionDistance = Mathf.Max(detectionDistance, spitRange + 4f);
        }

        protected override void Tick(float distToPlayer)
        {
            _spitTimer -= Time.deltaTime;

            // Right next to the player → bite like a normal enemy.
            if (distToPlayer <= attackDistance)
            {
                StopMovement();
                if (!_inMelee) { _inMelee = true; _attackTimer = attackWindup; }
                _attackTimer -= Time.deltaTime;
                if (_attackTimer <= 0f) { _attackTimer = attackCooldown; AttackPlayer(); }
                return;
            }
            _inMelee = false;

            bool inSpitBand = distToPlayer <= spitRange && distToPlayer >= spitMinRange;
            if (inSpitBand && HasLineOfSight())
            {
                StopMovement();
                FacePlayer();
                if (_spitTimer <= 0f) { _spitTimer = spitCooldown; Spit(); }
            }
            else
            {
                // Too far, too close, or no line of sight → reposition toward the player.
                MoveToPosition(_player.transform.position);
            }
        }

        bool HasLineOfSight()
        {
            Vector3 from = transform.position + Vector3.up * 1.2f;
            Vector3 to   = _player.transform.position + Vector3.up;
            if (Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.CompareTag("Player") ||
                       hit.collider.transform.IsChildOf(_player.transform);
            return true; // clear line
        }

        void FacePlayer()
        {
            Vector3 dir = _player.transform.position - transform.position; dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(dir), 8f * Time.deltaTime);
        }

        void Spit()
        {
            Vector3 spawn = transform.position + Vector3.up * 1.2f + transform.forward * 0.6f;
            Vector3 aim   = _player.transform.position + Vector3.up; // chest height
            Vector3 dir   = (aim - spawn).normalized;

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "AcidGlob";
            go.transform.position   = spawn;
            go.transform.localScale = Vector3.one * 0.3f;
            TintAcid(go);

            var rb = go.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.mass       = 0.3f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            // Don't let the glob collide with the caster.
            var gcol  = go.GetComponent<Collider>();
            var mycol = GetComponent<Collider>();
            if (gcol != null && mycol != null) Physics.IgnoreCollision(gcol, mycol);

            var glob = go.AddComponent<AcidGlob>();
            glob.speed               = globSpeed;
            glob.directDamage        = globDirectDamage;
            glob.poolDamagePerSecond = poolDamagePerSecond;
            glob.poolDuration        = poolDuration;
            glob.poolRadius          = poolRadius;
            glob.Launch(dir, _player);

            SimpleTextUI.Instance?.ShowMessage("The zombie retches — acid!", 1.2f);
            Debug.Log($"[AcidZombie] '{name}' spat at the player.");
        }

        static void TintAcid(GameObject go)
        {
            var rend = go.GetComponent<Renderer>();
            if (rend == null) return;
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (sh == null) return;
            var m = new Material(sh);
            Color c = new Color(0.5f, 0.9f, 0.15f, 1f);
            m.color = c; m.SetColor("_BaseColor", c);
            rend.sharedMaterial = m;
        }
    }
}
