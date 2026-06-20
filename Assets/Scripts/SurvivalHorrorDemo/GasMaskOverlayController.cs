using UnityEngine;
using UnityEngine.UI;

// Drives the full-screen gas-mask UI overlay (a Canvas Image). No orange tint, no OnGUI —
// just shows/hides a real UI image so you look through the mask. The image never blocks
// input (raycastTarget is forced false).
//
// INSPECTOR (the builder wires these automatically):
//   overlayRoot   — the GameObject to toggle (starts inactive)
//   overlayImage  — the full-screen UnityEngine.UI.Image
//   gasMaskSprite — the mask sprite (Art/UI/Gasmask.png imported as Sprite)
namespace SurvivalHorrorDemo
{
    public class GasMaskOverlayController : MonoBehaviour
    {
        public GameObject overlayRoot;
        public Image      overlayImage;
        public Sprite     gasMaskSprite;

        [Tooltip("1 = fully opaque (respects the PNG's alpha). Lower it if the lens is too " +
                 "solid to see through — makes the whole overlay translucent.")]
        [Range(0f, 1f)] public float overlayOpacity = 1f;

        void Awake()
        {
            if (overlayImage != null)
            {
                if (gasMaskSprite != null) overlayImage.sprite = gasMaskSprite;
                overlayImage.raycastTarget = false; // must not block clicks/interaction
                overlayImage.color = new Color(1f, 1f, 1f, overlayOpacity);
            }
            HideOverlay();
        }

        public void ShowOverlay()
        {
            if (overlayImage != null && gasMaskSprite != null && overlayImage.sprite == null)
                overlayImage.sprite = gasMaskSprite;
            if (overlayRoot != null) overlayRoot.SetActive(true);
        }

        public void HideOverlay()
        {
            if (overlayRoot != null) overlayRoot.SetActive(false);
        }

        public void SetEquipped(bool equipped)
        {
            if (equipped) ShowOverlay(); else HideOverlay();
        }
    }
}
