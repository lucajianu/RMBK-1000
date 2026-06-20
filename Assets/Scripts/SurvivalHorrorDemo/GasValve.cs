using UnityEngine;

// Toggleable gas valve.
// Closing all valves → gas clears (door opens once, stays open).
// Re-opening ANY valve → gas releases again. Use to lure enemies into the gas room.
// INSPECTOR SETUP:
//   - manager: assign the GasValveManager in the scene
//   - optional visualTransform: rotated cosmetically when toggled
namespace SurvivalHorrorDemo
{
    public class GasValve : MonoBehaviour, IInteractable
    {
        [Header("References")]
        public GasValveManager manager;

        [Header("Settings")]
        public string prompt        = "Close valve";
        public string reopenWarning = "Re-open valve [RELEASES GAS]";
        public bool   isClosed      = false;

        [Header("Optional Visual")]
        public Transform visualTransform;

        public string GetPrompt() => isClosed ? reopenWarning : prompt;

        public void Interact(GameObject interactor)
        {
            isClosed = !isClosed;

            if (visualTransform != null)
                visualTransform.localRotation *= Quaternion.Euler(isClosed ? 90f : -90f, 0f, 0f);

            if (isClosed)
            {
                Debug.Log($"[GasValve] {name} closed.");
                SimpleTextUI.Instance?.ShowMessage("Valve closed.", 2f);
            }
            else
            {
                Debug.Log($"[GasValve] {name} re-opened — gas releasing!");
                SimpleTextUI.Instance?.ShowMessage("WARNING — toxic gas releasing!", 3f);
            }

            manager?.OnValveStateChanged();
        }
    }
}
