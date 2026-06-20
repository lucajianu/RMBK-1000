using UnityEngine;

// One-shot staged encounter: when the player enters, a low-HP regular zombie and a corpse are
// revealed, and the zombie immediately feeds on the corpse to heal (showcasing the mechanic).
// Activating it on a trigger (rather than at scene start) guarantees the player actually SEES
// the feeding, instead of it finishing before they arrive.
//
// INSPECTOR: put on a trigger BoxCollider at the room entrance. Assign the (initially inactive)
// zombie and corpse objects. The zombie should be a RegularZombie with a low startHealthFraction.
namespace SurvivalHorrorDemo
{
    [RequireComponent(typeof(BoxCollider))]
    public class CorpseFeedingEncounterTrigger : MonoBehaviour
    {
        public GameObject zombie;   // RegularZombie — starts inactive
        public GameObject corpse;   // feedable Corpse — starts inactive
        [TextArea] public string message = "Something is feeding on the body.";

        bool _fired;

        void Awake()
        {
            var c = GetComponent<BoxCollider>();
            if (c != null) c.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (_fired || !other.CompareTag("Player")) return;
            _fired = true;

            if (corpse != null) corpse.SetActive(true); // activate corpse first so it registers
            if (zombie != null) zombie.SetActive(true); // then the zombie finds it and feeds

            if (InGameMessageUI.Instance != null) InGameMessageUI.Instance.ShowMessage(message, 3.5f);
            else SimpleTextUI.Instance?.ShowMessage(message, 3.5f);
        }
    }
}
