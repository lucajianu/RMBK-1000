using UnityEngine;

// Keycard access reader. Implements both IInteractable and IItemReceiver.
// Player selects a keycard from inventory, looks at this reader, presses E.
//
// INSPECTOR SETUP:
//   - requiredAccessLevel: 1/2/3 (KeycardLevel1/2/3 map to 1/2/3; KeycardGeneric = 1)
//   - linkedDoor: SimpleDoor to open on success
//   - requirePower / isPowered: if requirePower=true and isPowered=false, reader is dead
//   - consumeKeycard: true = keycard removed from inventory after use
//   - clearSelectedItemOnSuccess: clear inventory selection after success
namespace SurvivalHorrorDemo
{
    public class KeycardReader : MonoBehaviour, IInteractable, IItemReceiver
    {
        [Header("Access")]
        public int requiredAccessLevel = 1;

        [Header("Linked Door")]
        public SimpleDoor linkedDoor;

        [Header("Power")]
        public bool requirePower = false;
        public bool isPowered = true;

        [Header("Options")]
        public bool consumeKeycard = false;
        public bool clearSelectedItemOnSuccess = false;
        public bool oneTimeUse = true;

        bool _solved = false;

        // --- IInteractable ---

        public string GetPrompt() => _solved ? "Already unlocked" : "Keycard reader";

        public void Interact(GameObject interactor)
        {
            if (_solved) return;
            if (requirePower && !isPowered)
            { SimpleTextUI.Instance?.ShowMessage("The reader has no power.", 2f); return; }
            SimpleTextUI.Instance?.ShowMessage("A keycard reader. It needs an access card.", 2.5f);
        }

        // --- IItemReceiver ---

        public string GetUsePrompt(ItemKind itemKind)
        {
            if (!IsKeycard(itemKind)) return "Use item on reader";
            return $"Swipe {itemKind}";
        }

        public bool CanReceiveItem(ItemKind itemKind, PlayerInventory inventory)
        {
            if (_solved) return false;
            if (!IsKeycard(itemKind)) return false;
            if (requirePower && !isPowered) return false;
            return inventory != null && inventory.HasItem(itemKind);
        }

        public void ReceiveItem(ItemKind itemKind, GameObject user)
        {
            if (_solved) return;

            if (requirePower && !isPowered)
            { SimpleTextUI.Instance?.ShowMessage("The reader has no power.", 2f); return; }

            int level = GetAccessLevel(itemKind);
            PlayerInventory inv = user.GetComponentInParent<PlayerInventory>();
            if (inv == null) inv = FindFirstObjectByType<PlayerInventory>();

            if (level >= requiredAccessLevel)
            {
                Debug.Log("[KeycardReader] Access granted.");
                SimpleTextUI.Instance?.ShowMessage("Access granted.", 2f);

                if (consumeKeycard && inv != null) inv.ConsumeItem(itemKind, 1);
                if (clearSelectedItemOnSuccess && inv != null) inv.ClearSelectedItem();

                _solved = true;
                if (linkedDoor != null) linkedDoor.UnlockAndOpen();
                if (oneTimeUse) enabled = false;
            }
            else
            {
                Debug.Log("[KeycardReader] Access denied.");
                SimpleTextUI.Instance?.ShowMessage("Access denied.", 2f);
            }
        }

        // --- Helpers ---

        static bool IsKeycard(ItemKind kind) =>
            kind == ItemKind.KeycardLevel1 || kind == ItemKind.KeycardLevel2 ||
            kind == ItemKind.KeycardLevel3 || kind == ItemKind.KeycardGeneric;

        static int GetAccessLevel(ItemKind kind)
        {
            return kind switch
            {
                ItemKind.KeycardLevel1  => 1,
                ItemKind.KeycardGeneric => 1,
                ItemKind.KeycardLevel2  => 2,
                ItemKind.KeycardLevel3  => 3,
                _                       => 0
            };
        }
    }
}
