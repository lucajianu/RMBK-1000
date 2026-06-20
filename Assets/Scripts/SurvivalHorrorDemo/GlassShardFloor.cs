using UnityEngine;

// A floor zone covered in broken glass. While the player is standing on it, it emits a
// GlassStep noise on a cooldown — regardless of crouch/walk/sprint — so sneaking across it
// betrays your position to sound-hunting enemies. Routes through NoiseEventSystem.
//
// INSPECTOR: put on a flat trigger cube laid on the floor. Collider is forced to trigger.
namespace SurvivalHorrorDemo
{
    [RequireComponent(typeof(Collider))]
    public class GlassShardFloor : MonoBehaviour
    {
        public float     noiseRadius = 10f;
        public float     cooldown    = 0.6f;
        public NoiseType noiseType   = NoiseType.GlassStep;

        bool       _inside;
        float      _timer;
        GameObject _player;

        void Awake()
        {
            var c = GetComponent<Collider>();
            if (c != null) c.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            _inside = true;
            _player = other.gameObject;
            _timer  = 0f; // crunch immediately on the first step
        }

        void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player")) _inside = false;
        }

        void Update()
        {
            if (!_inside) return;
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = cooldown;

            Vector3 pos = _player != null ? _player.transform.position : transform.position;
            NoiseEventSystem.Emit(pos, noiseRadius, noiseType, _player);
            Debug.Log("Glass shards crunch under your feet.");
        }
    }
}
