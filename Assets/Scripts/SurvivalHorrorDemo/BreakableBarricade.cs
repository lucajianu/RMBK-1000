using UnityEngine;

// A destructible barricade (e.g. blocking a vent).
// Implements IDamageable. When health reaches 0, disables or swaps to destroyed version.
// INSPECTOR SETUP:
//   - maxHealth: HP before break (default 50)
//   - destroyedVersion: optional GameObject to show instead of destroying (can be null)
//   - onBreakPrompt: message shown when broken
namespace SurvivalHorrorDemo
{
    public class BreakableBarricade : MonoBehaviour, IDamageable, IInteractable
    {
        [Header("Health")]
        public float maxHealth = 50f;
        float _health;

        [Header("On Break")]
        public GameObject destroyedVersion;  // optional replacement
        [TextArea(1, 2)]
        public string onBreakMessage = "The boards splinter. The vent is open.";
        public string prompt = "Examine barricade";

        void Awake() => _health = maxHealth;

        public string GetPrompt() => prompt;

        public void Interact(GameObject interactor) =>
            SimpleTextUI.Instance?.ShowMessage("This is nailed shut. You need something heavy.", 2f);

        public void TakeDamage(float amount, Vector3 hitPoint, GameObject attacker)
        {
            _health -= amount;
            _health = Mathf.Max(0f, _health);
            Debug.Log($"[Barricade] HP: {_health}/{maxHealth}");
            if (_health <= 0f) Break();
        }

        void Break()
        {
            Debug.Log("[Barricade] Broken!");
            SimpleTextUI.Instance?.ShowMessage(onBreakMessage, 3f);

            if (destroyedVersion != null)
            {
                destroyedVersion.SetActive(true);
                gameObject.SetActive(false);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
