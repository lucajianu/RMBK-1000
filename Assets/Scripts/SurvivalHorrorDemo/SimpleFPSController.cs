using UnityEngine;

// First-person player controller using CharacterController + KeyCode input.
// Does NOT use the new Input System.
// INSPECTOR SETUP:
//   - Requires CharacterController component on same GameObject.
//   - Assign cameraTransform (the child Camera Transform).
//   - Tag this GameObject as "Player".
namespace SurvivalHorrorDemo
{
    [RequireComponent(typeof(CharacterController))]
    public class SimpleFPSController : MonoBehaviour
    {
        [Header("References")]
        public Transform cameraTransform;

        [Header("Movement")]
        public float walkSpeed   = 4f;
        public float sprintSpeed = 7f;
        public float crouchSpeed = 1.8f;
        public float gravity     = -18f;
        public bool  canJump     = false;
        public float jumpHeight  = 1.2f;

        [Header("Mouse Look")]
        public float mouseSensitivity = 2f;
        public float maxLookAngle     = 80f;

        [Header("Crouch")]
        public KeyCode crouchKey           = KeyCode.C;
        public float   crouchHeight        = 0.8f;   // CC height while crouching → capsule top ~0.8m
        public float   crouchCameraY       = 0.32f;  // camera local Y while crouching
        public float   crouchLerpSpeed     = 10f;    // speed of camera/CC transition

        // ── Runtime ──────────────────────────────────────────────────────

        CharacterController _cc;
        float    _xRotation;
        Vector3  _velocity;

        // Crouch state
        float   _standHeight;
        float   _standCenterY;
        float   _standCameraY;

        // Noise system reference
        PlayerNoiseEmitter _noise;
        // Stamina reference (optional — warns if missing, sprint still works)
        PlayerStamina _stamina;
        bool _warnedNoStamina;
        // Load reference (optional — heavier inventory = slower movement)
        PlayerLoad _load;

        // ── Public properties ─────────────────────────────────────────────

        public bool IsSprinting  { get; private set; }
        public bool IsCrouching  { get; private set; }
        public bool IsMoving     { get; private set; }

        // Low-ceiling tunnel handling. CrouchZone triggers refresh this short timer each
        // frame the player is inside; while it's > 0 the player is forced crouched and
        // cannot stand. The timer (rather than enter/exit flags) means leaving the tunnel
        // — including via teleport — lets the player stand again on its own.
        float _crouchZoneTimer;
        public bool InCrouchZone => _crouchZoneTimer > 0f;
        public void NotifyInCrouchZone(float holdSeconds = 0.25f) =>
            _crouchZoneTimer = Mathf.Max(_crouchZoneTimer, holdSeconds);

        // Zeroes accumulated fall velocity — call after a teleport (e.g. leaving a locker)
        // so the player doesn't inherit a downward launch.
        public void ResetFallVelocity() => _velocity = Vector3.zero;

        // Jetpack thrust: PlayerJetpack calls this each frame it's active. Sets a sustained
        // upward velocity that overrides gravity for that frame (consumed in Move()).
        float _jetpackUpVel;
        public void JetpackBoost(float upwardVelocity) => _jetpackUpVel = upwardVelocity;

        // ── Lifecycle ─────────────────────────────────────────────────────

        void Awake()
        {
            _cc      = GetComponent<CharacterController>();
            _noise   = GetComponent<PlayerNoiseEmitter>();
            _stamina = GetComponent<PlayerStamina>();
            if (_stamina == null) _stamina = GetComponentInParent<PlayerStamina>();
            _load = GetComponent<PlayerLoad>();
            if (_load == null) _load = GetComponentInParent<PlayerLoad>();

            if (cameraTransform == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null) cameraTransform = cam.transform;
                else Debug.LogWarning("[FPS] No Camera found. Assign cameraTransform in Inspector.");
            }

            // Record standing-up dimensions
            _standHeight  = _cc.height;
            _standCenterY = _cc.center.y;
            _standCameraY = cameraTransform != null ? cameraTransform.localPosition.y : 0.8f;

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible   = false;

            if (!CompareTag("Player")) gameObject.tag = "Player";
        }

        void Update()
        {
            // (Esc is owned by GameMenuManager now — it handles pause / cursor.)
            if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible   = false;
            }

            HandleCrouch();
            MouseLook();
            Move();
        }

        // ── Crouch ───────────────────────────────────────────────────────

        void HandleCrouch()
        {
            if (_crouchZoneTimer > 0f) _crouchZoneTimer -= Time.deltaTime;

            if (Input.GetKeyDown(crouchKey))
            {
                if (IsCrouching)
                {
                    // Can't stand inside a low tunnel, or under any other ceiling.
                    if (InCrouchZone)
                        SimpleTextUI.Instance?.ShowMessage("It's too low to stand up here.", 1.5f);
                    else if (CanStandUp())
                        IsCrouching = false;
                }
                else IsCrouching = true;
            }

            // A crouch zone (tunnel/vent) forces and HOLDS crouch. This is what stops the
            // stand-up-inside-a-tunnel resize that used to eject the player out of the map.
            if (InCrouchZone) IsCrouching = true;

            // Snap the COLLIDER instantly. The old code lerped it, which meant the
            // capsule top stayed above the vent ceiling for ~0.15s — blocking entry
            // even though you'd pressed crouch. Snapping makes vents enterable at once.
            float targetH  = IsCrouching ? crouchHeight         : _standHeight;
            float targetCY = IsCrouching ? crouchHeight * 0.5f  : _standCenterY;
            _cc.height = targetH;
            _cc.center = new Vector3(0f, targetCY, 0f);

            // Camera still lerps so the view drop feels smooth.
            float targetCamY = IsCrouching ? crouchCameraY : _standCameraY;
            if (cameraTransform != null)
            {
                Vector3 cp = cameraTransform.localPosition;
                cp.y = Mathf.Lerp(cp.y, targetCamY, crouchLerpSpeed * Time.deltaTime);
                cameraTransform.localPosition = cp;
            }
        }

        // True if the player can rise to full standing height without hitting a ceiling.
        bool CanStandUp()
        {
            if (InCrouchZone) return false; // inside a low tunnel — never allow standing
            float crouchTop = _cc.center.y + _cc.height * 0.5f;
            float standTop  = _standCenterY + _standHeight * 0.5f;
            float gap = standTop - crouchTop;
            if (gap <= 0f) return true;

            Vector3 origin = transform.position + Vector3.up * crouchTop;
            return !Physics.SphereCast(origin, _cc.radius * 0.9f, Vector3.up,
                out _, gap + 0.05f, ~0, QueryTriggerInteraction.Ignore);
        }

        // ── Mouse look ────────────────────────────────────────────────────

        void MouseLook()
        {
            if (cameraTransform == null) return;
            float mouseX = Input.GetAxisRaw("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxisRaw("Mouse Y") * mouseSensitivity;

            _xRotation -= mouseY;
            _xRotation  = Mathf.Clamp(_xRotation, -maxLookAngle, maxLookAngle);

            cameraTransform.localRotation = Quaternion.Euler(_xRotation, 0f, 0f);
            transform.Rotate(Vector3.up * mouseX);
        }

        // ── Movement ──────────────────────────────────────────────────────

        void Move()
        {
            bool grounded = _cc.isGrounded;
            if (grounded && _velocity.y < 0f) _velocity.y = -2f;

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");

            // Wants to sprint? (can't while crouching, must be moving forward)
            bool wantsSprint = !IsCrouching && Input.GetKey(KeyCode.LeftShift) && v > 0f;

            if (_stamina != null)
            {
                if (wantsSprint && _stamina.CanSprint())
                {
                    IsSprinting = true;
                    // Continuous drain while sprinting (no-op during stimulant boost)
                    _stamina.DrainContinuous(_stamina.sprintDrainPerSecond * Time.deltaTime);
                }
                else
                {
                    // Empty stamina → fall back to walking speed
                    IsSprinting = false;
                }
            }
            else
            {
                if (!_warnedNoStamina)
                {
                    Debug.Log("[FPS] No PlayerStamina found — sprinting is unlimited.");
                    _warnedNoStamina = true;
                }
                IsSprinting = wantsSprint; // original behaviour
            }

            float speed = IsCrouching ? crouchSpeed
                        : IsSprinting ? sprintSpeed
                        : walkSpeed;

            // Stimulant pill: slight speed boost while the effect is active
            if (_stamina != null && _stamina.IsInfiniteStaminaActive())
                speed *= _stamina.stimulantSpeedMultiplier;

            // Encumbrance: a heavy inventory slows you down.
            if (_load != null) speed *= _load.SpeedMultiplier;

            Vector3 move = transform.right * h + transform.forward * v;
            if (move.magnitude > 1f) move.Normalize();

            _cc.Move(move * speed * Time.deltaTime);

            // Jump (disabled while crouching, or while holding the motion tracker up
            // — Space is also the tracker's hold key, so we don't want to hop)
            if (canJump && !IsCrouching && grounded &&
                Input.GetKeyDown(KeyCode.Space) && !MotionDetectorUI.IsRaised)
                _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

            _velocity.y += gravity * Time.deltaTime;
            // Jetpack overrides gravity with a steady climb while it's thrusting.
            if (_jetpackUpVel > 0f) { _velocity.y = _jetpackUpVel; _jetpackUpVel = 0f; }
            _cc.Move(_velocity * Time.deltaTime);

            // Noise
            bool moving = move.magnitude > 0.1f;
            IsMoving = moving;
            _noise?.SetMoving(moving, IsSprinting, IsCrouching);
        }

        // ── Crouch HUD ───────────────────────────────────────────────────

        void OnGUI()
        {
            if (!IsCrouching) return;
            GUIStyle s = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                normal   = { textColor = new Color(0.6f, 0.9f, 1f) }
            };
            GUI.Label(new Rect(10, 32, 200f, 20f), "[CROUCHING]  C to stand", s);
        }

        // ── Collision ─────────────────────────────────────────────────────

        // When the player physically walks into a BlindSoundEnemy while crouching,
        // alert that enemy (crouching means no distance detection, so collision is the only trigger).
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!IsCrouching) return;
            BlindSoundEnemy bse = hit.gameObject.GetComponentInParent<BlindSoundEnemy>();
            if (bse != null) bse.AlertFromCollision(transform.position);
        }
    }
}
