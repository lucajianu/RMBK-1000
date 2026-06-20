using UnityEngine;

// Makes ONLY the maze pitch dark. The rest of the map uses a normal, visible ambient; while
// the player's body is inside this volume, global ambient is dropped to near-black, and it's
// restored when they leave. Polled against the box bounds (like CrouchZone) so it self-corrects
// even on a teleport.
//
// INSPECTOR: put on an empty GameObject with a BoxCollider covering the maze interior.
namespace SurvivalHorrorDemo
{
    [RequireComponent(typeof(BoxCollider))]
    public class MazeDarknessZone : MonoBehaviour
    {
        [Tooltip("Normal map ambient (everywhere outside the maze).")]
        public Color litAmbient  = new Color(0.10f, 0.10f, 0.11f);
        [Tooltip("Maze ambient — near-black so night vision is required.")]
        public Color darkAmbient = new Color(0.008f, 0.008f, 0.012f);
        public float sampleHeight = 0.9f;

        BoxCollider _box;
        Transform   _playerT;
        bool        _inside;

        void Awake()
        {
            _box = GetComponent<BoxCollider>();
            if (_box != null) _box.isTrigger = true;
            // Make sure the map starts lit (not stuck on a previously-saved dark value).
            RenderSettings.ambientMode  = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = litAmbient;
        }

        void OnDisable()
        {
            // Never leave the world stuck dark.
            RenderSettings.ambientLight = litAmbient;
        }

        void Update()
        {
            if (_playerT == null)
            {
                var go = GameObject.FindWithTag("Player");
                if (go != null) _playerT = go.transform;
                if (_playerT == null || _box == null) return;
            }

            bool inside = _box.bounds.Contains(_playerT.position + Vector3.up * sampleHeight);
            if (inside != _inside)
            {
                _inside = inside;
                RenderSettings.ambientLight = inside ? darkAmbient : litAmbient;
            }
        }
    }
}
