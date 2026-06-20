using System.Collections.Generic;
using UnityEngine;

// A feedable corpse left when an enemy dies. Regular zombies (only) can detect and eat it to
// heal. Has a limited feed value and despawns after a while.
//
// Spawned by EnemyBase.Die(); you don't place this by hand.
namespace SurvivalHorrorDemo
{
    public class Corpse : MonoBehaviour
    {
        public static readonly List<Corpse> All = new List<Corpse>();

        public float feedValue = 50f;   // total HP it can give before it's used up
        public float lifetime  = 30f;   // despawns after this if not fully eaten

        float _age;

        void OnEnable()  { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() { All.Remove(this); }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age >= lifetime || feedValue <= 0f) Destroy(gameObject);
        }

        public bool Depleted => feedValue <= 0f;

        // Returns HP actually consumed (≤ requested, ≤ remaining).
        public float Consume(float amount)
        {
            float taken = Mathf.Min(amount, feedValue);
            feedValue -= taken;
            return taken;
        }
    }
}
