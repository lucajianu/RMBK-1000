using UnityEngine;

// A bottle in flight. On its first impact it SHATTERS: emits a noise event at the impact
// point (which BlindSoundEnemy investigates) and destroys itself. Damage is intentionally
// zero — this is a distraction tool, not a weapon.
//
// Spawned by BottleThrower; you don't place this by hand.
namespace SurvivalHorrorDemo
{
    public class ThrownBottle : MonoBehaviour
    {
        public float noiseRadius = 15f;
        [Tooltip("Safety net: shatter after this long even if it never hits anything solid.")]
        public float maxLifetime = 8f;

        bool  _shattered;
        float _age;

        void Update()
        {
            _age += Time.deltaTime;
            if (_age >= maxLifetime) Shatter();
        }

        void OnCollisionEnter(Collision _) => Shatter();

        void Shatter()
        {
            if (_shattered) return;
            _shattered = true;

            NoiseEventSystem.Emit(transform.position, noiseRadius, NoiseType.BottleBreak, gameObject);
            SimpleTextUI.Instance?.ShowMessage("Glass shatters in the distance.", 1.5f);
            Debug.Log($"[ThrownBottle] Shattered at {transform.position} (noise r={noiseRadius}).");
            Destroy(gameObject);
        }
    }
}
