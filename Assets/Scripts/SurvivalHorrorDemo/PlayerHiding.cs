using UnityEngine;

// Tracks whether the player is hiding inside a locker. While hiding, movement/look
// are disabled and the player is teleported to the locker's hide point. Enemies read
// the static PlayerIsHiding flag and stop chasing (see EnemyBase).
//
// INSPECTOR: attach to the Player (same GameObject as SimpleFPSController).
namespace SurvivalHorrorDemo
{
    public class PlayerHiding : MonoBehaviour
    {
        public bool         IsHiding      { get; private set; }
        public HidingLocker CurrentLocker { get; private set; }

        // Global flag enemies check without needing a reference.
        public static bool PlayerIsHiding { get; private set; }

        [Tooltip("Key to leave the locker (E also works via the locker interaction).")]
        public KeyCode exitKey = KeyCode.Escape;

        SimpleFPSController _fps;
        CharacterController _cc;
        int _enterFrame = -1; // prevents the entering E press from also exiting

        void Awake()
        {
            _fps = GetComponent<SimpleFPSController>() ?? GetComponentInParent<SimpleFPSController>();
            _cc  = GetComponent<CharacterController>() ?? GetComponentInParent<CharacterController>();
        }

        void Update()
        {
            // E or the configured exit key (Esc) leaves the locker. The locker's own
            // interaction can't be raycast reliably from inside, so handle it here.
            // Skip the frame we entered on, so the entering E press doesn't also exit.
            if (IsHiding && Time.frameCount != _enterFrame &&
                (Input.GetKeyDown(exitKey) || Input.GetKeyDown(KeyCode.E)))
                ExitLocker();
        }

        void OnDisable()
        {
            // Safety: never leave the world stuck in the hidden state.
            if (IsHiding) PlayerIsHiding = false;
        }

        public void EnterLocker(HidingLocker locker)
        {
            if (IsHiding || locker == null) return;

            IsHiding       = true;
            PlayerIsHiding = true;
            CurrentLocker  = locker;
            _enterFrame    = Time.frameCount;

            // Freeze the controller, then teleport (CC must be disabled to move transform).
            if (_fps != null) _fps.enabled = false;
            if (_cc  != null) _cc.enabled  = false;

            Teleport(locker.HidePosition);
            Debug.Log("[Hiding] Entered locker.");
            SimpleTextUI.Instance?.ShowMessage("You hide inside the locker. (Esc/E to exit)", 2.5f);
        }

        public void ExitLocker()
        {
            if (!IsHiding) return;

            HidingLocker locker = CurrentLocker;
            if (locker != null) Teleport(locker.ExitPosition);

            // Re-enable controller AFTER the transform is synced so it doesn't
            // depenetrate from stale geometry and fling the player through the floor.
            if (_cc  != null) _cc.enabled  = true;
            if (_fps != null) { _fps.enabled = true; _fps.ResetFallVelocity(); }

            IsHiding       = false;
            PlayerIsHiding = false;
            if (locker != null) locker.SetOccupied(false);
            CurrentLocker = null;

            // Restore cursor lock (Esc may have unlocked it)
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible   = false;

            Debug.Log("[Hiding] Left locker.");
            SimpleTextUI.Instance?.ShowMessage("You leave the locker.", 2f);
        }

        // Safe teleport while the CharacterController is disabled. Guards against a
        // mis-configured hide/exit point that would drop the player below the world.
        void Teleport(Vector3 pos)
        {
            if (pos.y < -0.5f)
            {
                Debug.LogWarning($"[Hiding] Target {pos} is below the floor — clamping Y to 0.1. " +
                                 "Check the locker's HidePoint/ExitPoint.");
                pos.y = 0.1f;
            }
            transform.position = pos;
            Physics.SyncTransforms(); // make the physics state match before re-enabling the CC
        }
    }
}
