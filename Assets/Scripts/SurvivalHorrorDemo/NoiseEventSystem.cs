using System.Collections.Generic;
using UnityEngine;

// Global noise hub. Anything that makes a sound calls NoiseEventSystem.Emit(...); any
// component that "listens" (currently BlindSoundEnemy) implements INoiseListener and gets
// notified when a noise lands within its hearing radius.
//
// Pure static — no scene object required, survives between rooms. Listeners self-register
// in OnEnable / unregister in OnDisable, so there are never stale references in play.
namespace SurvivalHorrorDemo
{
    public enum NoiseType
    {
        SoftStep,
        Sprint,
        GlassStep,
        AxeHit,
        Gunshot,
        BottleBreak,
        MineExplosion,
        Generic
    }

    public struct NoiseEvent
    {
        public Vector3    position;
        public float      radius;
        public NoiseType  type;
        public GameObject source;

        public NoiseEvent(Vector3 position, float radius, NoiseType type, GameObject source)
        {
            this.position = position;
            this.radius   = radius;
            this.type     = type;
            this.source   = source;
        }
    }

    public interface INoiseListener
    {
        Vector3 ListenerPosition { get; }
        void OnNoiseHeard(NoiseEvent noise);
    }

    public static class NoiseEventSystem
    {
        static readonly List<INoiseListener> _listeners = new List<INoiseListener>();

        // Suggested default radii per type (used when a caller doesn't pass an explicit one).
        public static float DefaultRadius(NoiseType t) => t switch
        {
            NoiseType.SoftStep      => 2f,
            NoiseType.Sprint        => 8f,
            NoiseType.GlassStep     => 10f,
            NoiseType.AxeHit        => 12f,
            NoiseType.BottleBreak   => 15f,
            NoiseType.Gunshot       => 30f,
            NoiseType.MineExplosion => 35f,
            _                       => 5f,
        };

        public static void Register(INoiseListener l)
        {
            if (l != null && !_listeners.Contains(l)) _listeners.Add(l);
        }

        public static void Unregister(INoiseListener l) => _listeners.Remove(l);

        // Emit a noise. Every listener within `radius` of `position` is notified.
        public static void Emit(Vector3 position, float radius, NoiseType type, GameObject source = null)
        {
            var ev = new NoiseEvent(position, radius, type, source);
            for (int i = _listeners.Count - 1; i >= 0; i--)
            {
                INoiseListener l = _listeners[i];
                if (l == null) { _listeners.RemoveAt(i); continue; }
                if (Vector3.Distance(l.ListenerPosition, position) <= radius)
                    l.OnNoiseHeard(ev);
            }
        }

        // Emit using the type's default radius.
        public static void Emit(Vector3 position, NoiseType type, GameObject source = null)
            => Emit(position, DefaultRadius(type), type, source);
    }
}
