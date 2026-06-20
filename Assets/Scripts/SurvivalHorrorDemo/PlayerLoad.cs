using UnityEngine;

// Encumbrance / weight system. The heavier your inventory, the slower you move and the
// faster sprinting drains stamina. Below a comfort threshold there is NO penalty; between
// comfort and max the penalty ramps smoothly to its worst.
//
// Reads PlayerInventory each frame (cheap — it's a short stack list). SimpleFPSController
// multiplies move speed by SpeedMultiplier; PlayerStamina multiplies sprint drain by
// StaminaDrainMultiplier. Both treat a missing PlayerLoad as "no penalty" (multiplier 1).
//
// INSPECTOR: attach to the Player alongside PlayerInventory.
namespace SurvivalHorrorDemo
{
    public class PlayerLoad : MonoBehaviour
    {
        [Header("Thresholds (abstract weight units)")]
        [Tooltip("At or below this total weight there is NO penalty.")]
        public float comfortWeight = 18f;
        [Tooltip("At this total weight the penalty is at its worst.")]
        public float maxWeight     = 60f;

        [Header("Penalty when fully overloaded")]
        [Tooltip("Move-speed multiplier at max weight (1 = no slowdown).")]
        public float minSpeedMultiplier = 0.55f;
        [Tooltip("Sprint stamina-drain multiplier at max weight (1 = no extra drain).")]
        public float maxDrainMultiplier = 2.0f;

        PlayerInventory _inv;
        float _weight;

        // ── Public accessors ──────────────────────────────────────────────
        public float CurrentWeight => _weight;
        public float ComfortWeight => comfortWeight;
        public float MaxWeight     => maxWeight;

        // 0 at/under comfort → 1 at/over max.
        public float OverloadT =>
            Mathf.Clamp01((_weight - comfortWeight) / Mathf.Max(0.01f, maxWeight - comfortWeight));

        public float SpeedMultiplier        => Mathf.Lerp(1f, minSpeedMultiplier, OverloadT);
        public float StaminaDrainMultiplier => Mathf.Lerp(1f, maxDrainMultiplier, OverloadT);
        public bool  IsOverloaded           => _weight > comfortWeight;

        // ── Per-item weight (anything unlisted weighs DefaultWeight) ───────
        const float DefaultWeight = 0.5f;
        public static float WeightOf(ItemKind k) => k switch
        {
            ItemKind.Axe                => 6f,
            ItemKind.Pistol             => 4f,
            ItemKind.Shotgun            => 7f,
            ItemKind.Ammo9mm            => 0.3f,
            ItemKind.ShotgunShells      => 0.5f,
            ItemKind.GasMask            => 3f,
            ItemKind.RadioDetector      => 2.5f,
            ItemKind.NightVisionGoggles => 3f,
            ItemKind.Battery            => 1.5f,
            ItemKind.Fuse               => 2f,
            ItemKind.HealthKit          => 2.5f,
            ItemKind.StaminaPill        => 0.3f,
            ItemKind.GlassBottle        => 1f,
            ItemKind.Silencer           => 0.8f,
            ItemKind.GrenadeLauncher    => 6f,
            ItemKind.Grenade            => 1f,
            ItemKind.FreezeGrenade      => 1.2f,
            ItemKind.FireGrenade        => 1.2f,
            ItemKind.Coolant            => 1.5f,
            ItemKind.Fuel               => 1.5f,
            ItemKind.GunpowderA         => 0.6f,
            ItemKind.GunpowderB         => 0.6f,
            ItemKind.AmmoBox9mm         => 1.2f,
            ItemKind.SupplyToken        => 0.1f,
            ItemKind.UpgradePart        => 1f,
            ItemKind.Note               => 0.1f,
            ItemKind.KeycardLevel1 or ItemKind.KeycardLevel2
                or ItemKind.KeycardLevel3 or ItemKind.KeycardGeneric => 0.2f,
            _ => DefaultWeight,
        };

        void Awake()
        {
            _inv = GetComponent<PlayerInventory>() ?? GetComponentInParent<PlayerInventory>();
        }

        void Update()
        {
            _weight = 0f;
            if (_inv == null) return;
            for (int i = 0; i < _inv.stacks.Count; i++)
            {
                InventoryStack s = _inv.stacks[i];
                if (s == null || s.amount <= 0) continue;
                _weight += WeightOf(s.kind) * s.amount;
            }
        }

        // Human-readable load tier for the HUD.
        public string LoadLabel()
        {
            float t = OverloadT;
            if (t <= 0f)  return "LIGHT";
            if (t < 0.5f) return "LOADED";
            if (t < 1f)   return "HEAVY";
            return "OVERLOADED";
        }
    }
}
