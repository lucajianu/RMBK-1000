using UnityEngine;

// World object that opens the SCP-style DocumentViewerUI when the player presses E.
// Replaces NoteInteractable for full-page document display.
//
// INSPECTOR SETUP:
//   Option A: assign a DocumentData ScriptableObject (preferred).
//   Option B: fill in titleOverride + bodyOverride directly (quick setup).
//
// SCENE SETUP:
//   Any world object (cube, plane, etc.) → Add Component → DocumentInteractable
namespace SurvivalHorrorDemo
{
    public class DocumentInteractable : MonoBehaviour, IInteractable
    {
        [Header("Document (assign ScriptableObject OR fill overrides below)")]
        public DocumentData documentData;

        [Header("Inline Fallback (used if documentData is null)")]
        public string titleOverride = "UNTITLED";
        [TextArea(4, 12)]
        public string bodyOverride  = "...";

        [Header("Options")]
        public string interactPrompt   = "Read document";
        public bool   canOnlyReadOnce  = false;
        public bool   destroyAfterRead = false;

        bool _read;

        public string GetPrompt() => interactPrompt;

        public void Interact(GameObject interactor)
        {
            if (canOnlyReadOnce && _read) return;
            _read = true;

            DocumentViewerUI viewer = DocumentViewerUI.Instance;

            if (viewer == null)
            {
                // Fallback to SimpleTextUI note display
                string t = documentData != null ? documentData.documentTitle : titleOverride;
                string b = documentData != null ? documentData.documentBody  : bodyOverride;
                Debug.Log($"[Document] {t}: {b}");
                SimpleTextUI.Instance?.ShowNote(t, b);
            }
            else
            {
                if (documentData != null)
                    viewer.Open(documentData);
                else
                    viewer.Open(titleOverride, bodyOverride);
            }

            if (destroyAfterRead) Destroy(gameObject);
        }
    }
}
