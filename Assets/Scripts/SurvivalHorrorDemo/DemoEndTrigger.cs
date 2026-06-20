using UnityEngine;

// Place a trigger collider on the vent exit or final escape point.
// When the Player enters, show the demo end screen.
// INSPECTOR SETUP:
//   - Collider must have Is Trigger = true.
//   - Tag Player as "Player".
//   - pauseOnEnd: true = Time.timeScale = 0 after message
namespace SurvivalHorrorDemo
{
    public class DemoEndTrigger : MonoBehaviour
    {
        [Header("Settings")]
        public bool pauseOnEnd = true;
        public bool disablePlayerOnEnd = true;

        bool _triggered = false;

        void OnTriggerEnter(Collider other)
        {
            if (_triggered || !other.CompareTag("Player")) return;
            _triggered = true;
            TriggerEnd(other.gameObject);
        }

        void TriggerEnd(GameObject player)
        {
            Debug.Log("[DemoEnd] Demo complete.");

            const string endText =
                "You crawl through the ventilation shaft as the sector collapses behind you.\n\n" +
                "Containment failed.\n" +
                "No survivors are to leave the zone.\n\n" +
                "— DEMO END —";

            SimpleTextUI.Instance?.ShowNote("DEMO END", endText);

            if (disablePlayerOnEnd)
            {
                SimpleFPSController fps = player.GetComponentInParent<SimpleFPSController>();
                if (fps == null) fps = player.GetComponent<SimpleFPSController>();
                if (fps != null) fps.enabled = false;
            }

            if (pauseOnEnd) Time.timeScale = 0f;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
