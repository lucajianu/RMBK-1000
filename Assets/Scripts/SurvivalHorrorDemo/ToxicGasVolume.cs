using UnityEngine;

// Trigger zone. Damages BOTH player (if unmasked) and enemies over time.
// Can be disabled and re-enabled by GasValveManager for the "lure enemy into gas" mechanic.
//
// Enemy detection uses Physics.OverlapBox (polled every second) rather than OnTriggerEnter,
// because enemies without a Rigidbody component never fire trigger events.
//
// INSPECTOR SETUP:
//   - Set collider to Is Trigger = true.
//   - damagePerSecond: HP lost per second for player without mask; enemies take 2× this
//   - warningInterval: how often the warning message repeats
//   - gasVisuals: optional child GameObjects hidden when gas is cleared
namespace SurvivalHorrorDemo
{
    public class ToxicGasVolume : MonoBehaviour
    {
        [Header("Damage")]
        public float damagePerSecond = 8f;
        public float warningInterval = 3f;

        [Header("Optional Visuals (toggled by GasValveManager)")]
        public GameObject[] gasVisuals;

        // Player — detected via OnTrigger (CharacterController acts as Rigidbody)
        bool            _playerInside;
        PlayerHealth    _playerHealth;
        PlayerEquipment _playerEquipment;
        float           _warnTimer;
        float           _dmgAccum;

        // Enemy — polled with OverlapBox (no Rigidbody required)
        float     _enemyDmgTimer;
        Collider  _col;

        // Reusable overlap buffer (avoids per-frame GC when scanning)
        readonly Collider[] _overlapBuf = new Collider[32];

        void Awake() => _col = GetComponent<Collider>();

        // ── Player trigger (works because CharacterController acts as Rigidbody) ──

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            _playerInside    = true;
            _playerHealth    = other.GetComponentInParent<PlayerHealth>()
                            ?? other.GetComponent<PlayerHealth>();
            _playerEquipment = other.GetComponentInParent<PlayerEquipment>()
                            ?? other.GetComponent<PlayerEquipment>();
            _warnTimer = 0f;
        }

        void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player")) _playerInside = false;
        }

        // ── Update ────────────────────────────────────────────────────────────

        void Update()
        {
            DamagePlayer();
            DamageEnemies();
        }

        void DamagePlayer()
        {
            if (!_playerInside || _playerHealth == null) return;
            bool masked = _playerEquipment != null && _playerEquipment.GasMaskEquipped;
            if (masked) return;

            _dmgAccum += damagePerSecond * Time.deltaTime;
            if (_dmgAccum >= 1f)
            {
                float dmg = Mathf.Floor(_dmgAccum);
                _dmgAccum -= dmg;
                _playerHealth.Damage(dmg);
            }

            _warnTimer -= Time.deltaTime;
            if (_warnTimer <= 0f)
            {
                _warnTimer = warningInterval;
                SimpleTextUI.Instance?.ShowMessage("Toxic gas! Equip your gas mask! [G]", 2.5f);
            }
        }

        // Polls every second with OverlapBox — works on any collider type (no Rigidbody needed)
        void DamageEnemies()
        {
            _enemyDmgTimer -= Time.deltaTime;
            if (_enemyDmgTimer > 0f) return;
            _enemyDmgTimer = 1f;

            if (_col == null) return;
            Bounds b = _col.bounds;

            int count = Physics.OverlapBoxNonAlloc(
                b.center, b.extents, _overlapBuf,
                transform.rotation, ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                EnemyBase e = _overlapBuf[i].GetComponentInParent<EnemyBase>();
                if (e == null || e.IsDead) continue;

                float dmg = damagePerSecond * 2f; // enemies have no mask
                e.TakeDamage(dmg, e.transform.position, gameObject);
                Debug.Log($"[ToxicGas] '{e.name}' breathing gas: -{dmg} HP");
            }
        }

        // ── Called by GasValveManager ─────────────────────────────────────────

        public void DisableGas()
        {
            _playerInside  = false;
            _enemyDmgTimer = 0f;
            SetVisualsActive(false);
            if (_col != null) _col.enabled = false;
            enabled = false;
        }

        public void EnableGas()
        {
            _enemyDmgTimer = 0f;
            SetVisualsActive(true);
            if (_col != null) _col.enabled = true;
            enabled = true;
        }

        void SetVisualsActive(bool on)
        {
            if (gasVisuals == null) return;
            foreach (var v in gasVisuals)
                if (v != null) v.SetActive(on);
        }
    }
}
