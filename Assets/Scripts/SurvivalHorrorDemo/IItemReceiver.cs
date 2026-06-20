// Implement on world objects that accept a specific inventory item (RE2 / SCP style).
// PlayerInteractor checks this before calling IInteractable.Interact().
// Examples: KeycardReader, FuseBoxReceiver, GenericItemReceiver.
namespace SurvivalHorrorDemo
{
    public interface IItemReceiver
    {
        // Return true if this object can currently accept the given item kind.
        bool CanReceiveItem(ItemKind itemKind, PlayerInventory inventory);

        // Called when the player uses the selected item on this object.
        void ReceiveItem(ItemKind itemKind, UnityEngine.GameObject user);

        // Prompt shown when player has this item selected and looks at this object.
        string GetUsePrompt(ItemKind itemKind);
    }
}
