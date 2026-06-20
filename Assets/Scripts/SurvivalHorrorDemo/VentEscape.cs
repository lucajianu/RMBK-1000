using UnityEngine;

// A crawl-space vent the player can use to escape. Interact (E) to be teleported to the
// linked exit point — blind enemies can't follow, so it's a reliable getaway/shortcut.
// Uses the same safe teleport pattern as PlayerHiding (disable CC → move → sync → enable).
//
// INSPECTOR:
//   exitPoint          — where the player comes out (builder creates + assigns it)
//   isOpen             — false blocks use
//   requiresAxeToOpen  — optional: must own an Axe to pry it open the first time
namespace SurvivalHorrorDemo
{
    public class VentEscape : MonoBehaviour, IInteractable
    {
        [Header("Link")]
        public Transform exitPoint;

        [Header("State")]
        public bool isOpen = true;
        public bool requiresAxeToOpen = false;

        public string GetPrompt()
        {
            if (!isOpen) return requiresAxeToOpen ? "Pry vent open (needs axe)" : "Vent (blocked)";
            return "Enter vent";
        }

        public void Interact(GameObject interactor)
        {
            if (!isOpen)
            {
                if (requiresAxeToOpen)
                {
                    var inv = interactor.GetComponentInParent<PlayerInventory>()
                           ?? FindFirstObjectByType<PlayerInventory>();
                    if (inv == null || !inv.HasItem(ItemKind.Axe))
                    {
                        SimpleTextUI.Instance?.ShowMessage("The vent cover is screwed shut. You need a tool.", 2.5f);
                        return;
                    }
                    isOpen = true;
                    SimpleTextUI.Instance?.ShowMessage("You pry the vent cover off.", 2f);
                }
                else
                {
                    SimpleTextUI.Instance?.ShowMessage("The vent is blocked.", 2f);
                    return;
                }
            }

            var fps = interactor.GetComponentInParent<SimpleFPSController>();
            var cc  = interactor.GetComponentInParent<CharacterController>();
            Transform playerT = fps != null ? fps.transform
                              : cc  != null ? cc.transform
                              : interactor.transform;

            Vector3 target = exitPoint != null
                ? exitPoint.position
                : transform.position + transform.forward * 2f + Vector3.up * 0.1f;
            if (target.y < -0.5f) target.y = 0.1f;

            if (fps != null) fps.enabled = false;
            if (cc  != null) cc.enabled  = false;
            playerT.position = target;
            Physics.SyncTransforms();
            if (cc  != null) cc.enabled  = true;
            if (fps != null) { fps.enabled = true; fps.ResetFallVelocity(); }

            SimpleTextUI.Instance?.ShowMessage("You crawl through the vent.", 2f);
            Debug.Log($"[VentEscape] '{name}' → moved player to {target}.");
        }
    }
}
