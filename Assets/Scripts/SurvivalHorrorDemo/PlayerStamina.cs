using UnityEngine;

// Player stamina. Sprinting and axe attacks drain it; it regenerates after a short
// delay. A stimulant pill can grant temporary infinite stamina.
//
// Pure data + helpers — SimpleFPSController and PlayerWeapons call into this.
// Safe to be absent: those systems warn (once) and fall back to old behaviour.
//
// INSPECTOR: attach to the Player (same GameObject as PlayerInventory).
namespace SurvivalHorrorDemo
{
    public class PlayerStamina : MonoBehaviour
    {
        [Header("Stamina")]
        public float maxStamina            = 100f;
        public float currentStamina        = 100f;
        public float sprintDrainPerSecond  = 18f;
        public float staminaRegenPerSecond = 14f;
        public float regenDelayAfterUse    = 1.2f;
        public float minStaminaToSprint    = 5f;

        [Header("Stimulant (infinite stamina)")]
        public bool  infiniteStaminaActive;
        public float infiniteStaminaTimer;
        public float stimulantDuration        = 15f;
        public float stimulantSpeedMultiplier = 1.25f;
        public bool  refillStaminaOnUse       = true;

        [Header("Testing")]
        [Tooltip("Debug hotkey: use one StaminaPill from inventory if owned.")]
        public KeyCode usePillKey = KeyCode.P;

        // Runtime
        float _regenCooldown;
        PlayerInventory _inv;
        PlayerLoad      _load;   // optional — heavier load drains sprint faster

        // ── Public accessors ──────────────────────────────────────────────
        public float CurrentStamina => currentStamina;
        public float MaxStamina     => maxStamina;
        public float Normalized     => maxStamina > 0f ? currentStamina / maxStamina : 0f;

        void Awake()
        {
            _inv  = GetComponent<PlayerInventory>() ?? GetComponentInParent<PlayerInventory>();
            _load = GetComponent<PlayerLoad>()      ?? GetComponentInParent<PlayerLoad>();
            currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
        }

        void Update()
        {
            // Debug / fallback hotkey for the stimulant pill
            if (Input.GetKeyDown(usePillKey)) TryUseStaminaPill();

            if (infiniteStaminaActive)
            {
                infiniteStaminaTimer -= Time.deltaTime;
                currentStamina = maxStamina;             // stays topped up during the boost
                if (infiniteStaminaTimer <= 0f)
                {
                    infiniteStaminaActive = false;
                    Debug.Log("[Stamina] Stimulant wore off.");
                    SimpleTextUI.Instance?.ShowMessage("The stimulant effect wears off.", 2.5f);
                }
                return;
            }

            // Regenerate once the post-use delay has elapsed
            if (_regenCooldown > 0f) _regenCooldown -= Time.deltaTime;
            else RegenerateStamina();
        }

        // ── Queries ───────────────────────────────────────────────────────

        // Enough left to START/continue sprinting?
        public bool CanSprint() => infiniteStaminaActive || currentStamina > minStaminaToSprint;

        public bool CanUseStamina(float amount)
        {
            if (infiniteStaminaActive) return true;
            return currentStamina >= amount;
        }

        public bool IsInfiniteStaminaActive() => infiniteStaminaActive;

        // ── Consumption ───────────────────────────────────────────────────

        // Discrete cost (axe swing). Returns false if too low (and spends nothing).
        public bool UseStamina(float amount)
        {
            if (infiniteStaminaActive) return true;
            if (currentStamina < amount) return false;
            currentStamina = Mathf.Max(0f, currentStamina - amount);
            _regenCooldown = regenDelayAfterUse;
            return true;
        }

        // Continuous cost (sprinting). Pass the per-frame amount. Returns true while
        // stamina remains. Spends what it can even if it hits zero.
        public bool DrainContinuous(float amountThisFrame)
        {
            if (infiniteStaminaActive) return true;
            if (currentStamina <= 0f) return false;
            // Encumbrance makes sprinting cost more.
            if (_load != null) amountThisFrame *= _load.StaminaDrainMultiplier;
            currentStamina = Mathf.Max(0f, currentStamina - amountThisFrame);
            _regenCooldown = regenDelayAfterUse;
            return currentStamina > 0f;
        }

        // Per-frame regen (also callable manually). Honours delta time.
        public void RegenerateStamina()
        {
            if (currentStamina >= maxStamina) return;
            currentStamina = Mathf.Min(maxStamina,
                currentStamina + staminaRegenPerSecond * Time.deltaTime);
        }

        // ── Stimulant ─────────────────────────────────────────────────────

        public void SetTemporaryInfiniteStamina(float duration)
        {
            infiniteStaminaActive = true;
            // extend, never shorten, if used again mid-effect
            infiniteStaminaTimer = Mathf.Max(infiniteStaminaTimer, duration);
        }

        // Consume one StaminaPill from inventory and start the effect.
        public bool TryUseStaminaPill()
        {
            if (_inv == null) _inv = GetComponent<PlayerInventory>() ?? GetComponentInParent<PlayerInventory>();
            if (_inv == null || !_inv.HasItem(ItemKind.StaminaPill))
            {
                SimpleTextUI.Instance?.ShowMessage("No stimulant pills.", 2f);
                return false;
            }

            _inv.ConsumeItem(ItemKind.StaminaPill, 1);
            if (refillStaminaOnUse) currentStamina = maxStamina;
            SetTemporaryInfiniteStamina(stimulantDuration);
            Debug.Log("[Stamina] Stimulant pill used.");
            SimpleTextUI.Instance?.ShowMessage(
                "You used a stimulant pill. Your body feels dangerously awake.", 3f);
            return true;
        }
    }
}
