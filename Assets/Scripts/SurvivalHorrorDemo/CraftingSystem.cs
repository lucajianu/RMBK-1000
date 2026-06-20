using System.Collections.Generic;
using UnityEngine;

// Simple crafting menu (press K). Combine two inventory items into a result, or apply a
// special effect (attaching the silencer). Demonstrates the crafting system with the demo's
// recipes:
//   • Silencer + Pistol  → attach silencer (consumes the silencer, keeps the pistol)
//   • Grenade  + Coolant → Freeze Grenade
//   • Grenade  + Fuel    → Fire Grenade
//
// INSPECTOR: attach to the Player. Recipes default-seed in Awake; add more in the Inspector.
namespace SurvivalHorrorDemo
{
    public enum CraftEffect { ProduceItem, AttachSilencer }

    [System.Serializable]
    public class CraftRecipe
    {
        public string   name = "Recipe";
        public ItemKind inputA;
        public ItemKind inputB;
        public ItemKind output      = ItemKind.None;
        public int      outputAmount = 1;
        public bool     consumeA     = true;
        public bool     consumeB     = true;
        public CraftEffect effect    = CraftEffect.ProduceItem;
    }

    public class CraftingSystem : MonoBehaviour
    {
        public KeyCode openKey = KeyCode.K;
        public List<CraftRecipe> recipes = new List<CraftRecipe>();

        PlayerInventory     _inv;
        SimpleFPSController _fps;
        PlayerWeapons       _weapons;
        bool _open;

        GUIStyle _title, _row;
        Texture2D _bg;

        void Awake()
        {
            _inv     = GetComponent<PlayerInventory>()     ?? GetComponentInParent<PlayerInventory>();
            _fps     = GetComponent<SimpleFPSController>() ?? GetComponentInParent<SimpleFPSController>();
            _weapons = GetComponent<PlayerWeapons>()       ?? GetComponentInParent<PlayerWeapons>();

            if (recipes.Count == 0)
            {
                recipes.Add(new CraftRecipe {
                    name = "9mm Ammo Box", inputA = ItemKind.GunpowderA, inputB = ItemKind.GunpowderB,
                    output = ItemKind.AmmoBox9mm });
                recipes.Add(new CraftRecipe {
                    name = "Silenced Pistol", inputA = ItemKind.Silencer, inputB = ItemKind.Pistol,
                    consumeA = true, consumeB = false, effect = CraftEffect.AttachSilencer });
                recipes.Add(new CraftRecipe {
                    name = "Freeze Grenade", inputA = ItemKind.Grenade, inputB = ItemKind.Coolant,
                    output = ItemKind.FreezeGrenade });
                recipes.Add(new CraftRecipe {
                    name = "Incendiary Grenade", inputA = ItemKind.Grenade, inputB = ItemKind.Fuel,
                    output = ItemKind.FireGrenade });
            }
        }

        void Update()
        {
            if (Input.GetKeyDown(openKey)) { if (_open) Close(); else Open(); }
            if (_open && Input.GetKeyDown(KeyCode.Escape)) Close();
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

        bool CanCraft(CraftRecipe r) =>
            _inv != null && _inv.HasItem(r.inputA) && _inv.HasItem(r.inputB);

        void DoCraft(CraftRecipe r)
        {
            if (!CanCraft(r)) { SimpleTextUI.Instance?.ShowMessage("These items cannot be combined.", 2f); return; }

            // Don't consume ingredients if the result has nowhere to go.
            if (r.effect == CraftEffect.ProduceItem && r.output != ItemKind.None && !_inv.CanAddItem(r.output))
            {
                SimpleTextUI.Instance?.ShowMessage("Not enough inventory space.", 2f);
                return;
            }

            if (r.consumeA) _inv.ConsumeItem(r.inputA, 1);
            if (r.consumeB) _inv.ConsumeItem(r.inputB, 1);

            if (r.effect == CraftEffect.AttachSilencer)
            {
                if (_weapons != null) _weapons.AttachSilencer();
            }
            else if (r.output != ItemKind.None)
            {
                _inv.AddItem(r.output, r.outputAmount);
                SimpleTextUI.Instance?.ShowMessage($"Created {r.name}.", 2f);
            }
        }

        void OnGUI()
        {
            if (!_open) return;
            EnsureStyles();

            float w = 480f, rowH = 60f;
            float h = 60f + recipes.Count * rowH + 20f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            GUI.DrawTexture(new Rect(x - 12, y - 12, w + 24, h + 24), _bg);
            GUI.Label(new Rect(x, y, w, 30f), "— CRAFTING —   (K / Esc to close)", _title);

            float cy = y + 40f;
            for (int i = 0; i < recipes.Count; i++)
            {
                CraftRecipe r = recipes[i];
                bool can = CanCraft(r);
                string have = $"have {_inv.CountItem(r.inputA)} / {_inv.CountItem(r.inputB)}";
                GUI.Label(new Rect(x + 10, cy, w - 150f, rowH),
                    $"{r.name}\n{r.inputA} + {r.inputB}   ({have})", _row);

                GUI.enabled = can;
                if (GUI.Button(new Rect(x + w - 130f, cy + 9f, 120f, 42f), can ? "Craft" : "Need items"))
                    DoCraft(r);
                GUI.enabled = true;

                cy += rowH;
            }
        }

        void EnsureStyles()
        {
            if (_bg == null)
            {
                _bg = new Texture2D(1, 1);
                _bg.SetPixel(0, 0, new Color(0.05f, 0.06f, 0.08f, 0.96f));
                _bg.Apply();
            }
            if (_title == null)
                _title = new GUIStyle(GUI.skin.label) {
                    fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(0.85f, 0.80f, 0.55f) } };
            if (_row == null)
                _row = new GUIStyle(GUI.skin.label) {
                    fontSize = 14, wordWrap = true, normal = { textColor = Color.white } };
        }
    }
}
