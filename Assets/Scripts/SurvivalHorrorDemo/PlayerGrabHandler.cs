using UnityEngine;

// Handles the player being caught by a blind enemy's tongue: the player is dragged toward
// the enemy and must MASH E to break free. Break free in time → the enemy is stunned. Get
// dragged into melee range → the enemy lands a bite and lets go.
//
// Drives its own OnGUI "MASH E TO BREAK FREE" prompt (no separate BreakFreeUI needed).
// INSPECTOR: attach to the Player.
namespace SurvivalHorrorDemo
{
    public class PlayerGrabHandler : MonoBehaviour
    {
        [Header("Drag")]
        [Tooltip("How fast the tongue reels you in (reduced for fairness).")]
        public float pullSpeed = 1.8f;

        [Header("Break free (0 → breakFreeRequired)")]
        public float breakFreeRequired      = 70f;  // total progress needed
        public float progressPerPress       = 20f;  // gained per E press
        public float progressDecayPerSecond = 4f;   // lost per second

        [Header("Caught bite")]
        public float grabDamageRange = 1.6f;
        public float grabDamage      = 18f;
        [Tooltip("Failsafe release so a bug can never soft-lock the player.")]
        public float maxGrabTime = 8f;

        public bool IsGrabbed { get; private set; }

        EnemyBase _grabber;
        float     _progress;
        float     _grabTime;

        SimpleFPSController _fps;
        CharacterController _cc;
        PlayerHealth        _hp;
        GUIStyle _style;
        Texture2D _barBg, _barFill;

        void Awake()
        {
            _fps = GetComponent<SimpleFPSController>() ?? GetComponentInParent<SimpleFPSController>();
            _cc  = GetComponent<CharacterController>() ?? GetComponentInParent<CharacterController>();
            _hp  = GetComponent<PlayerHealth>()        ?? GetComponentInParent<PlayerHealth>();
        }

        // Called by TongueProjectile when the rope reaches the player.
        // Returns true if a NEW grab started (false if already caught by something else).
        public bool Grab(EnemyBase grabber)
        {
            if (IsGrabbed || grabber == null) return false;
            IsGrabbed = true;
            _grabber  = grabber;
            _progress = 0f;
            _grabTime = 0f;
            if (_fps != null) _fps.enabled = false; // we drag manually while caught
            SimpleTextUI.Instance?.ShowMessage("Caught! MASH E TO BREAK FREE!", 1.5f);
            return true;
        }

        void Update()
        {
            if (!IsGrabbed) return;

            if (_grabber == null || _grabber.IsDead) { Release(true); return; }

            _grabTime += Time.deltaTime;

            // Mash E (with decay so holding doesn't count).
            if (Input.GetKeyDown(KeyCode.E)) _progress += progressPerPress;
            _progress -= progressDecayPerSecond * Time.deltaTime;
            _progress  = Mathf.Clamp(_progress, 0f, breakFreeRequired);

            // Pull toward the grabber.
            if (_cc != null && _cc.enabled)
            {
                Vector3 to = _grabber.transform.position - transform.position; to.y = 0f;
                float dist = to.magnitude;
                if (dist > grabDamageRange)
                {
                    _cc.Move((to.normalized * pullSpeed + Vector3.down * 4f) * Time.deltaTime);
                }
                else
                {
                    // Dragged into reach → take the bite, grabber "wins".
                    _hp?.Damage(grabDamage);
                    (_grabber as BlindSoundEnemy)?.OnGrabResolved(false);
                    Release(false);
                    return;
                }
            }

            if (_progress >= breakFreeRequired)
            {
                (_grabber as BlindSoundEnemy)?.OnGrabResolved(true);
                Release(true);
                return;
            }

            if (_grabTime >= maxGrabTime) // failsafe
            {
                (_grabber as BlindSoundEnemy)?.OnGrabResolved(true);
                Release(true);
            }
        }

        void Release(bool freed)
        {
            IsGrabbed = false;
            _grabber  = null;
            if (_fps != null) { _fps.enabled = true; _fps.ResetFallVelocity(); }
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible   = false;
            SimpleTextUI.Instance?.ShowMessage(freed ? "You wrench free!" : "It sank its teeth in!", 1.5f);
        }

        void OnGUI()
        {
            if (!IsGrabbed) return;
            EnsureStyle();

            float w = 420f, h = 60f;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height * 0.5f - 80f;

            GUI.Label(new Rect(x, y, w, 28f), "MASH  [E]  TO BREAK FREE", _style);

            // Progress bar
            float frac = breakFreeRequired > 0f ? Mathf.Clamp01(_progress / breakFreeRequired) : 0f;
            float by = y + 32f, bh = 18f;
            GUI.DrawTexture(new Rect(x, by, w, bh), _barBg);
            GUI.color = Color.Lerp(new Color(0.85f, 0.2f, 0.15f), new Color(0.3f, 0.9f, 0.3f), frac);
            GUI.DrawTexture(new Rect(x, by, w * frac, bh), _barFill);
            GUI.color = Color.white;
        }

        void EnsureStyle()
        {
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    fontSize  = 26,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal    = { textColor = new Color(1f, 0.85f, 0.3f) }
                };
            }
            if (_barBg   == null) _barBg   = Solid(new Color(0f, 0f, 0f, 0.7f));
            if (_barFill == null) _barFill = Solid(Color.white);
        }

        static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t;
        }
    }
}
