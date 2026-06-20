using UnityEngine;

// A floor patch of broken glass. While the player moves across it, it crunches and
// broadcasts noise to nearby BlindSoundEnemies — EVEN while crouching, so it defeats
// the usual crouch-silence stealth. Routing around it is the safe option.
//
// Uses OnTriggerEnter/Exit + an Update poll (same pattern as ToxicGasVolume, which is
// proven to work with the player's CharacterController in this project).
//
// SETUP (builder): attach to a thin floor cube. The collider is made a trigger here.
namespace SurvivalHorrorDemo
{
    public class GlassShards : MonoBehaviour
    {
        [Header("Noise")]
        [Tooltip("How far the crunch is heard by blind enemies (metres).")]
        public float noiseRadius = 9f;
        [Tooltip("Seconds between crunch noise pulses while moving on the glass.")]
        public float crunchInterval = 0.45f;

        bool  _playerInside;
        float _timer;
        SimpleFPSController _fps;
        PlayerNoiseEmitter  _noise;

        void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            _fps   = other.GetComponentInParent<SimpleFPSController>() ?? other.GetComponent<SimpleFPSController>();
            _noise = other.GetComponentInParent<PlayerNoiseEmitter>()  ?? other.GetComponent<PlayerNoiseEmitter>();
            _playerInside = true;

            // Immediate crunch the moment you step on it — even crouched and even if you then
            // hold still. Crouching never muffles glass; that's the whole point.
            if (_noise != null) _noise.EmitNoise(noiseRadius);
            _timer = crunchInterval;
        }

        void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player")) _playerInside = false;
        }

        void Update()
        {
            if (!_playerInside || _fps == null) return;

            // Only crunch while actually moving across the shards.
            if (!_fps.IsMoving) { _timer = 0f; return; }

            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = crunchInterval;

            // Glass is loud regardless of crouch — that's the whole point.
            if (_noise != null) _noise.EmitNoise(noiseRadius);
        }
    }
}
