using UnityEngine;

// Watches the spitter-gallery enemies. Once they're all dead, unlocks/opens the exit door.
// INSPECTOR:
//   enemies   — the gallery's spitters (builder fills this in)
//   exitDoor  — the SimpleDoor that opens when the room is cleared
namespace SurvivalHorrorDemo
{
    public class ShooterSectionManager : MonoBehaviour
    {
        public EnemyBase[] enemies;
        public SimpleDoor  exitDoor;
        [Tooltip("Show a 'cleared' message once when the last enemy dies.")]
        public bool announce = true;

        bool _cleared;

        void Update()
        {
            if (_cleared) return;

            // All enemies destroyed (null) or flagged dead?
            if (enemies != null)
                foreach (var e in enemies)
                    if (e != null && !e.IsDead) return;

            _cleared = true;
            if (announce)
                SimpleTextUI.Instance?.ShowMessage("Area cleared. The exit unlocks.", 3f);
            Debug.Log("[ShooterSectionManager] All spitters down — opening exit.");

            if (exitDoor != null) exitDoor.UnlockAndOpen();
            else Debug.LogWarning("[ShooterSectionManager] No exitDoor assigned.");
        }
    }
}
