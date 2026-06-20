using UnityEngine;

// A low-ceiling volume (tunnel / vent / crawlspace). While the player's body is inside it,
// the player is forced to stay crouched and CANNOT stand up. This prevents the bug where
// standing inside a tight tunnel resized the CharacterController, and Unity's depenetration
// then ejected the player through the geometry ("teleported outside the map").
//
// Detection is done by POLLING the player's position against this box each frame, not by
// OnTrigger callbacks — so it's reliable for a CharacterController and self-corrects if the
// player teleports out (e.g. via a vent/locker): the moment they leave the box, the FPS
// controller's short hold timer expires and they can stand again.
//
// INSPECTOR: put on an empty GameObject with a BoxCollider sized to the tunnel interior.
// (The builder places these automatically over every crawlspace.)
namespace SurvivalHorrorDemo
{
    [RequireComponent(typeof(BoxCollider))]
    public class CrouchZone : MonoBehaviour
    {
        [Tooltip("Height above the player's feet to sample for the inside test (~chest).")]
        public float sampleHeight = 0.9f;

        BoxCollider         _box;
        SimpleFPSController _fps;
        Transform           _playerT;

        void Awake()
        {
            _box = GetComponent<BoxCollider>();
            if (_box != null) _box.isTrigger = true; // never physically block the player
        }

        void Update()
        {
            if (_fps == null)
            {
                var go = GameObject.FindWithTag("Player");
                if (go != null)
                {
                    _fps = go.GetComponent<SimpleFPSController>()
                        ?? go.GetComponentInParent<SimpleFPSController>();
                    _playerT = _fps != null ? _fps.transform : go.transform;
                }
                if (_fps == null || _box == null) return;
            }

            Vector3 sample = _playerT.position + Vector3.up * sampleHeight;
            if (_box.bounds.Contains(sample))
                _fps.NotifyInCrouchZone();
        }
    }
}
