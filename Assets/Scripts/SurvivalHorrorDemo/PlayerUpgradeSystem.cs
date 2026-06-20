using UnityEngine;

// Holds one-off player upgrades. Currently: Soviet Military Armor — raises max health and
// expands carrying capacity (more inventory rows + slots). Applied once.
//
// INSPECTOR: attach to the Player. The supply terminal calls ApplyArmor().
namespace SurvivalHorrorDemo
{
    public class PlayerUpgradeSystem : MonoBehaviour
    {
        [Header("Soviet Military Armor")]
        public float armorBonusHP    = 50f;   // base 100 + 50 = 150 max HP
        public float armorMaxWeight  = 100f;  // raises carry weight from 60 → 100
        public int   armorBonusRows  = 1;     // extra inventory grid rows
        public int   armorBonusSlots = 4;     // extra distinct-stack capacity

        public bool ArmorApplied { get; private set; }

        PlayerHealth    _health;
        PlayerInventory _inv;
        GridInventoryUI _grid;
        PlayerLoad      _load;

        void Awake()
        {
            _health = GetComponent<PlayerHealth>()    ?? GetComponentInParent<PlayerHealth>();
            _inv    = GetComponent<PlayerInventory>() ?? GetComponentInParent<PlayerInventory>();
            _grid   = GetComponent<GridInventoryUI>() ?? GetComponentInParent<GridInventoryUI>();
            _load   = GetComponent<PlayerLoad>()      ?? GetComponentInParent<PlayerLoad>();
        }

        // Returns false if already applied (so the terminal won't charge twice).
        public bool ApplyArmor()
        {
            if (ArmorApplied)
            {
                SimpleTextUI.Instance?.ShowMessage("Armor is already equipped.", 2f);
                return false;
            }
            ArmorApplied = true;

            if (_health != null)
            {
                _health.maxHealth += armorBonusHP;
                _health.Heal(armorBonusHP);            // grant the added HP immediately
            }
            if (_load != null) _load.maxWeight = armorMaxWeight; // 60 → 100 (HUD reads this live)
            if (_inv != null) _inv.maxSlots += armorBonusSlots;
            if (_grid != null) _grid.AddRows(armorBonusRows);

            SimpleTextUI.Instance?.ShowMessage(
                "Soviet Military Armor equipped. Maximum health and carrying capacity increased.", 3.5f);
            Debug.Log("[Upgrades] Soviet Military Armor applied.");
            return true;
        }
    }
}
