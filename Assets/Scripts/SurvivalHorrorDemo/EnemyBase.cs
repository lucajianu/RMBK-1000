using UnityEngine;
using UnityEngine.AI;

// Base enemy class. Handles health, movement (NavMesh → CharacterController → SphereCast fallback),
// and attacking.
// INSPECTOR SETUP:
//   - Attach to a Capsule (or any primitive).
//   - Builder adds NavMeshAgent + CharacterController automatically.
//   - Tag the Player as "Player".
//   - Bake NavMesh via Window > AI > Navigation > Bake for proper wall avoidance.
namespace SurvivalHorrorDemo
{
    [RequireComponent(typeof(Collider))]
    public class EnemyBase : MonoBehaviour, IDamageable
    {
        [Header("Stats")]
        public float maxHealth         = 60f;
        public float damage            = 10f;
        public float attackDistance    = 1.6f;
        public float attackCooldown    = 1.2f;
        [Tooltip("Delay (telegraph) before the FIRST strike once the player is in range.")]
        public float attackWindup      = 0.6f;
        public float moveSpeed         = 2.5f;
        public float detectionDistance = 12f;

        [Header("Reward")]
        [Tooltip("Money paid to the player's wallet when this enemy dies.")]
        public int killReward = 100;

        [Tooltip("Starting health as a fraction of maxHealth (1 = full). Used for staged " +
                 "low-HP encounters like the corpse-feeding zombie.")]
        public float startHealthFraction = 1f;

        [Header("Wandering (when not chasing the player)")]
        public bool  canWander      = true;
        [Tooltip("Min/max seconds to wait between wander moves.")]
        public float wanderWaitMin  = 1.5f;
        public float wanderWaitMax  = 4.5f;
        [Tooltip("Chance (0-1) to actually move after a wait, instead of waiting again.")]
        public float wanderChance   = 0.6f;
        [Tooltip("How far the enemy roams from its spawn point.")]
        public float wanderRadius   = 6f;
        [Tooltip("How long a single wander move lasts (the 'y steps').")]
        public float wanderMoveTime = 1.6f;
        [Tooltip("Wander at this fraction of moveSpeed (slower than a chase).")]
        public float wanderSpeedMul = 0.5f;

        [Header("Optional Visual Root (child GameObject — swap for PSX model later)")]
        public GameObject visualRoot;

        // Runtime
        public float currentHealth { get; protected set; }
        public bool  IsDead        { get; protected set; }

        protected GameObject          _player;
        protected NavMeshAgent        _agent;
        protected CharacterController _cc;
        protected Rigidbody           _rb;
        protected float               _attackTimer;
        bool    _detected;
        bool    _inAttackRange;       // tracks range entry so we can apply attackWindup once
        Vector3 _moveVelocity; // set in Update, applied in FixedUpdate for Rigidbody
        // Stuck-escape steering state
        Vector3 _stuckRefPos;
        float   _stuckSampleTimer;
        float   _unstickTimer;
        Vector3 _unstickDir;
        // Wander state
        Vector3 _spawnPos;
        Vector3 _wanderTarget;
        float   _wanderTimer;
        bool    _wanderMoving;
        // Freeze state (freeze grenade). While frozen the enemy can't act and turns blue.
        float    _frozenTimer;
        bool     _frozen;
        Renderer _frostRend;
        Color    _frostOrigColor;
        bool     _frostCached;
        static readonly Color FrozenColor = new Color(0.55f, 0.80f, 1f);

        protected virtual void Awake()
        {
            currentHealth = maxHealth * Mathf.Clamp01(startHealthFraction);
            _stuckRefPos  = transform.position;
            _agent = GetComponent<NavMeshAgent>();
            _cc    = GetComponent<CharacterController>();
            _rb    = GetComponent<Rigidbody>();

            if (_agent != null)
            {
                _agent.speed            = moveSpeed;
                _agent.stoppingDistance = attackDistance * 0.8f;

                // Disable agent immediately if no baked NavMesh exists.
                // Must happen in Awake (before the agent's own first update),
                // otherwise it fights the Rigidbody/CharacterController for transform ownership.
                if (!NavMesh.SamplePosition(transform.position, out _, 2f, NavMesh.AllAreas))
                {
                    _agent.enabled = false;
                    // Rigidbody handles movement — make sure it's simulating
                    if (_rb != null) _rb.isKinematic = false;
                    Debug.Log($"[{name}] No NavMesh — Rigidbody/CC will handle movement.");
                }
                else
                {
                    // NavMeshAgent owns the transform; freeze Rigidbody so they don't fight
                    if (_rb != null) _rb.isKinematic = true;
                }
            }
        }

        protected virtual void FixedUpdate()
        {
            // Apply movement velocity set by MoveToPosition — only when using Rigidbody
            if (_rb != null && !_rb.isKinematic)
                _rb.linearVelocity = new Vector3(_moveVelocity.x, _rb.linearVelocity.y, _moveVelocity.z);
        }

        protected virtual void OnEnable()  => EnemyRegistry.Register(this);
        protected virtual void OnDisable() => EnemyRegistry.Unregister(this);

        protected virtual void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) _player = p;
            _spawnPos    = transform.position;
            _wanderTimer = Random.Range(wanderWaitMin, wanderWaitMax);
        }

        protected virtual void Update()
        {
            if (IsDead) return;

            // Frozen (freeze grenade) → can't move, hear, or attack until it thaws.
            if (_frozenTimer > 0f)
            {
                _frozenTimer -= Time.deltaTime;
                StopMovement();
                if (_frozenTimer <= 0f) Unfreeze();
                return;
            }

            if (_player == null) { _player = GameObject.FindWithTag("Player"); return; }

            // Player hidden in a locker → not chaseable. Drop the target and idle.
            if (PlayerHiding.PlayerIsHiding)
            {
                _detected = false;
                OnPlayerHidden();
                return;
            }

            float dist = Vector3.Distance(transform.position, _player.transform.position);

            // Sighted enemies only aggro if they actually have line of sight — a CLOSED door
            // or wall between them and the player blocks detection (an open door clears it).
            if (!_detected && dist <= detectionDistance &&
                (!RequiresLineOfSightToDetect || HasClearLineTo(_player.transform.position)))
                _detected = true;

            if (_detected) Tick(dist);
            else           Wander();   // not chasing → roam on its own
        }

        // Called each frame while the player is hidden → return to patrol/wander.
        protected virtual void OnPlayerHidden() => Wander();

        // Sighted enemies require line of sight to start chasing. The blind enemy overrides
        // this to false (it hunts by sound — see BlindSoundEnemy).
        protected virtual bool RequiresLineOfSightToDetect => true;

        // True if there's a clear line from this enemy to the point — i.e. the first thing the
        // ray hits is the player or ourselves, not a wall/closed door. Used for detection and
        // (in the blind enemy) for occluding sound.
        protected bool HasClearLineTo(Vector3 point)
        {
            Vector3 from = transform.position + Vector3.up * 1.2f;
            Vector3 to   = point + Vector3.up * 0.4f;
            if (Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.CompareTag("Player")) return true;
                Transform t = hit.collider.transform;
                if (t == transform || t.IsChildOf(transform)) return true;
                return false; // a wall or closed door is in the way
            }
            return true;
        }

        // True only if a CLOSED door sits between the two points. Walls do NOT block — sound
        // travels around them — so the blind enemy still hears bottles thrown around corners,
        // but a shut door muffles the noise. (RaycastAll so a wall in front doesn't hide a door.)
        protected bool ClosedDoorBetween(Vector3 a, Vector3 b)
        {
            Vector3 dir = b - a;
            float dist = dir.magnitude;
            if (dist < 0.01f) return false;
            var hits = Physics.RaycastAll(a, dir / dist, dist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var door = hits[i].collider.GetComponentInParent<SimpleDoor>();
                if (door != null && !door.IsOpen) return true;
            }
            return false;
        }

        protected virtual void Tick(float distToPlayer)
        {
            if (distToPlayer <= attackDistance)
            {
                StopMovement();
                // First time entering range → wind up (telegraph) before the first hit.
                if (!_inAttackRange) { _inAttackRange = true; _attackTimer = attackWindup; }
                _attackTimer -= Time.deltaTime;
                if (_attackTimer <= 0f) { _attackTimer = attackCooldown; AttackPlayer(); }
            }
            else
            {
                _inAttackRange = false;
                MoveTowardPlayer();
            }
        }

        // ── Movement ───────────────────────────────────────────────────────────

        public virtual void MoveTowardPlayer()
        {
            if (_player == null) return;
            MoveToPosition(_player.transform.position);
        }

        // RNG idle behaviour: wait a random time, then (by chance) amble to a random
        // point near spawn for a short burst, then wait again. Keeps enemies "alive" on
        // the radar and makes them drift back toward their patrol area when not chasing.
        protected void Wander()
        {
            if (!canWander) { StopMovement(); return; }

            _wanderTimer -= Time.deltaTime;

            if (_wanderMoving)
            {
                float d = Vector3.Distance(transform.position, _wanderTarget);
                if (_wanderTimer <= 0f || d < 0.6f)
                {
                    _wanderMoving = false;
                    _wanderTimer  = Random.Range(wanderWaitMin, wanderWaitMax);
                    StopMovement();
                }
                else
                {
                    // Move at reduced speed; restore after.
                    float baseSpeed = moveSpeed;
                    moveSpeed = baseSpeed * wanderSpeedMul;
                    MoveToPosition(_wanderTarget);
                    moveSpeed = baseSpeed;
                }
                return;
            }

            // Waiting…
            StopMovement();
            if (_wanderTimer > 0f) return;

            if (Random.value <= wanderChance)
            {
                Vector2 rnd = Random.insideUnitCircle * wanderRadius;
                _wanderTarget = _spawnPos + new Vector3(rnd.x, 0f, rnd.y);
                _wanderMoving = true;
                _wanderTimer  = wanderMoveTime;
            }
            else
            {
                _wanderTimer = Random.Range(wanderWaitMin, wanderWaitMax);
            }
        }

        // Unified move-to: NavMesh → Rigidbody velocity → CharacterController → SphereCast.
        protected void MoveToPosition(Vector3 target)
        {
            Vector3 dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) { _moveVelocity = Vector3.zero; return; }
            dir.Normalize();

            // ── 1. NavMesh (if baked and agent is on mesh) ───────────────
            if (_agent != null && _agent.isActiveAndEnabled)
            {
                if (_agent.isOnNavMesh)
                {
                    _agent.isStopped = false;
                    _agent.SetDestination(target);
                    _moveVelocity = Vector3.zero; // Rigidbody stays still; agent drives
                    goto Rotate;
                }
                _agent.enabled = false;
                if (_rb != null) _rb.isKinematic = false; // hand off to Rigidbody
            }

            // ── 2. Rigidbody velocity (Unity physics = walls block naturally) ──
            if (_rb != null && !_rb.isKinematic)
            {
                dir = ResolveSteering(dir);      // navigate around boxes/walls (+ stuck escape)
                _moveVelocity = dir * moveSpeed; // applied in FixedUpdate
                goto Rotate;
            }

            // ── 3. CharacterController fallback (scenes built before Rigidbody) ──
            if (_cc != null && _cc.enabled)
            {
                dir = ResolveSteering(dir);
                _moveVelocity = Vector3.zero;
                Vector3 move = dir * moveSpeed * Time.deltaTime;
                move.y -= 9.8f * Time.deltaTime;
                _cc.Move(move);
                goto Rotate;
            }

            // ── 4. Last resort: SphereCast wall-slide ────────────────────
            _moveVelocity = Vector3.zero;
            WallSlideMove(dir);

            Rotate:
            if (dir != Vector3.zero)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(dir), 8f * Time.deltaTime);
        }

        void WallSlideMove(Vector3 dir)
        {
            float step = moveSpeed * Time.deltaTime;
            Vector3 origin = transform.position + Vector3.up;

            if (Physics.SphereCast(origin, 0.3f, dir, out RaycastHit hit,
                step + 0.3f, ~0, QueryTriggerInteraction.Ignore))
            {
                // Ignore player (want to reach player, not avoid)
                bool isPlayer = _player != null &&
                    (hit.collider.gameObject == _player ||
                     hit.collider.transform.IsChildOf(_player.transform));

                if (!isPlayer)
                {
                    // Slide along the wall's normal
                    Vector3 slide = Vector3.ProjectOnPlane(dir, hit.normal);
                    slide.y = 0f;
                    if (slide.sqrMagnitude > 0.01f)
                        dir = slide.normalized;
                    else
                        return; // Fully blocked — stay put
                }
            }

            transform.position += dir * step;
            if (dir != Vector3.zero)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(dir), 8f * Time.deltaTime);
        }

        // Steering with stuck-escape. Combines wall-sliding (move ALONG a blocking
        // surface toward its edge) with a "sidestep" escape if the enemy stops making
        // progress (e.g. wedged in a corner). This is what stops zombies from grinding
        // into a wall and freezing there. Lightweight local steering, not full A*.
        const float kProbe = 1.7f;   // look-ahead distance
        const float kProbeR = 0.45f; // cast radius (wider than the capsule)

        protected Vector3 ResolveSteering(Vector3 desired)
        {
            // ── Stuck detection: sample displacement every ~0.35s while pursuing ──
            _stuckSampleTimer += Time.deltaTime;
            if (_stuckSampleTimer >= 0.35f)
            {
                float movedSqr = (transform.position - _stuckRefPos).sqrMagnitude;
                if (movedSqr < 0.0009f && _unstickTimer <= 0f) // < ~3cm moved → stuck
                {
                    Vector3 origin = transform.position + Vector3.up * 0.6f;
                    Vector3 left   = new Vector3(-desired.z, 0f, desired.x).normalized;
                    Vector3 right  = -left;
                    // Commit to whichever sidestep is clear (prefer left), for a moment.
                    _unstickDir   = !BlockedDir(origin, left, kProbe, kProbeR, out _) ? left
                                  : !BlockedDir(origin, right, kProbe, kProbeR, out _) ? right
                                  : left;
                    _unstickTimer = 0.7f;
                }
                _stuckRefPos      = transform.position;
                _stuckSampleTimer = 0f;
            }

            if (_unstickTimer > 0f)
            {
                _unstickTimer -= Time.deltaTime;
                return _unstickDir;
            }

            return SteerAround(desired);
        }

        protected Vector3 SteerAround(Vector3 desired)
        {
            Vector3 origin = transform.position + Vector3.up * 0.6f;
            if (!BlockedDir(origin, desired, kProbe, kProbeR, out RaycastHit hit))
                return desired;

            // 1) Slide along the blocking surface (toward its edge).
            Vector3 n = hit.normal; n.y = 0f;
            if (n.sqrMagnitude > 0.001f)
            {
                n.Normalize();
                Vector3 slide = Vector3.ProjectOnPlane(desired, n);
                slide.y = 0f;
                if (slide.sqrMagnitude > 0.01f)
                {
                    slide.Normalize();
                    if (!BlockedDir(origin, slide,  kProbe, kProbeR, out _)) return slide;
                    if (!BlockedDir(origin, -slide, kProbe, kProbeR, out _)) return -slide;
                }
            }

            // 2) Fan out to progressively wider angles.
            float[] angles = { 35f, -35f, 60f, -60f, 90f, -90f, 120f, -120f, 150f, -150f };
            for (int i = 0; i < angles.Length; i++)
            {
                Vector3 cand = Quaternion.AngleAxis(angles[i], Vector3.up) * desired;
                if (!BlockedDir(origin, cand, kProbe, kProbeR, out _)) return cand;
            }
            return desired; // boxed in everywhere — let physics resolve
        }

        bool BlockedDir(Vector3 origin, Vector3 dir, float dist, float radius, out RaycastHit hit)
        {
            hit = default;
            if (dir.sqrMagnitude < 0.0001f) return false;
            if (!Physics.SphereCast(origin, radius, dir.normalized, out hit, dist,
                ~0, QueryTriggerInteraction.Ignore))
                return false;

            Transform t = hit.collider.transform;
            if (t == transform || t.IsChildOf(transform)) return false;          // self
            if (_player != null && (t == _player.transform ||
                t.IsChildOf(_player.transform))) return false;                   // want to reach player
            return true;
        }

        protected void StopMovement()
        {
            _moveVelocity = Vector3.zero;
            // Reset stuck tracking so we don't false-trigger a sidestep on resume.
            _stuckSampleTimer = 0f;
            _stuckRefPos      = transform.position;
            _unstickTimer     = 0f;
            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
                _agent.isStopped = true;
            if (_rb != null && !_rb.isKinematic)
                _rb.linearVelocity = new Vector3(0f, _rb.linearVelocity.y, 0f);
        }

        // ── Freeze (freeze grenade) ────────────────────────────────────────────

        protected bool IsFrozen => _frozenTimer > 0f;

        // Freeze in place for `duration` seconds and turn light blue ("FrozenZombie").
        public virtual void Freeze(float duration)
        {
            if (IsDead) return;
            _frozenTimer = Mathf.Max(_frozenTimer, duration);
            StopMovement();
            if (!_frozen)
            {
                _frozen = true;
                CacheFrostRenderer();
                SetBodyColor(FrozenColor);
            }
        }

        void Unfreeze()
        {
            _frozen      = false;
            _frozenTimer = 0f;
            if (_frostCached) SetBodyColor(_frostOrigColor);
        }

        void CacheFrostRenderer()
        {
            if (_frostRend == null) _frostRend = GetComponentInChildren<Renderer>();
            if (_frostRend != null && !_frostCached)
            {
                _frostOrigColor = _frostRend.sharedMaterial != null ? _frostRend.sharedMaterial.color : Color.white;
                _frostCached    = true;
            }
        }

        void SetBodyColor(Color c)
        {
            if (_frostRend == null) return;
            var m = _frostRend.material; // instance (each enemy already has its own material)
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        }

        // ── Combat ─────────────────────────────────────────────────────────────

        public virtual void AttackPlayer()
        {
            PlayerHealth ph = _player.GetComponent<PlayerHealth>();
            if (ph == null) ph = _player.GetComponentInChildren<PlayerHealth>();
            ph?.TakeDamage(damage, transform.position, gameObject);
            Debug.Log($"[{gameObject.name}] Attacked player for {damage}.");
        }

        // Heal up to maxHealth (used by corpse feeding).
        public void Heal(float amount)
        {
            if (IsDead) return;
            currentHealth = Mathf.Min(maxHealth, currentHealth + Mathf.Max(0f, amount));
        }

        public virtual void TakeDamage(float amount, Vector3 hitPoint, GameObject attacker)
        {
            if (IsDead) return;
            currentHealth -= amount;
            currentHealth = Mathf.Max(0f, currentHealth);
            Debug.Log($"[{gameObject.name}] Took {amount} dmg. HP: {currentHealth}/{maxHealth}");
            if (currentHealth <= 0f) Die();
        }

        public virtual void Die()
        {
            if (IsDead) return;
            IsDead = true;
            _moveVelocity = Vector3.zero;
            EnemyRegistry.Unregister(this);
            Debug.Log($"[{gameObject.name}] Died.");
            if (_agent != null) _agent.enabled = false;
            if (_cc    != null) _cc.enabled    = false;
            if (_rb    != null) { _rb.linearVelocity = Vector3.zero; _rb.isKinematic = true; }
            Collider col = GetComponent<Collider>();
            if (col != null && !(col is CharacterController)) col.enabled = false;
            transform.rotation = Quaternion.Euler(90f, transform.eulerAngles.y, 0f);

            // Pay the kill bounty to the player's wallet.
            var wallet = FindFirstObjectByType<PlayerWallet>();
            if (wallet != null) wallet.AddMoney(killReward);

            // Leave a feedable corpse marker (regular zombies can eat it to heal).
            var corpseGO = new GameObject($"Corpse_{name}");
            corpseGO.transform.position = transform.position;
            corpseGO.AddComponent<Corpse>();

            Destroy(gameObject, 4f);
        }
    }
}
