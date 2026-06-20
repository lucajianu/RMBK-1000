using UnityEngine;

// Blind enemy ("The Listener") — hunts PURELY by sound. It never knows the player's real
// position; it only ever moves toward the MOST RECENT noise it heard. This is the key to
// its feel:
//
//   • Crouch + silence  → it can't track you. It keeps heading to the last sound, then
//                          gives up and returns to its patrol.
//   • Throw a bottle    → that becomes the most recent noise, so it walks to the BOTTLE
//                          (away from you) instead of chasing you.
//   • Sprint/glass/gun  → noise at your position, so it comes toward you.
//   • No new noise for `memoryDuration` seconds → it loses the trail and wanders home.
//
// States: IDLE/PATROL (wander) → INVESTIGATE (walk to last noise) → HUNTING (same, faster,
// after repeated noise) → TONGUE/GRAB (close-range) → STUNNED (after you break free).
//
// Contact still matters: a STANDING player brushing within closeDetectionRange, or a
// crouching player physically bumping it, is sensed as a noise at that spot.
namespace SurvivalHorrorDemo
{
    public class BlindSoundEnemy : EnemyBase, INoiseListener
    {
        enum State { Idle, Investigate, Hunting }

        [Header("Hearing / Detection")]
        [Tooltip("A STANDING (non-crouched) player this close is sensed even without noise.")]
        public float closeDetectionRange = 2.5f;

        [Header("Memory")]
        [Tooltip("Seconds with NO new noise/contact before it gives up and returns to patrol.")]
        public float memoryDuration = 5f;
        [Tooltip("How close (m) counts as 'reached' the noise spot.")]
        public float reachedNoiseRange = 1.0f;

        [Header("Hunting (faster pursuit of the trail)")]
        public float lungeSpeedMultiplier = 1.7f;
        [Tooltip("A new noise this close to the previous one...")]
        public float huntEscalateRadius = 4f;
        [Tooltip("...within this many seconds escalates Investigate → Hunting.")]
        public float huntTimeWindow = 4f;

        [Header("Tongue / Rope Attack")]
        public float tongueRange    = 8f;
        public float tongueMinRange = 2.5f;
        public float tongueCooldown = 8f;   // longer recovery between tongue attacks
        public float tongueSpeed    = 13f;

        [Header("Stun")]
        [Tooltip("Long stun after the player breaks free of the tongue → returns to patrol.")]
        public float stunDuration = 5f;
        [Tooltip("Brief recovery stun after EVERY tongue attack (hit or miss).")]
        public float postAttackStun = 1.5f;
        [Tooltip("Safety: force-clear a stuck tongue after this long if no result came back.")]
        public float tongueSafetyTimeout = 4f;

        // Runtime
        State     _state = State.Idle;
        Vector3   _lastNoisePos;
        float     _lastNoiseTime = -999f;
        float     _localAttackTimer;
        float     _baseMoveSpeed;
        bool      _inMeleeRange;

        // Tongue / grab / stun
        float     _tongueTimer;
        bool      _playerGrabbed;
        bool      _tongueActive;       // tongue is out (flying or dragging) → zombie frozen
        float     _tongueActiveTimer;  // safety timeout
        float     _stunTimer;
        bool      _stunResetsAggro;    // true = give up after stun; false = resume hunting
        Transform _tongueOrigin;

        SimpleFPSController _playerFPS;

        protected override void Awake()
        {
            base.Awake();
            killReward = 250;
            _baseMoveSpeed = moveSpeed;
            // Always run Tick — the state machine decides when to pursue. (Base otherwise
            // gates Tick behind detectionDistance, which would stop noise-investigation.)
            detectionDistance = 9999f;
        }

        protected override void OnEnable()  { base.OnEnable();  NoiseEventSystem.Register(this); }
        protected override void OnDisable() { base.OnDisable(); NoiseEventSystem.Unregister(this); }

        protected override void Start()
        {
            base.Start();
            _playerFPS = FindFirstObjectByType<SimpleFPSController>();

            var fp = new GameObject("TongueFirePoint");
            fp.transform.SetParent(transform);
            fp.transform.localPosition = new Vector3(0f, 0.3f, 0.5f);
            _tongueOrigin = fp.transform;
        }

        // It hunts by sound, not sight — so it doesn't need line of sight to "detect".
        protected override bool RequiresLineOfSightToDetect => false;

        // ── INoiseListener ──────────────────────────────────────────────────
        public Vector3 ListenerPosition => transform.position;
        public void OnNoiseHeard(NoiseEvent noise) => HearNoise(noise.position, noise.radius);

        // ── Main tick ───────────────────────────────────────────────────────
        protected override void Tick(float distToPlayer)
        {
            _tongueTimer      -= Time.deltaTime;
            _localAttackTimer -= Time.deltaTime;

            // Stunned: frozen, deaf, harmless.
            if (_stunTimer > 0f)
            {
                _stunTimer -= Time.deltaTime;
                StopMovement();
                if (_stunTimer <= 0f)
                {
                    // Break-free stun → give up. Brief recovery stun → keep hunting if still alert.
                    if (_stunResetsAggro || Time.time - _lastNoiseTime > memoryDuration) GiveUp();
                }
                return;
            }

            // Tongue is out (flying OR dragging the player) → the zombie COMMITS and stays
            // still. It does NOT advance on you mid-attack (otherwise it's unbeatable).
            if (_tongueActive || _playerGrabbed)
            {
                StopMovement();
                FacePlayer();
                _tongueActiveTimer += Time.deltaTime;
                if (_tongueActive && !_playerGrabbed && _tongueActiveTimer > tongueSafetyTimeout)
                    OnTongueResolved(false); // safety: the tongue never reported back
                return;
            }

            // A STANDING player brushing close is sensed (counts as a noise right there).
            bool playerCrouching = _playerFPS != null && _playerFPS.IsCrouching;
            if (!playerCrouching && distToPlayer <= closeDetectionRange)
                Sense(_player.transform.position, escalate: true);

            switch (_state)
            {
                case State.Idle:        Wander(); break;
                case State.Investigate:
                case State.Hunting:     TickAlerted(distToPlayer); break;
            }
        }

        // Alerted behaviour: move to the LAST NOISE (never the live player), bite on contact,
        // tongue at close range, and give up after memoryDuration of silence.
        void TickAlerted(float distToPlayer)
        {
            // Lost the trail? No new noise/contact for a while → return to patrol.
            if (Time.time - _lastNoiseTime > memoryDuration) { GiveUp(); return; }

            // Right next to the player → bite. Contact refreshes memory + last-known spot.
            if (distToPlayer <= attackDistance)
            {
                StopMovement();
                FacePlayer();
                _lastNoisePos  = _player.transform.position;
                _lastNoiseTime = Time.time;
                if (!_inMeleeRange) { _inMeleeRange = true; _localAttackTimer = attackWindup; }
                if (_localAttackTimer <= 0f) { _localAttackTimer = attackCooldown; AttackPlayer(); }
                return;
            }
            _inMeleeRange = false;

            // Tongue: a close-range reaction when the player is in the band with a clear line.
            // Firing COMMITS the zombie — it stops and holds until the tongue resolves.
            if (_state == State.Hunting && _tongueTimer <= 0f &&
                distToPlayer <= tongueRange && distToPlayer >= tongueMinRange &&
                HasLineOfSightToPlayer())
            {
                FireTongue();
                _tongueTimer = tongueCooldown;
                StopMovement();
                return;
            }

            // Walk to the most recent NOISE position — not the player.
            if (Vector3.Distance(transform.position, _lastNoisePos) > reachedNoiseRange)
                MoveToPosition(_lastNoisePos);
            else
                StopMovement(); // reached the spot; search until memory times out
        }

        // ── Noise handling ──────────────────────────────────────────────────

        // Records a noise/contact at a position and alerts (or escalates) toward it.
        void Sense(Vector3 position, bool escalate)
        {
            float now = Time.time;
            bool repeatClose = (now - _lastNoiseTime) <= huntTimeWindow &&
                               Vector3.Distance(position, _lastNoisePos) <= huntEscalateRadius;

            _lastNoisePos  = position;
            _lastNoiseTime = now;

            if (_state == State.Idle) _state = State.Investigate;
            // Repeated noise in the same area, or direct contact, ramps up to hunting.
            if ((repeatClose || escalate) && _state != State.Hunting) BeginHunting();
        }

        // Called by PlayerNoiseEmitter / bottles / glass via NoiseEventSystem.
        public void HearNoise(Vector3 position, float radius)
        {
            if (IsDead || _stunTimer > 0f || _playerGrabbed) return;
            // Only a CLOSED DOOR muffles the noise — walls don't (it hears around corners), so
            // bottles thrown into other parts of the maze still lure it.
            if (ClosedDoorBetween(transform.position + Vector3.up * 1.2f, position + Vector3.up * 0.3f)) return;
            Sense(position, escalate: false); // a single noise = investigate; repeats escalate
        }

        // Called by SimpleFPSController when a crouching player physically bumps it.
        public void AlertFromCollision(Vector3 playerPos)
        {
            if (IsDead || _stunTimer > 0f) return;
            Sense(playerPos, escalate: true);
            SimpleTextUI.Instance?.ShowMessage("It grabbed at you in the dark!", 2f);
        }

        // ── State transitions ───────────────────────────────────────────────
        void BeginHunting()
        {
            if (_state == State.Hunting) return;
            _state    = State.Hunting;
            moveSpeed = _baseMoveSpeed * lungeSpeedMultiplier;
            Debug.Log($"[BlindSoundEnemy] '{name}' is on the trail — hunting.");
            SimpleTextUI.Instance?.ShowMessage("It's coming — RUN!", 1.5f);
        }

        void GiveUp()
        {
            _state     = State.Idle;
            moveSpeed  = _baseMoveSpeed;
            _inMeleeRange = false;
            Debug.Log($"[BlindSoundEnemy] '{name}' lost the trail — returning to patrol.");
        }

        void EnterStun(float duration, bool resetsAggro)
        {
            _stunTimer        = Mathf.Max(_stunTimer, duration);
            _stunResetsAggro  = resetsAggro;
            _tongueActive     = false;
            moveSpeed         = _baseMoveSpeed;
            StopMovement();
        }

        protected override void OnPlayerHidden()
        {
            if (_playerGrabbed) return; // a grab in progress resolves itself
            if (_state != State.Idle) GiveUp();
            Wander();
        }

        // ── Tongue ──────────────────────────────────────────────────────────
        void FireTongue()
        {
            if (_tongueOrigin == null || _player == null) return;

            Vector3 from = _tongueOrigin.position;
            Vector3 to   = _player.transform.position + Vector3.up;
            Vector3 dir  = (to - from).normalized;

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "TongueTip";
            go.transform.position   = from;
            go.transform.localScale = Vector3.one * 0.22f;
            var col = go.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
            TintRed(go);

            _tongueActive      = true;   // commit — the zombie freezes until this resolves
            _tongueActiveTimer = 0f;

            var tp = go.AddComponent<TongueProjectile>();
            tp.speed = tongueSpeed;
            tp.Launch(dir, this, _player, _tongueOrigin);

            SimpleTextUI.Instance?.ShowMessage("Something lashes out of the dark!", 1f);
            Debug.Log($"[BlindSoundEnemy] '{name}' fired its tongue.");
        }

        public void OnTonguePullStart()
        {
            _playerGrabbed = true;
            StopMovement();
        }

        // Called by TongueProjectile when the tongue MISSES (wall/expiry/failed grab).
        public void OnTongueResolved(bool hitPlayer)
        {
            // Brief recovery stun after every tongue attack — stays alert afterward.
            EnterStun(postAttackStun, resetsAggro: false);
        }

        public void OnGrabResolved(bool brokeFree)
        {
            _playerGrabbed = false;
            if (brokeFree)
            {
                // Big stun + return to patrol.
                EnterStun(stunDuration, resetsAggro: true);
                _state = State.Idle;
                SimpleTextUI.Instance?.ShowMessage("The creature reels back, stunned!", 2f);
                Debug.Log($"[BlindSoundEnemy] '{name}' stunned for {stunDuration}s.");
            }
            else
            {
                // It bit you — brief recovery, but it stays alert on your last position.
                _lastNoiseTime = Time.time;
                _lastNoisePos  = _player != null ? _player.transform.position : _lastNoisePos;
                EnterStun(postAttackStun, resetsAggro: false);
            }
        }

        bool HasLineOfSightToPlayer()
        {
            if (_player == null) return false;
            Vector3 from = _tongueOrigin != null ? _tongueOrigin.position : transform.position + Vector3.up;
            Vector3 to   = _player.transform.position + Vector3.up;
            if (Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.CompareTag("Player") ||
                       hit.collider.transform.IsChildOf(_player.transform);
            return true;
        }

        void FacePlayer()
        {
            if (_player == null) return;
            Vector3 dir = _player.transform.position - transform.position; dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(dir), 8f * Time.deltaTime);
        }

        static void TintRed(GameObject go)
        {
            var rend = go.GetComponent<Renderer>();
            if (rend == null) return;
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (sh == null) return;
            var m = new Material(sh);
            Color c = new Color(0.7f, 0.18f, 0.22f, 1f);
            m.color = c; m.SetColor("_BaseColor", c);
            rend.sharedMaterial = m;
        }
    }
}
