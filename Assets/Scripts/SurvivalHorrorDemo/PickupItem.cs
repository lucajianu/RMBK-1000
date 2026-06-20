using UnityEngine;

// Place on any world object (cube etc.) to make it a collectible item.
// INSPECTOR SETUP:
//   - Assign itemData (ScriptableObject) OR set itemKind + displayName manually.
//   - Set amount.
//   - Optionally set a custom pickupMessage.
// The pickup prompt appears when the player looks at it.
namespace SurvivalHorrorDemo
{
    public class PickupItem : MonoBehaviour, IInteractable
    {
        [Header("Item (assign ItemData OR set kind manually)")]
        public ItemData itemData;          // ScriptableObject — preferred
        public ItemKind itemKind = ItemKind.None; // fallback if no ItemData
        public string displayName = "";

        [Header("Amount")]
        public int amount = 1;

        [Header("Pickup Message (leave empty for auto)")]
        [TextArea(1, 3)]
        public string pickupMessage = "";

        public string GetPrompt()
        {
            string name = GetDisplayName();
            return $"Pick up {name}";
        }

        public void Interact(GameObject interactor)
        {
            // Interactor is the camera child — climb to the player root to find the
            // same PlayerInventory instance that PlayerEquipment._inv points to.
            PlayerInventory inv = interactor.GetComponent<PlayerInventory>()
                               ?? interactor.GetComponentInParent<PlayerInventory>()
                               ?? FindFirstObjectByType<PlayerInventory>();
            if (inv == null) { Debug.Log("[PickupItem] No PlayerInventory found."); return; }

            ItemKind kind = itemData != null ? itemData.itemKind : itemKind;
            string name = GetDisplayName();

            if (kind == ItemKind.None) { Debug.Log("[PickupItem] ItemKind is None — assign itemData or set itemKind."); return; }

            // Check capacity before adding
            if (!inv.CanAddItem(kind))
            {
                SimpleTextUI.Instance?.ShowMessage("Inventory full! No room for this item.", 2.5f);
                return;
            }

            if (itemData != null) inv.AddItem(itemData, amount);
            else inv.AddItem(kind, amount, displayName);

            string msg = string.IsNullOrEmpty(pickupMessage) ? DefaultMessage(kind, name) : pickupMessage;
            Debug.Log($"[PickupItem] {msg}");
            SimpleTextUI.Instance?.ShowMessage(msg, 3f);

            Destroy(gameObject);
        }

        string GetDisplayName()
        {
            if (!string.IsNullOrEmpty(displayName)) return displayName;
            if (itemData != null && !string.IsNullOrEmpty(itemData.displayName)) return itemData.displayName;
            ItemKind kind = itemData != null ? itemData.itemKind : itemKind;
            return kind.ToString();
        }

        static string DefaultMessage(ItemKind kind, string name)
        {
            return kind switch
            {
                ItemKind.GasMask       => "You picked up an old military gas mask.",
                ItemKind.Fuse          => "You picked up a fuse.",
                ItemKind.Pistol        => "You picked up a worn Soviet military pistol.",
                ItemKind.Ammo9mm       => "You picked up 9mm ammunition.",
                ItemKind.RadioDetector => "You picked up a modified field radio. The screen is cracked, but it reacts to movement nearby.",
                ItemKind.HealthKit    => "You picked up a medical kit. Use it from the inventory to restore health.",
                ItemKind.StaminaPill  => "You picked up a stimulant pill. Use it to push past exhaustion — briefly.",
                ItemKind.GlassBottle  => "You picked up empty glass bottles. Throw one [F] to make noise and lure sound-hunting enemies away.",
                ItemKind.Silencer     => "A pistol suppressor. Craft [K] it with your pistol for a few silent shots before it wears out.",
                ItemKind.GrenadeLauncher => "A grenade launcher. Equip with [4]; press 4 again to switch grenade type.",
                ItemKind.Grenade      => "Standard grenades. Combine [K] with coolant or fuel to make freeze or fire grenades.",
                ItemKind.FreezeGrenade=> "Freeze grenades — freeze enemies solid for a few seconds.",
                ItemKind.FireGrenade  => "Fire grenades — leave a patch of flames that burns enemies.",
                ItemKind.Coolant      => "A coolant canister. Combine [K] with a grenade to make a freeze grenade.",
                ItemKind.Fuel         => "A fuel can. Powers the jetpack, or combine [K] with a grenade for an incendiary.",
                ItemKind.GunpowderA   => "Gunpowder (component A). Combine [K] with component B to make 9mm ammo.",
                ItemKind.GunpowderB   => "Gunpowder (component B). Combine [K] with component A to make 9mm ammo.",
                ItemKind.AmmoBox9mm   => "A 9mm ammo box. Use it from the inventory to unpack loose rounds.",
                ItemKind.SupplyToken  => "A requisition token. Spend these at the supply terminal.",
                ItemKind.KeycardLevel1 or ItemKind.KeycardLevel2
                    or ItemKind.KeycardLevel3 or ItemKind.KeycardGeneric
                                       => "You picked up a security keycard.",
                _                      => $"You picked up {name}."
            };
        }
    }
}
