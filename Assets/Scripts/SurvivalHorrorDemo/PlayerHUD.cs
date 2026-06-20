using UnityEngine;
using UnityEngine.UI; // legacy uGUI (built-in module, no TextMeshPro)

// Survival HUD: health, stamina, current weapon + ammo, selected item, detector
// status, and a HIDDEN indicator. Works two ways:
//   • Canvas mode — assign the Slider/Text fields and they get driven each frame.
//   • OnGUI fallback — if nothing is assigned, a placeholder HUD is drawn directly.
//
// References auto-resolve from the Player. Anything missing simply isn't shown.
// INSPECTOR: attach to the Player. Optionally wire the UI fields.
namespace SurvivalHorrorDemo
{
    public class PlayerHUD : MonoBehaviour
    {
        [Header("Canvas UI (optional — leave empty for OnGUI fallback)")]
        public Slider healthSlider;
        public Slider staminaSlider;
        public Text   healthText;
        public Text   weaponText;
        public Text   ammoText;
        public Text   statusText;

        [Header("Source components (auto-found if empty)")]
        public PlayerHealth     health;
        public PlayerStamina    stamina;
        public PlayerWeapons    weapons;
        public PlayerInventory  inventory;
        public PlayerEquipment  equipment;
        public PlayerHiding     hiding;
        public PlayerLoad       load;
        public PlayerJetpack    jetpack;
        public PlayerUpgradeSystem upgrades;
        public PlayerWallet     wallet;

        bool _uiAssigned;

        // OnGUI textures
        Texture2D _bgTex, _hpTex, _staTex;
        GUIStyle  _label, _ammoLabel;

        void Start()
        {
            if (health    == null) health    = Find<PlayerHealth>();
            if (stamina   == null) stamina   = Find<PlayerStamina>();
            if (weapons   == null) weapons   = Find<PlayerWeapons>();
            if (inventory == null) inventory = Find<PlayerInventory>();
            if (equipment == null) equipment = Find<PlayerEquipment>();
            if (hiding    == null) hiding    = Find<PlayerHiding>();
            if (load      == null) load      = Find<PlayerLoad>();
            if (jetpack   == null) jetpack   = Find<PlayerJetpack>();
            if (upgrades  == null) upgrades  = Find<PlayerUpgradeSystem>();
            if (wallet    == null) wallet    = Find<PlayerWallet>();

            // Take over from the legacy per-component HUDs so nothing is drawn twice.
            if (health  != null) health.showLegacyHud  = false;
            if (weapons != null) weapons.showLegacyHud = false;

            _uiAssigned = healthSlider != null || staminaSlider != null ||
                          weaponText  != null || statusText    != null;

            if (healthSlider  != null && health  != null) healthSlider.maxValue  = health.maxHealth;
            if (staminaSlider != null && stamina != null) staminaSlider.maxValue = stamina.MaxStamina;
        }

        T Find<T>() where T : Component =>
            GetComponent<T>() ?? GetComponentInParent<T>() ?? FindFirstObjectByType<T>();

        void Update()
        {
            if (!_uiAssigned) return; // OnGUI path handles drawing

            if (healthSlider != null && health != null)
            {
                healthSlider.maxValue = health.maxHealth;
                healthSlider.value    = health.currentHealth;
            }
            if (healthText != null && health != null)
                healthText.text = $"HP: {health.currentHealth:0} / {health.maxHealth:0}";

            if (staminaSlider != null && stamina != null)
            {
                staminaSlider.maxValue = stamina.MaxStamina;
                staminaSlider.value    = stamina.CurrentStamina;
            }

            if (weaponText != null)
                weaponText.text = "WEAPON: " + (weapons != null ? weapons.GetWeaponDisplayName() : "None");

            if (ammoText != null)
                ammoText.text = "AMMO: " + AmmoString();

            if (statusText != null)
                statusText.text = StatusString();
        }

        // ── Shared helpers ──────────────────────────────────────────────────

        string AmmoString()
        {
            if (weapons == null) return "--";
            return weapons.GetAmmoHudString(); // pistol shows "mag / reserve"
        }

        string StatusString()
        {
            if (hiding != null && hiding.IsHiding) return "HIDDEN";

            // Selected inventory item (if any)
            if (inventory != null && inventory.HasSelectedItem())
                return "ITEM: " + inventory.GetSelectedItemName();

            // Detector status
            if (equipment != null && equipment.RadioDetectorOn)
                return "DETECTOR: ON";

            return "";
        }

        [Header("OnGUI fallback size")]
        [Tooltip("Overall scale of the placeholder HUD. 1 = old size; higher = bigger.")]
        public float hudScale = 1.7f;

        // ── OnGUI fallback ──────────────────────────────────────────────────

        void OnGUI()
        {
            if (_uiAssigned) return;
            EnsureGui();

            float s   = Mathf.Max(0.5f, hudScale);
            _label.fontSize    = Mathf.RoundToInt(15f * s);
            _ammoLabel.fontSize = Mathf.RoundToInt(19f * s);

            float pad = 9f * s;
            float w   = 250f * s;
            float lh  = 22f * s;   // text line height
            float bh  = 14f * s;   // bar height
            float gap = 6f  * s;
            float x   = 16f;

            bool showJet = jetpack != null && jetpack.hasJetpack;
            float h = pad + lh + bh + gap + lh + bh + gap + lh + bh + gap + lh + lh + lh + lh + lh + (showJet ? lh : 0f) + pad;
            float y = Screen.height - h - 16f;

            GUI.DrawTexture(new Rect(x - pad, y - pad, w + pad * 2f, h + pad), _bgTex);

            float cy = y;

            // Health
            float hpN = health != null && health.maxHealth > 0f
                ? Mathf.Clamp01(health.currentHealth / health.maxHealth) : 0f;
            string armorTag = upgrades != null && upgrades.ArmorApplied ? "  [ARMOR]" : "";
            GUI.Label(new Rect(x, cy, w, lh),
                $"HP: {(health != null ? health.currentHealth : 0):0} / {(health != null ? health.maxHealth : 0):0}{armorTag}", _label);
            cy += lh;
            Bar(new Rect(x, cy, w, bh), hpN, _hpTex); cy += bh + gap;

            // Stamina
            float stN = stamina != null ? Mathf.Clamp01(stamina.Normalized) : 0f;
            GUI.Label(new Rect(x, cy, w, lh),
                $"STAMINA: {(stamina != null ? stamina.CurrentStamina : 0):0} / {(stamina != null ? stamina.MaxStamina : 0):0}"
                + (stamina != null && stamina.IsInfiniteStaminaActive() ? "  (STIM)" : ""), _label);
            cy += lh;
            Bar(new Rect(x, cy, w, bh), stN, _staTex); cy += bh + gap;

            // Weight / encumbrance
            float wFill = load != null && load.MaxWeight > 0f
                ? Mathf.Clamp01(load.CurrentWeight / load.MaxWeight) : 0f;
            GUI.Label(new Rect(x, cy, w, lh),
                load != null
                    ? $"WEIGHT: {load.CurrentWeight:0} / {load.MaxWeight:0}  ({load.LoadLabel()})"
                    : "WEIGHT: --", _label);
            cy += lh;
            GUI.DrawTexture(new Rect(x, cy, w, bh), _bgTex);
            float overT = load != null ? load.OverloadT : 0f;
            GUI.color = Color.Lerp(new Color(0.35f, 0.70f, 0.35f, 0.95f),
                                   new Color(0.85f, 0.20f, 0.15f, 0.95f), overT);
            GUI.DrawTexture(new Rect(x, cy, w * wFill, bh), Texture2D.whiteTexture);
            GUI.color = Color.white;
            cy += bh + gap;

            // Weapon + ammo (ammo emphasised)
            GUI.Label(new Rect(x, cy, w, lh),
                $"WEAPON: {(weapons != null ? weapons.GetWeaponDisplayName() : "None")}", _label);
            cy += lh;
            GUI.Label(new Rect(x, cy, w, lh), $"AMMO: {AmmoString()}", _ammoLabel);
            cy += lh;

            // Throwable bottles
            int bottles = inventory != null ? inventory.CountItem(ItemKind.GlassBottle) : 0;
            GUI.Label(new Rect(x, cy, w, lh), $"BOTTLES: {bottles}   [F] throw", _label);
            cy += lh;

            // Money
            int money = wallet != null ? wallet.money : 0;
            GUI.Label(new Rect(x, cy, w, lh), $"MONEY: {money} rubles", _ammoLabel);
            cy += lh;

            // Jetpack fuel (only once acquired)
            if (showJet)
            {
                GUI.Label(new Rect(x, cy, w, lh), $"JETPACK FUEL: {jetpack.FuelSeconds:0.0}s   [J] thrust", _ammoLabel);
                cy += lh;
            }

            // Status line (HIDDEN / item / detector / armor)
            string status = StatusString();
            if (!string.IsNullOrEmpty(status))
                GUI.Label(new Rect(x, cy, w, lh), status, _ammoLabel);
        }

        void Bar(Rect r, float fill01, Texture2D fillTex)
        {
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, r.height), _bgTex);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fill01), r.height), fillTex);
        }

        void EnsureGui()
        {
            if (_label == null)
            {
                _label = new GUIStyle(GUI.skin.label) { fontSize = 15 };
                _label.normal.textColor = new Color(0.85f, 0.9f, 0.85f);
            }
            if (_ammoLabel == null)
            {
                _ammoLabel = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold };
                _ammoLabel.normal.textColor = new Color(1f, 0.95f, 0.7f);
            }
            if (_bgTex  == null) _bgTex  = Solid(new Color(0.05f, 0.05f, 0.06f, 0.78f));
            if (_hpTex  == null) _hpTex  = Solid(new Color(0.80f, 0.15f, 0.15f, 0.95f));
            if (_staTex == null) _staTex = Solid(new Color(0.20f, 0.70f, 0.85f, 0.95f));
        }

        static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }
    }
}
