using UnityEngine;

// Handles wearable equipment: gas mask and radio detector.
// Press G to toggle gas mask. Press R to toggle radio detector.
// INSPECTOR SETUP:
//   - gasMaskOverlay: optional child GameObject to show when mask equipped (can be null)
//   - radioDetectorOverlay: optional child GameObject for radio visual (can be null)
//   - All logic works without overlays.
namespace SurvivalHorrorDemo
{
    public class PlayerEquipment : MonoBehaviour
    {
        [Header("Optional Visual Overlays (assign child GameObjects or leave null)")]
        public GameObject radioDetectorOverlay;

        [Header("Gas mask overlay (Canvas UI image)")]
        [Tooltip("Drives the full-screen gas-mask Image. Auto-found if left null.")]
        public GasMaskOverlayController gasMaskOverlayController;

        // State
        public bool GasMaskEquipped { get; private set; }
        public bool RadioDetectorOn { get; private set; }

        PlayerInventory _inv;
        bool _warnedNoOverlay;

        void Awake()
        {
            _inv = GetComponent<PlayerInventory>();
            if (_inv == null) _inv = GetComponentInParent<PlayerInventory>();

            if (gasMaskOverlayController == null)
                gasMaskOverlayController = FindFirstObjectByType<GasMaskOverlayController>();

            if (gasMaskOverlayController != null) gasMaskOverlayController.HideOverlay();
            if (radioDetectorOverlay != null) radioDetectorOverlay.SetActive(false);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.G)) ToggleGasMask();
            // R is now the pistol reload key. The motion tracker is raised by holding
            // Space (see MotionDetectorUI); ToggleRadioDetector() stays public for any
            // other caller but is no longer bound to a key here.
        }

        public void ToggleGasMask()
        {
            if (_inv == null || !_inv.HasItem(ItemKind.GasMask))
            {
                SimpleTextUI.Instance?.ShowMessage("You do not have a gas mask.", 2f);
                return;
            }

            GasMaskEquipped = !GasMaskEquipped;

            // Show/hide the real Canvas overlay image (no orange filter anymore).
            if (gasMaskOverlayController != null)
                gasMaskOverlayController.SetEquipped(GasMaskEquipped);
            else if (!_warnedNoOverlay)
            {
                Debug.LogWarning("[PlayerEquipment] No GasMaskOverlayController found — the mask " +
                                 "works but no overlay image is shown. Assign one in the Inspector.");
                _warnedNoOverlay = true;
            }

            SimpleTextUI.Instance?.ShowMessage(
                GasMaskEquipped ? "You put on the gas mask." : "You remove the gas mask.", 2f);
        }

        public void ToggleRadioDetector()
        {
            if (_inv == null || !_inv.HasItem(ItemKind.RadioDetector))
            {
                SimpleTextUI.Instance?.ShowMessage("You do not have the radio detector.", 2f);
                return;
            }

            RadioDetectorOn = !RadioDetectorOn;
            if (radioDetectorOverlay != null) radioDetectorOverlay.SetActive(RadioDetectorOn);

            SimpleTextUI.Instance?.ShowMessage(
                RadioDetectorOn ? "Radio detector on." : "Radio detector off.", 2f);
        }
    }
}
