using UnityEngine;

// Legacy note world object. Upgraded to use DocumentViewerUI if present.
// Falls back to SimpleTextUI.ShowNote if DocumentViewerUI is not in the scene.
// For new notes prefer DocumentInteractable + DocumentData ScriptableObject.
namespace SurvivalHorrorDemo
{
    public class NoteInteractable : MonoBehaviour, IInteractable
    {
        [Header("Note Content")]
        public string prompt   = "Read note";
        public string noteTitle = "Untitled";
        [TextArea(3, 12)]
        public string noteBody  = "...";

        [Header("Options")]
        public bool canOnlyReadOnce = false;
        public bool destroyOnRead   = false;

        bool _read;

        public string GetPrompt() => prompt;

        public void Interact(GameObject interactor)
        {
            if (canOnlyReadOnce && _read) return;
            _read = true;

            DocumentViewerUI viewer = DocumentViewerUI.Instance;
            if (viewer != null)
                viewer.Open(noteTitle, noteBody);
            else
                SimpleTextUI.Instance?.ShowNote(noteTitle, noteBody);

            Debug.Log($"[Note] {noteTitle}");

            if (destroyOnRead) Destroy(gameObject);
        }
    }
}
