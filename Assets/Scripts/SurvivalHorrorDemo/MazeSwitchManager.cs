using UnityEngine;

// Tracks the maze switches. When all are activated, unlocks/opens the linked exit door.
// INSPECTOR:
//   switches            — every MazeSwitch that must be turned on
//   linkedExitDoor      — the SimpleDoor to open
//   openDoorAutomatically — true: UnlockAndOpen; false: just Unlock (player opens it)
namespace SurvivalHorrorDemo
{
    public class MazeSwitchManager : MonoBehaviour
    {
        public MazeSwitch[] switches;
        public SimpleDoor   linkedExitDoor;
        [Tooltip("Fallback: resolve the exit door by name at runtime if the reference is lost.")]
        public string       linkedExitDoorName = "MazeExitDoor";
        public bool         openDoorAutomatically = true;

        bool _completed;

        // Runtime self-wiring — survives editor-build serialization quirks. If the Inspector
        // links got lost, find the switches and door ourselves and (re)bind everything.
        void Start()
        {
            if (switches == null || switches.Length == 0)
                switches = FindObjectsByType<MazeSwitch>(FindObjectsSortMode.None);

            if (switches != null)
                foreach (var s in switches)
                    if (s != null && s.manager == null) s.manager = this;

            if (linkedExitDoor == null && !string.IsNullOrEmpty(linkedExitDoorName))
            {
                var go = GameObject.Find(linkedExitDoorName);
                if (go != null) linkedExitDoor = go.GetComponent<SimpleDoor>();
            }

            Debug.Log($"[MazeSwitchManager] Ready: {Total} switches, door={(linkedExitDoor ? linkedExitDoor.name : "NONE")}.");
        }

        public int Total => switches != null ? switches.Length : 0;

        public int ActiveCount()
        {
            int n = 0;
            if (switches != null)
                foreach (var s in switches)
                    if (s != null && s.activated) n++;
            return n;
        }

        // Called by a MazeSwitch when it is activated.
        public void NotifyActivated(MazeSwitch s)
        {
            int on = ActiveCount(), total = Total;
            SimpleTextUI.Instance?.ShowMessage($"Switches activated: {on} / {total}", 2f);
            Debug.Log($"[MazeSwitchManager] {on}/{total} switches on.");

            if (_completed || total <= 0 || on < total) return;

            _completed = true;
            SimpleTextUI.Instance?.ShowMessage("All switches activated. Exit door unlocked.", 3f);

            if (linkedExitDoor != null)
            {
                if (openDoorAutomatically) linkedExitDoor.UnlockAndOpen();
                else                       linkedExitDoor.Unlock();
            }
            else Debug.LogWarning("[MazeSwitchManager] No linkedExitDoor assigned.");
        }
    }
}
