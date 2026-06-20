using UnityEngine;

// A locker the player can hide inside (RE/SCP style). Implements IInteractable so the
// player's interactor (E key) toggles hiding.
//
// SETUP:
//   LockerRoot  (this script + a collider)
//   ├── HidePoint   (empty Transform inside the locker — where the player stands)
//   └── ExitPoint   (empty Transform in front — where the player steps out)
//   Assign hidePoint / exitPoint. If left null, sensible fallbacks are used.
namespace SurvivalHorrorDemo
{
    public class HidingLocker : MonoBehaviour, IInteractable
    {
        [Header("Points")]
        public Transform hidePoint;
        public Transform exitPoint;

        [Header("State")]
        public bool occupied;

        // Fallbacks if the points aren't assigned.
        public Vector3 HidePosition => hidePoint != null ? hidePoint.position : transform.position;
        public Vector3 ExitPosition => exitPoint != null
            ? exitPoint.position
            : transform.position + transform.forward * 1.2f + Vector3.up * 0.1f;

        public string GetPrompt()
        {
            PlayerHiding hiding = FindFirstObjectByType<PlayerHiding>();
            if (hiding != null && hiding.IsHiding && hiding.CurrentLocker == this)
                return "Exit locker";
            return occupied ? "" : "Hide in locker";
        }

        public void Interact(GameObject interactor)
        {
            PlayerHiding hiding = interactor.GetComponent<PlayerHiding>()
                               ?? interactor.GetComponentInParent<PlayerHiding>()
                               ?? FindFirstObjectByType<PlayerHiding>();

            if (hiding == null)
            {
                Debug.LogWarning("[Locker] No PlayerHiding component found on the player.");
                return;
            }

            // Already hiding → only this locker can let them out.
            if (hiding.IsHiding)
            {
                if (hiding.CurrentLocker == this) hiding.ExitLocker();
                return;
            }

            if (occupied) return;
            SetOccupied(true);
            hiding.EnterLocker(this);
        }

        public void SetOccupied(bool value) => occupied = value;
    }
}
