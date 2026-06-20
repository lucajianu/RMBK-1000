using UnityEngine;

// Military Supply Room requisition terminal. Interact (E) to open a simple OnGUI list; press
// the number key (or click) to claim an option. Costs are paid in SupplyToken items; set
// freeMode = true to claim everything for free (showcase). Unique upgrades (armor, jetpack)
// can't be claimed twice.
//
// INSPECTOR: put on a console cube. References auto-resolve from the player at runtime.
namespace SurvivalHorrorDemo
{
    public class SupplyTerminal : MonoBehaviour, IInteractable
    {
        [Header("Economy")]
        [Tooltip("If true, everything is free (no money needed).")]
        public bool freeMode = false;
        public int costArmor   = 600;
        public int costJetpack = 500;
        public int costMedical = 150;
        public int costAmmo    = 100;
        public int costFuel    = 100;

        [Header("Grants")]
        public int medicalGivesHealthkits = 1;
        public int ammoGivesBoxes         = 1;   // AmmoBox9mm
        public int fuelGivesCans          = 2;

        bool _open;
        PlayerInventory     _inv;
        PlayerUpgradeSystem _upg;
        PlayerJetpack       _jet;
        PlayerWallet        _wallet;
        SimpleFPSController _fps;
        GUIStyle _title, _row, _hint;
        Texture2D _bg;

        // ── IInteractable ───────────────────────────────────────────────────
        public string GetPrompt() => _open ? "" : "Use supply terminal";

        public void Interact(GameObject interactor)
        {
            ResolveRefs(interactor);
            if (_open) Close(); else Open();
        }

        void ResolveRefs(GameObject interactor)
        {
            if (_inv == null) _inv = interactor.GetComponentInParent<PlayerInventory>() ?? FindFirstObjectByType<PlayerInventory>();
            if (_upg == null) _upg = FindFirstObjectByType<PlayerUpgradeSystem>();
            if (_jet == null) _jet = FindFirstObjectByType<PlayerJetpack>();
            if (_wallet == null) _wallet = FindFirstObjectByType<PlayerWallet>();
            if (_fps == null) _fps = FindFirstObjectByType<SimpleFPSController>();
        }

        void Open()
        {
            _open = true;
            if (_fps != null) _fps.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible   = true;
        }

        void Close()
        {
            _open = false;
            if (_fps != null) _fps.enabled = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible   = false;
        }

        void Update()
        {
            if (!_open) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
            if (Input.GetKeyDown(KeyCode.Alpha1)) Buy(1);
            if (Input.GetKeyDown(KeyCode.Alpha2)) Buy(2);
            if (Input.GetKeyDown(KeyCode.Alpha3)) Buy(3);
            if (Input.GetKeyDown(KeyCode.Alpha4)) Buy(4);
            if (Input.GetKeyDown(KeyCode.Alpha5)) Buy(5);
        }

        int Money => _wallet != null ? _wallet.money : 0;

        bool Pay(int cost)
        {
            if (freeMode) return true;
            if (_wallet == null || !_wallet.TrySpend(cost))
            {
                SimpleTextUI.Instance?.ShowMessage($"Not enough money ({Money}/{cost}).", 2f);
                return false;
            }
            return true;
        }

        void Buy(int option)
        {
            if (_inv == null) return;
            switch (option)
            {
                case 1: // Soviet Military Armor (unique)
                    if (_upg != null && _upg.ArmorApplied) { SimpleTextUI.Instance?.ShowMessage("Armor already equipped.", 2f); return; }
                    if (!Pay(costArmor)) return;
                    if (_upg != null) _upg.ApplyArmor();
                    break;

                case 2: // Jetpack (unique)
                    if (_jet != null && _jet.hasJetpack) { SimpleTextUI.Instance?.ShowMessage("Jetpack already acquired.", 2f); return; }
                    if (!Pay(costJetpack)) return;
                    if (_jet != null) _jet.AcquireJetpack();
                    break;

                case 3: // Medical pack
                    if (!Pay(costMedical)) return;
                    _inv.AddItem(ItemKind.HealthKit, medicalGivesHealthkits, "Health Kit");
                    SimpleTextUI.Instance?.ShowMessage("Medical pack claimed.", 2f);
                    break;

                case 4: // Ammo pack
                    if (!Pay(costAmmo)) return;
                    _inv.AddItem(ItemKind.AmmoBox9mm, ammoGivesBoxes, "9mm Ammo Box");
                    SimpleTextUI.Instance?.ShowMessage("Ammo pack claimed.", 2f);
                    break;

                case 5: // Fuel canister
                    if (!Pay(costFuel)) return;
                    _inv.AddItem(ItemKind.Fuel, fuelGivesCans, "Fuel");
                    SimpleTextUI.Instance?.ShowMessage("Fuel canisters claimed.", 2f);
                    break;
            }
        }

        // ── OnGUI shop ──────────────────────────────────────────────────────
        void OnGUI()
        {
            if (!_open) return;
            EnsureStyles();

            float w = 520f, rowH = 40f;
            float h = 110f + 5 * rowH;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            GUI.DrawTexture(new Rect(x - 14, y - 14, w + 28, h + 28), _bg);
            GUI.Label(new Rect(x, y, w, 28f), "— SOVIET REQUISITION TERMINAL —", _title);
            GUI.Label(new Rect(x, y + 30f, w, 22f),
                freeMode ? "FREE CLAIM MODE" : $"Money: {Money} rubles", _hint);

            float cy = y + 62f;
            Row(ref cy, x, w, rowH, 1, "Soviet Military Armor", costArmor,
                _upg != null && _upg.ArmorApplied ? "OWNED" : "+50 HP, bigger inventory");
            Row(ref cy, x, w, rowH, 2, "Jetpack", costJetpack,
                _jet != null && _jet.hasJetpack ? "OWNED" : "fly with Fuel");
            Row(ref cy, x, w, rowH, 3, "Medical Pack", costMedical, $"+{medicalGivesHealthkits} healthkit");
            Row(ref cy, x, w, rowH, 4, "Ammo Pack", costAmmo, $"+{ammoGivesBoxes} 9mm ammo box");
            Row(ref cy, x, w, rowH, 5, "Fuel Canister", costFuel, $"+{fuelGivesCans} fuel");

            GUI.Label(new Rect(x, y + h - 24f, w, 20f), "Press 1-5 to claim   •   Esc to close", _hint);
        }

        void Row(ref float cy, float x, float w, float rowH, int n, string name, int cost, string note)
        {
            string costStr = freeMode ? "FREE" : $"{cost}";
            GUI.Label(new Rect(x + 8, cy, w - 120f, rowH), $"[{n}]  {name}   ({note})", _row);
            if (GUI.Button(new Rect(x + w - 110f, cy + 4f, 100f, rowH - 8f), costStr)) Buy(n);
            cy += rowH;
        }

        void EnsureStyles()
        {
            if (_bg == null) { _bg = new Texture2D(1,1); _bg.SetPixel(0,0,new Color(0.05f,0.07f,0.06f,0.97f)); _bg.Apply(); }
            if (_title == null) _title = new GUIStyle(GUI.skin.label) {
                fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.7f, 0.9f, 0.7f) } };
            if (_row == null) _row = new GUIStyle(GUI.skin.label) {
                fontSize = 14, normal = { textColor = Color.white } };
            if (_hint == null) _hint = new GUIStyle(GUI.skin.label) {
                fontSize = 12, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.6f,0.6f,0.6f) } };
        }
    }
}
