using UnityEngine;

// ScriptableObject asset representing an item type.
// Create via Assets > Create > SurvivalHorror > ItemData.
// Assign to PickupItem components in the scene.
namespace SurvivalHorrorDemo
{
    [CreateAssetMenu(menuName = "SurvivalHorror/ItemData", fileName = "NewItemData")]
    public class ItemData : ScriptableObject
    {
        [Header("Item Identity")]
        public string displayName = "Unknown Item";
        public ItemKind itemKind = ItemKind.None;
        [TextArea(2, 4)]
        public string description = "";

        [Header("Stacking")]
        public bool canStack = false;
        public int maxStack = 1;

        [Header("Keycard")]
        // 0 = not a keycard. 1/2/3 = access level.
        public int accessLevel = 0;

        [Header("Future Grid Inventory (reserved, not used yet)")]
        public int gridWidth = 1;
        public int gridHeight = 1;

        [Header("Optional Visuals")]
        public Sprite icon;
        public GameObject worldPrefab; // optional placeholder reference
    }
}
