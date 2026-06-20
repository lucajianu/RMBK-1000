using UnityEngine;

// Attach to the Player GameObject.
// Handles player HP, death, and optional game-over UI.
// Implements IDamageable so enemies and hazards can call TakeDamage uniformly.
namespace SurvivalHorrorDemo
{
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [Header("Health")]
        public float maxHealth = 100f;
        public float currentHealth = 100f;
        [Tooltip("Developer mode: ignore all incoming damage.")]
        public bool godMode = false;

        [Header("Optional UI")]
        // Assign a UI GameObject to show on death (can be left null).
        public GameObject gameOverUI;
        [Tooltip("If a PlayerHUD is present it turns this off so HP isn't drawn twice.")]
        public bool showLegacyHud = true;

        public bool IsDead { get; private set; }

        // Simple GUI health display
        GUIStyle _hpStyle;
        bool _styleInit;

        void Start()
        {
            currentHealth = maxHealth;
        }

        public void TakeDamage(float amount, Vector3 hitPoint, GameObject attacker)
        {
            if (IsDead) return;
            if (godMode) return;
            currentHealth -= amount;
            currentHealth = Mathf.Clamp(currentHealth, 0f, maxHealth);
            Debug.Log($"[PlayerHealth] Took {amount} damage. HP: {currentHealth}/{maxHealth}");
            SimpleTextUI.Instance?.ShowMessage($"HP: {currentHealth:0}/{maxHealth:0}", 2f);
            if (currentHealth <= 0f) Kill();
        }

        public void Damage(float amount)
        {
            TakeDamage(amount, transform.position, null);
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            currentHealth = Mathf.Clamp(currentHealth + amount, 0f, maxHealth);
            Debug.Log($"[PlayerHealth] Healed {amount}. HP: {currentHealth}/{maxHealth}");
        }

        public void Kill()
        {
            if (IsDead) return;
            IsDead = true;
            currentHealth = 0f;
            Debug.Log("[PlayerHealth] You died.");

            if (gameOverUI != null) gameOverUI.SetActive(true);

            // Disable movement scripts
            var fps = GetComponent<SimpleFPSController>();
            if (fps != null) fps.enabled = false;

            // Show the game-over / restart screen (falls back to a text message if missing).
            var menu = FindFirstObjectByType<GameMenuManager>();
            if (menu != null) menu.ShowGameOver();
            else SimpleTextUI.Instance?.ShowMessage("YOU DIED", 0f);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void OnGUI()
        {
            if (!showLegacyHud) return; // PlayerHUD takes over when present

            if (!_styleInit)
            {
                _hpStyle = new GUIStyle(GUI.skin.label);
                _hpStyle.fontSize = 14;
                _hpStyle.normal.textColor = currentHealth < maxHealth * 0.3f
                    ? Color.red : new Color(0.7f, 1f, 0.7f);
                _styleInit = true;
            }
            // Update color each frame
            _hpStyle.normal.textColor = currentHealth < maxHealth * 0.3f
                ? Color.red : new Color(0.7f, 1f, 0.7f);

            GUI.Label(new Rect(10, Screen.height - 30f, 200f, 24f),
                $"HP: {currentHealth:0} / {maxHealth:0}", _hpStyle);
        }
    }
}
