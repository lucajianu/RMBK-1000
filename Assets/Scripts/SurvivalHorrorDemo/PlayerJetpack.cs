using UnityEngine;

// Simple fuel-based vertical boost for the jetpack showcase section. NOT a flight sim:
// hold the jetpack key and you rise while fuel lasts. Fuel is the same item used to craft
// incendiary grenades — each Fuel item is auto-loaded for `fuelPerItem` seconds of thrust
// when the meter runs dry.
//
// Integrates with SimpleFPSController via JetpackBoost() so it can't fight the controller.
// INSPECTOR: attach to the Player. `hasJetpack` starts false until the supply terminal grants it.
namespace SurvivalHorrorDemo
{
    public class PlayerJetpack : MonoBehaviour
    {
        [Header("Acquisition")]
        public bool hasJetpack = false;

        [Header("Input")]
        [Tooltip("Hold to thrust. J by default (Space is the motion tracker).")]
        public KeyCode jetpackKey = KeyCode.J;

        [Header("Fuel")]
        public float maxFuelSeconds     = 15f;
        public float currentFuelSeconds = 0f;
        [Tooltip("Seconds of thrust each Fuel item adds when auto-loaded.")]
        public float fuelPerItem        = 5f;
        public float fuelDrainPerSecond = 1f;

        [Header("Thrust")]
        [Tooltip("Sustained upward velocity (m/s) while held — overrides gravity.")]
        public float upwardVelocity = 5f;

        PlayerInventory     _inv;
        SimpleFPSController _fps;
        bool _warnedNoJet, _warnedNoFuel;

        public float FuelSeconds => currentFuelSeconds;

        void Awake()
        {
            _inv = GetComponent<PlayerInventory>()     ?? GetComponentInParent<PlayerInventory>();
            _fps = GetComponent<SimpleFPSController>() ?? GetComponentInParent<SimpleFPSController>();
        }

        public void AcquireJetpack()
        {
            hasJetpack = true;
            SimpleTextUI.Instance?.ShowMessage("Jetpack acquired. Pick up Fuel and hold J to fly.", 3f);
        }

        public void AddFuel(float seconds)
        {
            currentFuelSeconds = Mathf.Min(maxFuelSeconds, currentFuelSeconds + seconds);
        }

        void Update()
        {
            if (!Input.GetKey(jetpackKey)) { _warnedNoJet = false; _warnedNoFuel = false; return; }

            if (!hasJetpack)
            {
                if (!_warnedNoJet) { SimpleTextUI.Instance?.ShowMessage("No jetpack.", 1.5f); _warnedNoJet = true; }
                return;
            }

            // Out of fuel → auto-load one Fuel item if we have one.
            if (currentFuelSeconds <= 0f)
            {
                if (_inv != null && _inv.HasItem(ItemKind.Fuel))
                {
                    _inv.ConsumeItem(ItemKind.Fuel, 1);
                    AddFuel(fuelPerItem);
                    SimpleTextUI.Instance?.ShowMessage("Fuel loaded into jetpack.", 1.5f);
                }
                else
                {
                    if (!_warnedNoFuel) { SimpleTextUI.Instance?.ShowMessage("No fuel.", 1.5f); _warnedNoFuel = true; }
                    return;
                }
            }

            currentFuelSeconds = Mathf.Max(0f, currentFuelSeconds - fuelDrainPerSecond * Time.deltaTime);
            if (_fps != null) _fps.JetpackBoost(upwardVelocity);
        }
    }
}
