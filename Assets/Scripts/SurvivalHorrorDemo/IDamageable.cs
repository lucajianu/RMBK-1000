// Attach to any object that can receive damage: enemies, barricades, etc.
// PlayerHealth also implements this so enemies can damage the player uniformly.
namespace SurvivalHorrorDemo
{
    public interface IDamageable
    {
        void TakeDamage(float amount, UnityEngine.Vector3 hitPoint, UnityEngine.GameObject attacker);
    }
}
