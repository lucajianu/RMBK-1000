using System.Collections.Generic;
using UnityEngine;

// RE2-style grid inventory. Press Tab (or I) to open/close.
// Click a cell to select the item. Press Tab/Esc to close.
// Works on top of PlayerInventory — does NOT replace the data layer.
//
// SETUP:
//   1. Add to Player alongside PlayerInventory.
//   2. REMOVE InventoryPanel from the Player if present (they conflict on Tab).
//   3. REMOVE DocumentViewerUI "disablePlayerLook" only affects look,
//      GridInventoryUI handles disabling the FPS controller during open.
//
// ITEM SIZES (hardcoded defaults, overridden by ItemData.gridWidth/gridHeight):
//   Axe 3×1 | Pistol 2×1 | Shotgun 4×1 | GasMask 2×2
//   RadioDetector 2×1 | All others 1×1
namespace SurvivalHorrorDemo
{
    // Represents one item placed in the grid
    [System.Serializable]
    public class GridPlacedItem
    {
        public ItemKind kind;
        public string   displayName;
        public int      amount;
        public int      gridX, gridY;   // top-left cell
        public int      gridW, gridH;   // size in cells
        public Color    color;
    }

    public class GridInventoryUI : MonoBehaviour
    {
        [Header("Grid Dimensions")]
        public int gridCols = 6;
        public int gridRows = 4;

        [Header("Keys")]
        public KeyCode openKey  = KeyCode.Tab;
        public KeyCode altKey   = KeyCode.I;

        [Header("Options")]
        public bool pauseOnOpen = false;

        // ── Runtime ──────────────────────────────────────────────────────

        PlayerInventory     _inv;
        SimpleFPSController _fps;
        PlayerEquipment     _equipment;
        NightVisionDevice   _nvDevice;
        PlayerStamina       _stamina;
        bool  _open;
        List<GridPlacedItem> _placed = new List<GridPlacedItem>();
        bool[,] _occupied;

        [Header("Size")]
        [Tooltip("Scales the whole inventory window. 1 = old size; higher = bigger.")]
        public float uiScale = 1.6f;

        // Cell sizing — base values multiplied by uiScale in Awake.
        float CELL = 52f;
        float PAD  = 6f;
        float HEADER_H = 48f;
        float FOOTER_H = 36f;
        bool  _sizeScaled;

        // GUI Styles
        GUIStyle _panelStyle, _cellStyle, _cellSelStyle, _cellEmptyStyle;
        GUIStyle _titleStyle, _hintStyle, _itemNameStyle;
        bool _styled;

        // ── Colours per item kind ─────────────────────────────────────────

        static readonly Dictionary<ItemKind, Color> ItemColors = new Dictionary<ItemKind, Color>
        {
            { ItemKind.Axe,            new Color(0.55f,0.35f,0.20f) },
            { ItemKind.Pistol,         new Color(0.22f,0.22f,0.22f) },
            { ItemKind.Shotgun,        new Color(0.18f,0.18f,0.18f) },
            { ItemKind.Ammo9mm,        new Color(0.70f,0.60f,0.10f) },
            { ItemKind.ShotgunShells,  new Color(0.65f,0.50f,0.10f) },
            { ItemKind.GasMask,        new Color(0.25f,0.60f,0.25f) },
            { ItemKind.RadioDetector,  new Color(0.20f,0.45f,0.75f) },
            { ItemKind.Fuse,           new Color(0.80f,0.70f,0.10f) },
            { ItemKind.KeycardLevel1,  new Color(0.15f,0.55f,0.15f) },
            { ItemKind.KeycardLevel2,  new Color(0.15f,0.15f,0.65f) },
            { ItemKind.KeycardLevel3,  new Color(0.65f,0.10f,0.10f) },
            { ItemKind.KeycardGeneric, new Color(0.40f,0.40f,0.10f) },
            { ItemKind.Battery,             new Color(0.10f,0.60f,0.60f) },
            { ItemKind.UpgradePart,         new Color(0.55f,0.20f,0.55f) },
            { ItemKind.Note,                new Color(0.75f,0.70f,0.55f) },
            { ItemKind.NightVisionGoggles,  new Color(0.10f,0.55f,0.25f) },
            { ItemKind.HealthKit,           new Color(0.75f,0.10f,0.10f) },
            { ItemKind.StaminaPill,         new Color(0.20f,0.75f,0.85f) },
            { ItemKind.GlassBottle,         new Color(0.40f,0.65f,0.40f) },
            { ItemKind.Silencer,            new Color(0.25f,0.25f,0.28f) },
            { ItemKind.GrenadeLauncher,     new Color(0.20f,0.28f,0.20f) },
            { ItemKind.Grenade,             new Color(0.30f,0.40f,0.25f) },
            { ItemKind.FreezeGrenade,       new Color(0.50f,0.80f,1.00f) },
            { ItemKind.FireGrenade,         new Color(1.00f,0.45f,0.10f) },
            { ItemKind.Coolant,             new Color(0.40f,0.70f,0.90f) },
            { ItemKind.Fuel,                new Color(0.80f,0.50f,0.10f) },
            { ItemKind.GunpowderA,          new Color(0.45f,0.40f,0.35f) },
            { ItemKind.GunpowderB,          new Color(0.35f,0.30f,0.28f) },
            { ItemKind.AmmoBox9mm,          new Color(0.70f,0.60f,0.10f) },
            { ItemKind.SupplyToken,         new Color(0.85f,0.75f,0.25f) },
            { ItemKind.SovietMilitaryArmor, new Color(0.30f,0.35f,0.30f) },
            { ItemKind.Jetpack,             new Color(0.50f,0.50f,0.55f) },
        };

        static Color GetItemColor(ItemKind k) =>
            ItemColors.TryGetValue(k, out var c) ? c : new Color(0.4f, 0.4f, 0.4f);

        // ── Default item sizes ────────────────────────────────────────────

        static (int w, int h) DefaultSize(ItemKind k) => k switch
        {
            ItemKind.Axe                 => (3, 1),
            ItemKind.Pistol              => (2, 1),
            ItemKind.Shotgun             => (4, 1),
            ItemKind.GasMask             => (2, 2),
            ItemKind.RadioDetector       => (2, 1),
            ItemKind.NightVisionGoggles  => (2, 2),
            ItemKind.HealthKit           => (1, 1),
            ItemKind.StaminaPill         => (1, 1),
            ItemKind.GrenadeLauncher     => (3, 1),
            ItemKind.Silencer            => (1, 1),
            _                            => (1, 1),
        };

        // ── Lifecycle ─────────────────────────────────────────────────────

        void Awake()
        {
            _inv       = GetComponent<PlayerInventory>()     ?? GetComponentInParent<PlayerInventory>();
            _fps       = GetComponent<SimpleFPSController>() ?? GetComponentInParent<SimpleFPSController>();
            _equipment = GetComponent<PlayerEquipment>()     ?? GetComponentInParent<PlayerEquipment>();
            _nvDevice  = GetComponent<NightVisionDevice>()   ?? GetComponentInParent<NightVisionDevice>();
            _stamina   = GetComponent<PlayerStamina>()       ?? GetComponentInParent<PlayerStamina>();
            _occupied  = new bool[gridCols, gridRows];

            // Apply UI scale once to the layout sizes.
            if (!_sizeScaled)
            {
                float s = Mathf.Max(0.5f, uiScale);
                CELL *= s; PAD *= s; HEADER_H *= s; FOOTER_H *= s;
                _sizeScaled = true;
            }
        }

        void Start()
        {
            if (_fps      == null) _fps      = FindFirstObjectByType<SimpleFPSController>();
            if (_equipment == null) _equipment = FindFirstObjectByType<PlayerEquipment>();
            if (_nvDevice  == null) _nvDevice  = FindFirstObjectByType<NightVisionDevice>();
            if (_stamina   == null) _stamina   = FindFirstObjectByType<PlayerStamina>();
        }

        void Update()
        {
            if (Input.GetKeyDown(openKey) || Input.GetKeyDown(altKey))
            {
                if (_open) CloseInventory();
                else       OpenInventory();
            }
            if (_open && Input.GetKeyDown(KeyCode.Escape)) CloseInventory();

            // H = quick-use a healthkit (works whether or not the inventory is open).
            if (Input.GetKeyDown(KeyCode.H)) UseHealthKit();
        }

        // Called by PlayerUpgradeSystem (armor) to expand carrying capacity.
        public void AddRows(int extraRows)
        {
            gridRows = Mathf.Max(1, gridRows + extraRows);
            _occupied = new bool[gridCols, gridRows];
            Debug.Log($"[Inventory] Grid expanded to {gridCols}x{gridRows}.");
        }

        // ── Open / Close ──────────────────────────────────────────────────

        void OpenInventory()
        {
            _open = true;
            RebuildGrid();
            if (pauseOnOpen) Time.timeScale = 0f;
            if (_fps != null) _fps.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible   = true;
        }

        void CloseInventory()
        {
            _open = false;
            if (pauseOnOpen) Time.timeScale = 1f;
            if (_fps != null) _fps.enabled = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible   = false;
        }

        // ── Grid rebuild from PlayerInventory stacks ───────────────────────

        void RebuildGrid()
        {
            _placed.Clear();
            _occupied = new bool[gridCols, gridRows];

            if (_inv == null) return;

            foreach (var stack in _inv.stacks)
            {
                if (stack.kind == ItemKind.None || stack.amount <= 0) continue;

                (int w, int h) = DefaultSize(stack.kind);
                // Clamp to grid size
                w = Mathf.Min(w, gridCols);
                h = Mathf.Min(h, gridRows);

                if (TryPlace(w, h, out int gx, out int gy))
                {
                    MarkOccupied(gx, gy, w, h);
                    _placed.Add(new GridPlacedItem
                    {
                        kind        = stack.kind,
                        displayName = stack.displayName,
                        amount      = stack.amount,
                        gridX = gx, gridY = gy,
                        gridW = w,  gridH = h,
                        color = GetItemColor(stack.kind)
                    });
                }
                else
                {
                    // Grid full — place in overflow (last row, squash to 1×1)
                    _placed.Add(new GridPlacedItem
                    {
                        kind        = stack.kind,
                        displayName = stack.displayName,
                        amount      = stack.amount,
                        gridX = 0, gridY = 0, gridW = 1, gridH = 1,
                        color = GetItemColor(stack.kind)
                    });
                }
            }
        }

        bool TryPlace(int w, int h, out int outX, out int outY)
        {
            for (int row = 0; row <= gridRows - h; row++)
            for (int col = 0; col <= gridCols - w; col++)
            {
                if (FitsAt(col, row, w, h))
                {
                    outX = col; outY = row;
                    return true;
                }
            }
            outX = outY = 0;
            return false;
        }

        bool FitsAt(int x, int y, int w, int h)
        {
            for (int row = y; row < y + h; row++)
            for (int col = x; col < x + w; col++)
            {
                if (col >= gridCols || row >= gridRows) return false;
                if (_occupied[col, row]) return false;
            }
            return true;
        }

        void MarkOccupied(int x, int y, int w, int h)
        {
            for (int row = y; row < y + h; row++)
            for (int col = x; col < x + w; col++)
                if (col < gridCols && row < gridRows)
                    _occupied[col, row] = true;
        }

        // ── OnGUI ─────────────────────────────────────────────────────────

        void OnGUI()
        {
            DrawSelectedHUD();
            if (!_open) return;

            InitStyles();

            float gridW_px = gridCols * CELL + (gridCols - 1) * PAD;
            float gridH_px = gridRows * CELL + (gridRows - 1) * PAD;
            float panelW   = gridW_px + 40f;
            float panelH   = HEADER_H + gridH_px + FOOTER_H + 20f;
            float px = (Screen.width  - panelW) * 0.5f;
            float py = (Screen.height - panelH) * 0.5f;

            // Panel background
            GUI.Box(new Rect(px, py, panelW, panelH), "", _panelStyle);

            // Title
            GUI.Label(new Rect(px, py + 10f, panelW, 28f), "— INVENTORY —", _titleStyle);

            float originX = px + 20f;
            float originY = py + HEADER_H;

            // Draw empty grid cells
            for (int row = 0; row < gridRows; row++)
            for (int col = 0; col < gridCols; col++)
            {
                float cx = originX + col * (CELL + PAD);
                float cy = originY + row * (CELL + PAD);
                GUI.Box(new Rect(cx, cy, CELL, CELL), "", _cellEmptyStyle);
            }

            // Draw placed items. Defer click/drop handling until AFTER the loop, because
            // those handlers can rebuild _placed (which we're iterating here).
            ItemKind clickKind = ItemKind.None;
            ItemKind dropKind  = ItemKind.None;

            foreach (var item in _placed)
            {
                float ix = originX + item.gridX * (CELL + PAD);
                float iy = originY + item.gridY * (CELL + PAD);
                float iw = item.gridW * CELL + (item.gridW - 1) * PAD;
                float ih = item.gridH * CELL + (item.gridH - 1) * PAD;

                bool selected = _inv != null && _inv.selectedItem == item.kind;
                Rect cellRect = new Rect(ix, iy, iw, ih);

                // Tinted background
                GUI.color = selected
                    ? new Color(item.color.r * 1.5f, item.color.g * 1.5f, item.color.b * 1.5f, 1f)
                    : new Color(item.color.r, item.color.g, item.color.b, 0.9f);
                GUI.DrawTexture(cellRect, Texture2D.whiteTexture);
                GUI.color = Color.white;

                // Selection border
                if (selected)
                {
                    DrawBorder(cellRect, new Color(0.8f, 1f, 0.8f), 2f);
                }

                // Item name label
                string label = item.amount > 1
                    ? $"{item.displayName}\n×{item.amount}"
                    : item.displayName;
                GUI.Label(new Rect(ix + 3, iy + 3, iw - 6, ih - 6), label, _itemNameStyle);

                // Left-click = use/select, Right-click = drop. Recorded, applied below.
                if (Event.current.type == EventType.MouseDown &&
                    cellRect.Contains(Event.current.mousePosition))
                {
                    if (Event.current.button == 0) { clickKind = item.kind; Event.current.Use(); }
                    else if (Event.current.button == 1) { dropKind = item.kind; Event.current.Use(); }
                }
            }

            // Apply deferred actions now that iteration is done.
            if (clickKind != ItemKind.None) { HandleItemClick(clickKind); RebuildGrid(); }
            if (dropKind  != ItemKind.None) DropItem(dropKind);

            // Footer
            string footerText = _inv != null && _inv.HasSelectedItem()
                ? $"Selected: {_inv.GetSelectedItemName()}  —  close and press E on an object to use"
                : "Click an item to select it for use";

            GUI.Label(new Rect(px, py + panelH - FOOTER_H, panelW, 20f), footerText, _hintStyle);
            GUI.Label(new Rect(px, py + panelH - FOOTER_H + 16f, panelW, 18f),
                "Left-click: use / select    Right-click: drop    [Tab]/[Esc]: close", _hintStyle);
        }

        // ── Item click handler ────────────────────────────────────────────

        void HandleItemClick(ItemKind kind)
        {
            switch (kind)
            {
                // Wearables: equip/unequip directly — same as pressing their hotkey
                case ItemKind.GasMask:
                    _equipment?.ToggleGasMask();
                    break;

                case ItemKind.NightVisionGoggles:
                    _nvDevice?.Toggle();
                    break;

                case ItemKind.HealthKit:
                    UseHealthKit();
                    break;

                case ItemKind.StaminaPill:
                    if (_stamina != null) _stamina.TryUseStaminaPill();
                    else SimpleTextUI.Instance?.ShowMessage("No stamina system found.", 2f);
                    break;

                case ItemKind.AmmoBox9mm:
                    UseAmmoBox();
                    break;

                // Usable items: select for world use (E on object while selected)
                default:
                    if (_inv == null) break;
                    if (_inv.selectedItem == kind)
                        _inv.ClearSelectedItem();
                    else
                        _inv.SelectItem(kind);
                    break;
            }
        }

        // ── Drop / remove an item (right-click) ───────────────────────────

        void DropItem(ItemKind kind)
        {
            if (_inv == null || !_inv.HasItem(kind)) return;

            _inv.ConsumeItem(kind, 1);
            if (_inv.selectedItem == kind && !_inv.HasItem(kind)) _inv.ClearSelectedItem();

            SpawnDroppedPickup(kind);
            RebuildGrid();

            SimpleTextUI.Instance?.ShowMessage($"Dropped {DisplayNameOf(kind)}.", 2f);
        }

        // Best-effort display name from the live stack (falls back to enum name).
        string DisplayNameOf(ItemKind kind)
        {
            var s = _inv != null ? _inv.stacks.Find(x => x.kind == kind) : null;
            return s != null && !string.IsNullOrEmpty(s.displayName) ? s.displayName : kind.ToString();
        }

        // Spawns a recoverable world pickup in front of the player so dropped items
        // aren't lost — the player can walk back and pick them up again.
        void SpawnDroppedPickup(ItemKind kind)
        {
            Transform p = _fps != null ? _fps.transform : transform;
            Vector3 pos = p.position + p.forward * 1.2f + Vector3.up * 0.4f;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"Dropped_{kind}";
            go.transform.position   = pos;
            go.transform.localScale = Vector3.one * 0.3f;

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 1f;

            var rend = go.GetComponent<Renderer>();
            if (rend != null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (sh != null)
                {
                    var m = new Material(sh);
                    Color c = GetItemColor(kind);
                    m.color = c; m.SetColor("_BaseColor", c);
                    rend.sharedMaterial = m;
                }
            }

            var pi = go.AddComponent<PickupItem>();
            pi.itemKind    = kind;
            pi.displayName = kind.ToString();
            pi.amount      = 1;
        }

        // ── UseHealthKit ──────────────────────────────────────────────────

        [Tooltip("HP restored per healthkit.")]
        public float healthkitHeal = 50f;

        void UseHealthKit()
        {
            if (_inv == null || !_inv.HasItem(ItemKind.HealthKit))
            {
                SimpleTextUI.Instance?.ShowMessage("No healthkits.", 2f);
                return;
            }
            var ph = GetComponent<PlayerHealth>() ?? GetComponentInParent<PlayerHealth>();
            if (ph == null) ph = FindFirstObjectByType<PlayerHealth>();
            if (ph == null) return;

            if (ph.currentHealth >= ph.maxHealth)
            {
                SimpleTextUI.Instance?.ShowMessage("Health is already full.", 2f);
                return;
            }

            _inv.ConsumeItem(ItemKind.HealthKit, 1);
            ph.Heal(healthkitHeal);
            SimpleTextUI.Instance?.ShowMessage(
                $"You used a healthkit. HP: {ph.currentHealth:0}/{ph.maxHealth:0}", 3f);
        }

        // AmmoBox9mm → unpack into loose 9mm rounds.
        [Tooltip("Rounds gained from unpacking one 9mm Ammo Box.")]
        public int ammoBoxRounds = 15;

        void UseAmmoBox()
        {
            if (_inv == null || !_inv.HasItem(ItemKind.AmmoBox9mm)) return;
            _inv.ConsumeItem(ItemKind.AmmoBox9mm, 1);
            _inv.AddItem(ItemKind.Ammo9mm, ammoBoxRounds, "9mm Ammo");
            SimpleTextUI.Instance?.ShowMessage($"Opened ammo box: +{ammoBoxRounds} 9mm rounds.", 2.5f);
        }

        // ── Small HUD: always visible ─────────────────────────────────────

        void DrawSelectedHUD()
        {
            if (_inv == null || !_inv.HasSelectedItem()) return;

            GUIStyle s = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                normal = { textColor = new Color(0.55f, 1f, 0.55f) }
            };
            GUI.Label(new Rect(10, 10, 400f, 22f),
                $"[Selected]  {_inv.GetSelectedItemName()}   ( Tab = inventory  |  0 = deselect )", s);
        }

        // ── Border helper ─────────────────────────────────────────────────

        static void DrawBorder(Rect r, Color col, float t)
        {
            GUI.color = col;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        // ── Style init ────────────────────────────────────────────────────

        void InitStyles()
        {
            if (_styled) return;
            _styled = true;

            _panelStyle = new GUIStyle(GUI.skin.box);
            _panelStyle.normal.background = MakeTex(2, 2, new Color(0.05f, 0.05f, 0.07f, 0.96f));

            _cellEmptyStyle = new GUIStyle(GUI.skin.box);
            _cellEmptyStyle.normal.background = MakeTex(2, 2, new Color(0.10f, 0.10f, 0.12f, 0.9f));

            _cellStyle = new GUIStyle(GUI.skin.box);
            _cellStyle.normal.background = MakeTex(2, 2, new Color(0.20f, 0.20f, 0.25f, 1f));

            _cellSelStyle = new GUIStyle(_cellStyle);
            _cellSelStyle.normal.background = MakeTex(2, 2, new Color(0.20f, 0.45f, 0.20f, 1f));

            float s = Mathf.Max(0.5f, uiScale);

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize  = Mathf.RoundToInt(15f * s),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal    = { textColor = new Color(0.85f, 0.80f, 0.55f) }
            };

            _itemNameStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize  = Mathf.RoundToInt(11f * s),
                wordWrap  = true,
                alignment = TextAnchor.UpperLeft,
                normal    = { textColor = Color.white }
            };

            _hintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize  = Mathf.RoundToInt(11f * s),
                alignment = TextAnchor.MiddleCenter,
                normal    = { textColor = new Color(0.5f, 0.5f, 0.5f) }
            };
        }

        static Texture2D MakeTex(int w, int h, Color col)
        {
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = col;
            var t = new Texture2D(w, h);
            t.SetPixels(px); t.Apply();
            return t;
        }
    }
}
