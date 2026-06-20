using UnityEngine;

// Developer/cheat mode. Toggle individual cheats or all at once.
//   F1 — toggle ALL dev cheats        F4 — infinite stamina
//   F2 — infinite HP (god mode)       F5 — infinite battery + fuel
//   F3 — infinite ammo                F6 — give all important items
//
// INSPECTOR: attach to the Player. Resolves the other systems automatically.
namespace SurvivalHorrorDemo
{
    public class DeveloperMode : MonoBehaviour
    {
        public bool devMode;
        public bool infHP, infAmmo, infStamina, infBatteryFuel;

        PlayerHealth      _hp;
        PlayerStamina     _stam;
        PlayerInventory   _inv;
        PlayerWeapons     _weapons;
        PlayerJetpack     _jet;
        MotionDetectorUI  _radar;
        NightVisionDevice _nv;
        GUIStyle _style;

        void Awake()
        {
            _hp      = Find<PlayerHealth>();
            _stam    = Find<PlayerStamina>();
            _inv     = Find<PlayerInventory>();
            _weapons = Find<PlayerWeapons>();
            _jet     = Find<PlayerJetpack>();
            _radar   = Find<MotionDetectorUI>();
            _nv      = Find<NightVisionDevice>();
        }

        T Find<T>() where T : Component =>
            GetComponent<T>() ?? GetComponentInParent<T>() ?? FindFirstObjectByType<T>();

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) { devMode = !devMode; SetAll(devMode); }
            if (Input.GetKeyDown(KeyCode.F2)) { infHP = !infHP; ApplyHP(); }
            if (Input.GetKeyDown(KeyCode.F3)) { infAmmo = !infAmmo; ApplyAmmo(); }
            if (Input.GetKeyDown(KeyCode.F4)) { infStamina = !infStamina; ApplyStamina(); }
            if (Input.GetKeyDown(KeyCode.F5)) { infBatteryFuel = !infBatteryFuel; ApplyBatteryFuel(); }
            if (Input.GetKeyDown(KeyCode.F6)) GiveAllItems();

            // Per-frame top-ups.
            if (infHP && _hp != null) _hp.currentHealth = _hp.maxHealth;
            if (infStamina && _stam != null)
            {
                _stam.infiniteStaminaActive = true;
                _stam.infiniteStaminaTimer  = 999f;
                _stam.currentStamina        = _stam.maxStamina;
            }
            if (infBatteryFuel)
            {
                if (_jet   != null) _jet.currentFuelSeconds = _jet.maxFuelSeconds;
                if (_radar != null) _radar.battery = _radar.batteryMax;
            }
        }

        void SetAll(bool on)
        {
            infHP = infAmmo = infStamina = infBatteryFuel = on;
            ApplyHP(); ApplyAmmo(); ApplyStamina(); ApplyBatteryFuel();
            SimpleTextUI.Instance?.ShowMessage(on ? "DEV MODE ON" : "DEV MODE OFF", 1.5f);
        }

        void ApplyHP()      { if (_hp != null) _hp.godMode = infHP; }
        void ApplyAmmo()    { if (_weapons != null) _weapons.infiniteAmmo = infAmmo; }
        void ApplyBatteryFuel() { if (_nv != null) _nv.infiniteBattery = infBatteryFuel; }

        void ApplyStamina()
        {
            if (_stam == null) return;
            if (!infStamina) { _stam.infiniteStaminaActive = false; _stam.infiniteStaminaTimer = 0f; }
        }

        void GiveAllItems()
        {
            if (_inv == null) return;
            void G(ItemKind k, int n, string name) => _inv.AddItem(k, n, name);

            G(ItemKind.Pistol, 1, "Pistol");          G(ItemKind.Ammo9mm, 99, "9mm Ammo");
            G(ItemKind.Shotgun, 1, "Shotgun");        G(ItemKind.ShotgunShells, 30, "Shells");
            G(ItemKind.GrenadeLauncher, 1, "Launcher");
            G(ItemKind.Grenade, 10, "Grenade");       G(ItemKind.FreezeGrenade, 5, "Freeze Grenade");
            G(ItemKind.FireGrenade, 5, "Fire Grenade");
            G(ItemKind.Coolant, 5, "Coolant");        G(ItemKind.Fuel, 10, "Fuel");
            G(ItemKind.GunpowderA, 3, "Gunpowder A"); G(ItemKind.GunpowderB, 3, "Gunpowder B");
            G(ItemKind.Silencer, 3, "Silencer");      G(ItemKind.AmmoBox9mm, 3, "Ammo Box");
            G(ItemKind.GasMask, 1, "Gas Mask");       G(ItemKind.RadioDetector, 1, "Radio Detector");
            G(ItemKind.NightVisionGoggles, 1, "NV Goggles"); G(ItemKind.Battery, 10, "Battery");
            G(ItemKind.HealthKit, 5, "Health Kit");   G(ItemKind.StaminaPill, 5, "Stim Pill");
            G(ItemKind.GlassBottle, 10, "Bottle");
            G(ItemKind.KeycardLevel1, 1, "Keycard 1");G(ItemKind.KeycardLevel2, 1, "Keycard 2");
            G(ItemKind.KeycardLevel3, 1, "Keycard 3");G(ItemKind.Fuse, 3, "Fuse");
            SimpleTextUI.Instance?.ShowMessage("DEV: gave all items.", 2f);
        }

        void OnGUI()
        {
            if (!infHP && !infAmmo && !infStamina && !infBatteryFuel) return;
            if (_style == null)
                _style = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(1f, 0.4f, 0.4f) } };
            string s = "DEV: " +
                (infHP ? "HP " : "") + (infAmmo ? "AMMO " : "") +
                (infStamina ? "STAM " : "") + (infBatteryFuel ? "BAT/FUEL " : "");
            GUI.Label(new Rect(10, 74, 400, 20), s + "  [F1-F6]", _style);
        }
    }
}
