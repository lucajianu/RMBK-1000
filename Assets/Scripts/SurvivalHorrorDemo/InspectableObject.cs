using UnityEngine;

// Attach to any world object that shows a text when inspected (dead bodies, posters, signs).
// INSPECTOR SETUP:
//   - prompt: text shown in HUD (e.g. "Inspect soldier")
//   - inspectionText: the text displayed when interacted with
//   - canOnlyInspectOnce: true = disable after first look
namespace SurvivalHorrorDemo
{
    public class InspectableObject : MonoBehaviour, IInteractable
    {
        [Header("Inspection")]
        public string prompt = "Inspect";
        [TextArea(2, 6)]
        public string inspectionText = "Nothing of note.";
        public bool canOnlyInspectOnce = false;

        bool _inspected = false;

        public string GetPrompt() => prompt;

        public void Interact(GameObject interactor)
        {
            if (canOnlyInspectOnce && _inspected) return;
            _inspected = true;

            Debug.Log($"[Inspect] {inspectionText}");
            SimpleTextUI.Instance?.ShowMessage(inspectionText, 4f);
        }
    }
}
