using UnityEngine;

// Monitors all GasValves continuously.
// All closed  → gas off, door opens once (stays open).
// Any re-opened → gas back on. Use to lure enemies into gas and kill them.
// INSPECTOR SETUP:
//   - valves:     drag all GasValve components here
//   - gasVolumes: drag all ToxicGasVolume components here
//   - linkedDoor: door that opens when gas is first cleared (stays open)
namespace SurvivalHorrorDemo
{
    public class GasValveManager : MonoBehaviour
    {
        [Header("Valves (assign all GasValve components)")]
        public GasValve[] valves;

        [Header("Gas Volumes")]
        public ToxicGasVolume[] gasVolumes;

        [Header("Optional door — opens once when gas first clears")]
        public SimpleDoor linkedDoor;

        bool _doorOpened = false;
        bool _gasActive  = true; // starts with gas on

        // Called by every GasValve on any toggle
        public void OnValveStateChanged()
        {
            if (AllClosed())
            {
                // First time all closed → open the door (one-shot)
                if (!_doorOpened)
                {
                    _doorOpened = true;
                    if (linkedDoor != null) linkedDoor.UnlockAndOpen();
                }
                SetGas(false);
            }
            else
            {
                SetGas(true);
            }
        }

        void SetGas(bool active)
        {
            if (_gasActive == active) return;
            _gasActive = active;

            if (active)
            {
                Debug.Log("[GasValveManager] Gas re-enabled.");
                foreach (var vol in gasVolumes) vol?.EnableGas();
            }
            else
            {
                Debug.Log("[GasValveManager] Gas cleared — air breathable.");
                SimpleTextUI.Instance?.ShowMessage("Gas cleared. The air is breathable again.", 4f);
                foreach (var vol in gasVolumes) vol?.DisableGas();
            }
        }

        bool AllClosed()
        {
            foreach (var v in valves)
                if (v != null && !v.isClosed) return false;
            return true;
        }

        // Keep old method name so existing serialized references don't break at runtime
        public void OnValveClosed(GasValve valve) => OnValveStateChanged();
    }
}
