using UnityEngine;

// Fuse box that requires N fuses to power a linked door.
// Supports both direct interaction (if player has all fuses) and
// item-by-item insertion (player selects Fuse from inventory then presses E).
//
// INSPECTOR SETUP:
//   - requiredFuses: total fuses needed (default 3)
//   - linkedDoor: SimpleDoor to open when all fuses inserted
//   - clearSelectedItemOnSuccess: optional
namespace SurvivalHorrorDemo
{
    public class FuseBoxReceiver : MonoBehaviour, IInteractable, IItemReceiver
    {
        [Header("Fuses")]
        public int requiredFuses = 3;
        public int insertedFuses = 0;

        [Header("Linked Door")]
        public SimpleDoor linkedDoor;

        [Header("Options")]
        public bool clearSelectedItemOnSuccess = true;
        [Tooltip("Destroy the door GameObject instead of sliding it open. " +
                 "Cleaner when the door blocks the passage even when 'open'.")]
        public bool destroyDoorOnActivate = false;

        bool _solved = false;

        // --- IInteractable ---

        public string GetPrompt()
        {
            if (_solved) return "Fuse box — powered";
            return $"Fuse box ({insertedFuses}/{requiredFuses} fuses)";
        }

        public void Interact(GameObject interactor)
        {
            if (_solved) return;
            PlayerInventory inv = interactor.GetComponentInParent<PlayerInventory>();
            if (inv == null) inv = FindFirstObjectByType<PlayerInventory>();

            int owned = inv != null ? inv.CountItem(ItemKind.Fuse) : 0;
            int needed = requiredFuses - insertedFuses;

            if (owned >= needed)
            {
                // Insert all at once
                if (inv != null) inv.ConsumeItem(ItemKind.Fuse, needed);
                insertedFuses = requiredFuses;
                Complete();
            }
            else
            {
                string msg = $"{requiredFuses} fuses are required. You have {owned}, need {needed} more.";
                SimpleTextUI.Instance?.ShowMessage(msg, 3f);
            }
        }

        // --- IItemReceiver ---

        public string GetUsePrompt(ItemKind itemKind) =>
            itemKind == ItemKind.Fuse ? $"Insert fuse ({insertedFuses}/{requiredFuses})" : "Use item";

        public bool CanReceiveItem(ItemKind itemKind, PlayerInventory inventory) =>
            !_solved && itemKind == ItemKind.Fuse && inventory != null && inventory.HasItem(ItemKind.Fuse);

        public void ReceiveItem(ItemKind itemKind, GameObject user)
        {
            if (_solved || itemKind != ItemKind.Fuse) return;

            PlayerInventory inv = user.GetComponentInParent<PlayerInventory>();
            if (inv == null) inv = FindFirstObjectByType<PlayerInventory>();
            if (inv == null || !inv.ConsumeItem(ItemKind.Fuse, 1)) return;

            insertedFuses++;
            Debug.Log($"[FuseBox] Fuse inserted. {insertedFuses}/{requiredFuses}");
            SimpleTextUI.Instance?.ShowMessage(
                insertedFuses < requiredFuses
                    ? $"Fuse inserted. ({insertedFuses}/{requiredFuses})"
                    : "The fuses lock into place. Somewhere beyond the wall, an old security door opens.", 3f);

            if (insertedFuses >= requiredFuses) Complete();

            if (clearSelectedItemOnSuccess && _solved && inv != null) inv.ClearSelectedItem();
        }

        void Complete()
        {
            _solved = true;
            Debug.Log("[FuseBox] All fuses inserted.");
            if (linkedDoor == null) return;

            if (destroyDoorOnActivate)
            {
                Debug.Log($"[FuseBox] Destroying door '{linkedDoor.name}'.");
                Destroy(linkedDoor.gameObject);
            }
            else
            {
                linkedDoor.UnlockAndOpen();
            }
        }
    }
}
