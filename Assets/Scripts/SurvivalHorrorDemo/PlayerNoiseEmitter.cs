using UnityEngine;

// Emits player noise into the global NoiseEventSystem (which BlindSoundEnemy subscribes to).
// Attach to Player. Called by SimpleFPSController (sprint), PlayerWeapons (axe/gun),
// GlassShards, etc. Crouching silences footsteps.
namespace SurvivalHorrorDemo
{
    public class PlayerNoiseEmitter : MonoBehaviour
    {
        [Header("Noise Radii")]
        public float sprintNoiseRadius = 8f;
        public float axeNoiseRadius    = 12f;
        public float pistolNoiseRadius = 30f;

        // Runtime
        bool _moving;
        bool _sprinting;
        bool _crouching;

        SimpleFPSController _fps;

        void Awake()
        {
            _fps = GetComponent<SimpleFPSController>();
            if (_fps == null) _fps = GetComponentInParent<SimpleFPSController>();
        }

        public void SetMoving(bool moving, bool sprinting, bool crouching = false)
        {
            _moving    = moving;
            _sprinting = sprinting;
            _crouching = crouching;
        }

        // Called by PlayerWeapons
        public void EmitAxeNoise() =>
            NoiseEventSystem.Emit(transform.position, axeNoiseRadius, NoiseType.AxeHit, gameObject);
        public void EmitGunNoise() =>
            NoiseEventSystem.Emit(transform.position, pistolNoiseRadius, NoiseType.Gunshot, gameObject);

        // Generic environmental noise (broken glass, knocked-over objects, etc.).
        // Fires regardless of crouch — used by GlassShards.
        public void EmitNoise(float radius) =>
            NoiseEventSystem.Emit(transform.position, radius, NoiseType.Generic, gameObject);
        public void EmitNoise(float radius, NoiseType type) =>
            NoiseEventSystem.Emit(transform.position, radius, type, gameObject);

        // Noise at an ARBITRARY world position (not the player's) — used by thrown bottles so
        // sound-hunting enemies investigate where the bottle landed, away from the player.
        public static void EmitNoiseAt(Vector3 worldPos, float radius) =>
            NoiseEventSystem.Emit(worldPos, radius, NoiseType.Generic, null);
        public static void EmitNoiseAt(Vector3 worldPos, float radius, NoiseType type) =>
            NoiseEventSystem.Emit(worldPos, radius, type, null);

        void Update()
        {
            if (_crouching) return;                 // crouch silences footsteps
            if (_sprinting)
                NoiseEventSystem.Emit(transform.position, sprintNoiseRadius, NoiseType.Sprint, gameObject);
        }
    }
}
