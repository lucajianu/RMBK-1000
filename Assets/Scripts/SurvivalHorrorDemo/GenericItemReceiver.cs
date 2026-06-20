using UnityEngine;

// General-purpose item receiver for future puzzles.
// Accepts one specific ItemKind, optionally consumes it, then opens a door.
// INSPECTOR SETUP:
//   - requiredItem: which item kind is accepted
//   - linkedDoor: door to open on success
//   - consumeItem: true = item removed from inventory
//   - successMessage: shown on success
namespace SurvivalHorrorDemo
{
    public class GenericItemReceiver : MonoBehaviour, IInteractable, IItemReceiver
    {
        [Header("Settings")]
        public ItemKind requiredItem = ItemKind.None;
        public SimpleDoor linkedDoor;
        public bool consumeItem = true;
        public bool clearSelectedItemOnSuccess = false;

        [Header("Messages")]
        public string prompt = "Examine";
        [TextArea(1, 2)] public string idleMessage = "This requires a specific item.";
        [TextArea(1, 2)] public string successMessage = "It works.";

        bool _solved = false;

        public string GetPrompt() => _solved ? "Already used" : prompt;

        public void Interact(GameObject interactor)
        {
            if (_solved) return;
            SimpleTextUI.Instance?.ShowMessage(idleMessage, 2f);
        }

        public string GetUsePrompt(ItemKind itemKind) =>
            itemKind == requiredItem ? $"Use {itemKind}" : "Use item";

        public bool CanReceiveItem(ItemKind itemKind, PlayerInventory inventory) =>
            !_solved && itemKind == requiredItem && inventory != null && inventory.HasItem(requiredItem);

        public void ReceiveItem(ItemKind itemKind, GameObject user)
        {
            if (_solved || itemKind != requiredItem) return;

            PlayerInventory inv = user.GetComponentInParent<PlayerInventory>();
            if (inv == null) inv = FindFirstObjectByType<PlayerInventory>();

            if (consumeItem && inv != null) inv.ConsumeItem(requiredItem, 1);
            if (clearSelectedItemOnSuccess && inv != null) inv.ClearSelectedItem();

            _solved = true;
            Debug.Log($"[GenericItemReceiver] Success with {itemKind}.");
            SimpleTextUI.Instance?.ShowMessage(successMessage, 3f);
            if (linkedDoor != null) linkedDoor.UnlockAndOpen();
        }
    }
}
