using UnityEngine;

// ScriptableObject for notes, files, and documents.
// Create via: Assets > Create > SurvivalHorror > DocumentData
//
// Assign to a DocumentInteractable in the scene.
namespace SurvivalHorrorDemo
{
    [CreateAssetMenu(menuName = "SurvivalHorror/DocumentData", fileName = "NewDocument")]
    public class DocumentData : ScriptableObject
    {
        [Header("Document Content")]
        public string documentTitle = "UNTITLED DOCUMENT";
        public string documentId   = "DOC-001";

        [TextArea(5, 20)]
        public string documentBody = "...";

        [Header("Optional")]
        public Sprite documentImage;    // shown above text if assigned
        public bool   addToArchive = false; // reserved for future document log
    }
}
