using System.Collections.Generic;
using UnityEngine;

// Tab-key inventory panel. Click an item row to select it for use on world objects.
// Attach to the Player alongside PlayerInventory.
// No TextMeshPro or external packages required — pure OnGUI.
//
// CONTROLS:
//   Tab           = open / close inventory
//   Click row     = select that item (highlighted)
//   Click again   = deselect
//   Esc / Tab     = close
namespace SurvivalHorrorDemo
{
    public class InventoryPanel : MonoBehaviour
    {
        [Header("Settings")]
        public KeyCode toggleKey   = KeyCode.Tab;
        public bool    pauseOnOpen = false;

        // Runtime
        PlayerInventory _inv;
        bool _open = false;

        // GUI style cache
        GUIStyle _panelStyle;
        GUIStyle _titleStyle;
        GUIStyle _rowStyle;
        GUIStyle _rowSelectedStyle;
        GUIStyle _hintStyle;
        bool _stylesReady;

        // Panel dimensions
        const float PANEL_W = 340f;
        const float ROW_H   = 34f;
        const float HEADER  = 46f;
        const float FOOTER  = 28f;

        void Awake()
        {
            _inv = GetComponent<PlayerInventory>();
            if (_inv == null) _inv = GetComponentInParent<PlayerInventory>();
        }

        void Update()
        {
            if (Input.GetKeyDown(toggleKey)) Toggle();
            if (_open && Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        void Toggle() { if (_open) Close(); else Open(); }

        void Open()
        {
            _open = true;
            if (pauseOnOpen) Time.timeScale = 0f;
            // Release cursor so player can click
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible   = true;
        }

        void Close()
        {
            _open = false;
            if (pauseOnOpen) Time.timeScale = 1f;
            // Re-lock cursor
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible   = false;
        }

        void InitStyles()
        {
            if (_stylesReady) return;
            _stylesReady = true;

            _panelStyle = new GUIStyle(GUI.skin.box);
            _panelStyle.normal.background = MakeTex(2, 2, new Color(0.05f, 0.05f, 0.05f, 0.92f));
            _panelStyle.border = new RectOffset(1, 1, 1, 1);

            _titleStyle = new GUIStyle(GUI.skin.label);
            _titleStyle.fontSize  = 15;
            _titleStyle.fontStyle = FontStyle.Bold;
            _titleStyle.normal.textColor = new Color(0.85f, 0.80f, 0.55f);
            _titleStyle.alignment = TextAnchor.MiddleCenter;

            _rowStyle = new GUIStyle(GUI.skin.button);
            _rowStyle.fontSize  = 13;
            _rowStyle.alignment = TextAnchor.MiddleLeft;
            _rowStyle.normal.background   = MakeTex(2, 2, new Color(0.12f, 0.12f, 0.12f, 0.85f));
            _rowStyle.hover.background    = MakeTex(2, 2, new Color(0.22f, 0.22f, 0.22f, 0.95f));
            _rowStyle.active.background   = MakeTex(2, 2, new Color(0.30f, 0.30f, 0.30f, 1.0f));
            _rowStyle.normal.textColor    = new Color(0.85f, 0.85f, 0.85f);
            _rowStyle.hover.textColor     = Color.white;
            _rowStyle.padding = new RectOffset(12, 8, 0, 0);
            _rowStyle.margin  = new RectOffset(0, 0, 2, 2);

            _rowSelectedStyle = new GUIStyle(_rowStyle);
            _rowSelectedStyle.normal.background = MakeTex(2, 2, new Color(0.15f, 0.35f, 0.15f, 0.95f));
            _rowSelectedStyle.hover.background  = MakeTex(2, 2, new Color(0.18f, 0.42f, 0.18f, 1.0f));
            _rowSelectedStyle.normal.textColor  = new Color(0.6f, 1.0f, 0.6f);
            _rowSelectedStyle.hover.textColor   = new Color(0.7f, 1.0f, 0.7f);

            _hintStyle = new GUIStyle(GUI.skin.label);
            _hintStyle.fontSize  = 11;
            _hintStyle.alignment = TextAnchor.MiddleCenter;
            _hintStyle.normal.textColor = new Color(0.5f, 0.5f, 0.5f);
        }

        void OnGUI()
        {
            // Always draw the selected item indicator in the top-left corner
            DrawSelectedItemHUD();

            if (!_open || _inv == null) return;
            InitStyles();

            List<InventoryStack> stacks = _inv.stacks;

            float panelH = HEADER + Mathf.Max(stacks.Count, 1) * (ROW_H + 4f) + FOOTER + 12f;
            float px = (Screen.width  - PANEL_W) * 0.5f;
            float py = (Screen.height - panelH)  * 0.5f;
            Rect panel = new Rect(px, py, PANEL_W, panelH);

            GUI.Box(panel, "", _panelStyle);

            // Title
            GUI.Label(new Rect(px, py + 10f, PANEL_W, 26f), "— INVENTORY —", _titleStyle);

            float rowY = py + HEADER;

            if (stacks.Count == 0)
            {
                GUIStyle empty = new GUIStyle(_hintStyle);
                empty.fontSize = 13;
                GUI.Label(new Rect(px + 12, rowY, PANEL_W - 24, ROW_H), "Empty", empty);
                rowY += ROW_H + 4f;
            }
            else
            {
                foreach (var stack in stacks)
                {
                    bool isSelected = _inv.selectedItem == stack.kind;
                    GUIStyle style  = isSelected ? _rowSelectedStyle : _rowStyle;

                    string label = isSelected
                        ? $"▶  {stack.displayName}   ×{stack.amount}   [selected]"
                        : $"    {stack.displayName}   ×{stack.amount}";

                    Rect rowRect = new Rect(px + 6, rowY, PANEL_W - 12, ROW_H);

                    if (GUI.Button(rowRect, label, style))
                    {
                        if (isSelected)
                            _inv.ClearSelectedItem();
                        else
                            _inv.SelectItem(stack.kind);
                    }

                    rowY += ROW_H + 4f;
                }
            }

            // Footer hint
            string selected = _inv.HasSelectedItem()
                ? $"Selected: {_inv.GetSelectedItemName()}  —  look at an object and press E"
                : "Click an item to select it, then press E on a world object";

            GUI.Label(new Rect(px, rowY + 4f, PANEL_W, 20f), selected, _hintStyle);
            GUI.Label(new Rect(px, rowY + 18f, PANEL_W, 20f), "[Tab] or [Esc] to close", _hintStyle);
        }

        // Small persistent HUD in the top-left
        void DrawSelectedItemHUD()
        {
            if (_inv == null || !_inv.HasSelectedItem()) return;

            GUIStyle s = new GUIStyle(GUI.skin.label);
            s.fontSize = 13;
            s.normal.textColor = new Color(0.6f, 1f, 0.6f);
            GUI.Label(new Rect(10, 10, 340f, 22f),
                $"[Selected]  {_inv.GetSelectedItemName()}   (Tab = inventory  |  0 = deselect)", s);
        }

        static Texture2D MakeTex(int w, int h, Color col)
        {
            Color[] px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = col;
            Texture2D t = new Texture2D(w, h);
            t.SetPixels(px);
            t.Apply();
            return t;
        }
    }
}
