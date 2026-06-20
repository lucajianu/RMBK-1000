using System.Collections.Generic;
using UnityEngine;

// Attach to Player. Manages item stacks, selected item, and debug HUD.
// Items stored as a serializable list so they appear in the Inspector.
namespace SurvivalHorrorDemo
{
    [System.Serializable]
    public class InventoryStack
    {
        public ItemKind kind = ItemKind.None;
        public int amount = 0;
        // Optional display name cache
        public string displayName = "";
    }

    public class PlayerInventory : MonoBehaviour
    {
        [Header("Inventory (read in Inspector at runtime)")]
        public List<InventoryStack> stacks = new List<InventoryStack>();

        [Header("Capacity")]
        [Tooltip("Max number of distinct item stacks. Stackable items (same kind) never exceed this.")]
        public int maxSlots = 12;

        [Header("Selected Item")]
        public ItemKind selectedItem = ItemKind.None;

        // --- Add / Remove ---

        public void AddItem(ItemKind kind, int amount = 1, string nameOverride = "")
        {
            if (kind == ItemKind.None) return;

            InventoryStack existing = stacks.Find(s => s.kind == kind);
            if (existing != null)
            {
                existing.amount += amount;
            }
            else
            {
                stacks.Add(new InventoryStack
                {
                    kind = kind,
                    amount = amount,
                    displayName = string.IsNullOrEmpty(nameOverride) ? kind.ToString() : nameOverride
                });
            }
            Debug.Log($"[Inventory] +{amount} {kind}. Total: {CountItem(kind)}");
        }

        public void AddItem(ItemData itemData, int amount = 1)
        {
            if (itemData == null) return;
            AddItem(itemData.itemKind, amount, itemData.displayName);
        }

        // Returns true if the item can be added (either stacks onto existing, or a free slot exists).
        public bool CanAddItem(ItemKind kind)
        {
            if (kind == ItemKind.None) return false;
            if (stacks.Find(s => s.kind == kind) != null) return true; // stacks — always allowed
            return stacks.Count < maxSlots;
        }

        public bool HasItem(ItemKind kind) => CountItem(kind) > 0;

        public int CountItem(ItemKind kind)
        {
            InventoryStack s = stacks.Find(x => x.kind == kind);
            return s != null ? s.amount : 0;
        }

        public bool ConsumeItem(ItemKind kind, int amount = 1)
        {
            InventoryStack s = stacks.Find(x => x.kind == kind);
            if (s == null || s.amount < amount) return false;
            s.amount -= amount;
            if (s.amount <= 0) stacks.Remove(s);
            // Clear selection if consumed
            if (selectedItem == kind && !HasItem(kind)) selectedItem = ItemKind.None;
            return true;
        }

        // --- Selection ---

        public void SelectItem(ItemKind kind)
        {
            if (!HasItem(kind)) { Debug.Log($"[Inventory] Cannot select {kind} — not in inventory."); return; }
            selectedItem = kind;
            Debug.Log($"[Inventory] Selected: {kind}");
            SimpleTextUI.Instance?.ShowMessage($"Selected: {GetSelectedItemName()}", 2f);
        }

        public void ClearSelectedItem()
        {
            selectedItem = ItemKind.None;
        }

        public bool HasSelectedItem() => selectedItem != ItemKind.None && HasItem(selectedItem);
        public ItemKind GetSelectedItemKind() => selectedItem;

        public string GetSelectedItemName()
        {
            if (selectedItem == ItemKind.None) return "None";
            InventoryStack s = stacks.Find(x => x.kind == selectedItem);
            return s != null && !string.IsNullOrEmpty(s.displayName) ? s.displayName : selectedItem.ToString();
        }

        // --- Debug Hotkeys ---

        void Update()
        {
            // I = print inventory
            if (Input.GetKeyDown(KeyCode.I)) PrintInventory();

            // (Key 4 is the grenade launcher — keycards are selected from the grid inventory.)
            // Alpha5 = select fuse
            if (Input.GetKeyDown(KeyCode.Alpha5) && HasItem(ItemKind.Fuse)) SelectItem(ItemKind.Fuse);
            // Alpha6 = select gas mask
            if (Input.GetKeyDown(KeyCode.Alpha6) && HasItem(ItemKind.GasMask)) SelectItem(ItemKind.GasMask);
            // Alpha0 = clear selection
            if (Input.GetKeyDown(KeyCode.Alpha0)) ClearSelectedItem();
        }

        void PrintInventory()
        {
            Debug.Log("[Inventory] === INVENTORY ===");
            if (stacks.Count == 0) { Debug.Log("[Inventory] Empty"); return; }
            foreach (var s in stacks)
                Debug.Log($"  {s.displayName} ({s.kind}): {s.amount}");
            Debug.Log($"  Selected: {selectedItem}");
        }

        // HUD display is handled by InventoryPanel (Tab key).
        // Hotkeys 4/5/6/0 still work as quick-select shortcuts.
    }
}
