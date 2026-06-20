using UnityEngine;

// Proximity radio that detects nearby enemies. Works when PlayerEquipment.RadioDetectorOn is true.
// Outputs text alerts via SimpleTextUI. No audio required.
// INSPECTOR SETUP:
//   - Attach to Player.
//   - Requires PlayerEquipment and PlayerInventory on same (or parent) object.
//   - maxDetectionDistance: range in metres
//   - alertInterval: how often to display a reading (seconds)
namespace SurvivalHorrorDemo
{
    public class RadioDetector : MonoBehaviour
    {
        [Header("Detection")]
        public float maxDetectionDistance = 20f;
        public float alertInterval = 2f;

        [Header("Thresholds")]
        public float dangerCloseDistance = 4f;
        public float nearbyDistance = 8f;

        // Runtime
        PlayerEquipment _equipment;
        PlayerInventory _inv;
        float _timer = 0f;

        void Awake()
        {
            _equipment = GetComponent<PlayerEquipment>();
            if (_equipment == null) _equipment = GetComponentInParent<PlayerEquipment>();
            _inv = GetComponent<PlayerInventory>();
            if (_inv == null) _inv = GetComponentInParent<PlayerInventory>();
        }

        void Update()
        {
            if (_equipment == null || !_equipment.RadioDetectorOn) return;
            if (_inv == null || !_inv.HasItem(ItemKind.RadioDetector)) return;

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = alertInterval;

            EnemyBase nearest = EnemyRegistry.GetNearest(transform.position, maxDetectionDistance);
            if (nearest == null)
            {
                Debug.Log("[Radio] No signal.");
                return;
            }

            float dist = Vector3.Distance(transform.position, nearest.transform.position);
            string signal;
            if (dist <= dangerCloseDistance)
                signal = "Radio: DANGER CLOSE";
            else if (dist <= nearbyDistance)
                signal = "Radio: movement nearby";
            else
                signal = "Radio: weak signal";

            Debug.Log($"[Radio] {signal} ({dist:0.0}m)");
            SimpleTextUI.Instance?.ShowMessage(signal, alertInterval * 0.9f);
        }
    }
}
