using UnityEngine;

// Attach to Player (or its Camera child).
// Raycasts forward from the camera; press E to interact.
// Checks IItemReceiver first (RE2-style item usage), then IInteractable.
// INSPECTOR SETUP:
//   - Assign playerCamera (the Camera child).
//   - interactionDistance default 2.5.
//   - interactionMask can remain Everything.
namespace SurvivalHorrorDemo
{
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("References")]
        public Camera playerCamera;         // Drag camera here; auto-detected if null.

        [Header("Settings")]
        public float interactionDistance = 2.5f;
        public LayerMask interactionMask = ~0; // Everything by default

        // Runtime
        PlayerInventory _inventory;
        string _currentPrompt = "";
        GUIStyle _promptStyle;

        void Awake()
        {
            _inventory = GetComponentInParent<PlayerInventory>();
            if (_inventory == null) _inventory = FindFirstObjectByType<PlayerInventory>();

            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
            if (playerCamera == null) playerCamera = Camera.main;
        }

        void Update()
        {
            _currentPrompt = "";

            if (playerCamera == null) return;

            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            if (!Physics.Raycast(ray, out RaycastHit hit, interactionDistance, interactionMask)) return;

            // Check hit object and its parents — supports DoorRoot > DoorPivot > DoorMesh hierarchy
            GameObject target = hit.collider.gameObject;
            IItemReceiver receiver    = target.GetComponentInParent<IItemReceiver>();
            IInteractable interactable = target.GetComponentInParent<IInteractable>();

            bool hasSelected = _inventory != null && _inventory.HasSelectedItem();
            ItemKind selected = hasSelected ? _inventory.GetSelectedItemKind() : ItemKind.None;

            // Build prompt
            if (hasSelected && receiver != null)
                _currentPrompt = receiver.GetUsePrompt(selected);
            else if (interactable != null)
                _currentPrompt = interactable.GetPrompt();

            // Press E
            if (Input.GetKeyDown(KeyCode.E))
            {
                // Close any open UI overlay first
                if (DocumentViewerUI.Instance != null && DocumentViewerUI.Instance.IsOpen)
                {
                    DocumentViewerUI.Instance.Close();
                    return;
                }
                if (SimpleTextUI.Instance != null && SimpleTextUI.Instance.IsShowing)
                {
                    SimpleTextUI.Instance.Hide();
                    return;
                }

                // Priority: selected item + receiver first
                if (hasSelected && receiver != null)
                {
                    if (receiver.CanReceiveItem(selected, _inventory))
                        receiver.ReceiveItem(selected, gameObject);
                    else
                        SimpleTextUI.Instance?.ShowMessage("That does not work here.", 2f);
                    return;
                }

                // Normal interaction
                if (interactable != null)
                {
                    interactable.Interact(gameObject);
                    return;
                }
            }
        }

        void OnGUI()
        {
            if (string.IsNullOrEmpty(_currentPrompt)) return;

            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.label);
                _promptStyle.fontSize = 22;
                _promptStyle.fontStyle = FontStyle.Bold;
                _promptStyle.alignment = TextAnchor.MiddleCenter;
                _promptStyle.normal.textColor = Color.white;
            }

            float w = 560f;
            float h = 40f;
            float x = (Screen.width - w) * 0.5f;
            float y = Screen.height * 0.62f;
            // Dark background strip
            GUI.color = new Color(0, 0, 0, 0.55f);
            GUI.DrawTexture(new Rect(x - 8, y - 2, w + 16, h + 4), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(x, y, w, h), $"[E] {_currentPrompt}", _promptStyle);
        }
    }
}
