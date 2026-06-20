using System.Collections.Generic;
using UnityEngine;

// Static registry of all active enemies. Used by RadioDetector.
// EnemyBase registers/unregisters itself automatically.
// No manual setup needed.
namespace SurvivalHorrorDemo
{
    public static class EnemyRegistry
    {
        static readonly List<EnemyBase> _active = new List<EnemyBase>();

        public static void Register(EnemyBase e)
        {
            if (!_active.Contains(e)) _active.Add(e);
        }

        public static void Unregister(EnemyBase e) => _active.Remove(e);

        public static IReadOnlyList<EnemyBase> All => _active;

        // Returns nearest living enemy or null.
        public static EnemyBase GetNearest(Vector3 pos, float maxDist)
        {
            EnemyBase nearest = null;
            float best = maxDist;
            foreach (var e in _active)
            {
                if (e == null || e.IsDead) continue;
                float d = Vector3.Distance(pos, e.transform.position);
                if (d < best) { best = d; nearest = e; }
            }
            return nearest;
        }
    }
}
