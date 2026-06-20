using UnityEngine;

// Wall button that can open/close/toggle a linked SimpleDoor.
// INSPECTOR SETUP:
//   - linkedDoor: the door to control
//   - action: Open / Close / Toggle / UnlockAndOpen
//   - requirePower / isPowered: optionally make button dead until powered
namespace SurvivalHorrorDemo
{
    public class PushButton : MonoBehaviour, IInteractable
    {
        public enum ButtonAction { Open, Close, Toggle, UnlockAndOpen }

        [Header("References")]
        public SimpleDoor linkedDoor;

        [Header("Settings")]
        public ButtonAction action = ButtonAction.UnlockAndOpen;
        public string prompt = "Press button";
        public bool oneTimeUse = false;

        [Header("Power")]
        public bool requirePower = false;
        public bool isPowered = true;

        bool _used = false;

        public string GetPrompt() => prompt;

        public void Interact(GameObject interactor)
        {
            if (oneTimeUse && _used) return;

            if (requirePower && !isPowered)
            { SimpleTextUI.Instance?.ShowMessage("The button has no power.", 2f); return; }

            if (linkedDoor == null)
            { Debug.LogWarning("[PushButton] No linked door assigned."); return; }

            switch (action)
            {
                case ButtonAction.Open:          linkedDoor.Open();          break;
                case ButtonAction.Close:         linkedDoor.Close();         break;
                case ButtonAction.Toggle:        linkedDoor.Toggle();        break;
                case ButtonAction.UnlockAndOpen: linkedDoor.UnlockAndOpen(); break;
            }

            Debug.Log("[PushButton] Button pressed.");
            SimpleTextUI.Instance?.ShowMessage("Button pressed.", 1.5f);
            _used = true;
        }
    }
}
