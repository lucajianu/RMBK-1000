using UnityEngine;

// Generic breakable object that can hide a secret. Take enough damage through the existing
// IDamageable system (axe light/heavy, pistol, shotgun) and it "breaks": swaps visuals,
// reveals hidden objects, toggles colliders, and shows a message. Inspect it (E) for a hint.
//
// Reusable — used for the Emil Varga portrait, but works for any breakable cache.
//
// The collider the weapons hit can live on this object OR on intactVisual (a child) — the
// weapon raycast does GetComponentInParent<IDamageable>, so either works.
namespace SurvivalHorrorDemo
{
    public class BreakableSecretObject : MonoBehaviour, IDamageable, IInteractable
    {
        [Header("Health")]
        public float maxHealth = 30f;
        public float currentHealth;
        public bool  broken;

        [Header("Visuals (optional)")]
        public GameObject intactVisual;
        public GameObject brokenVisual;

        [Header("Reveal on break")]
        public GameObject[] objectsToReveal;
        public Collider[]   collidersToDisableOnBreak;
        public Collider[]   collidersToEnableOnBreak;
        public bool revealObjectsOnBreak = true;

        [Header("Damage rules")]
        [Tooltip("If BOTH are false the object is indestructible. (The damage system doesn't " +
                 "report the weapon type, so these act as an overall 'can be damaged' gate.)")]
        public bool canBeBrokenByAxe     = true;
        public bool canBeBrokenByBullets = true;

        [Header("Messages")]
        public string prompt = "Examine";
        [TextArea(2,6)] public string inspectMessage = "The portrait does not sit flush against the wall.";
        public string damagedMessage = "The old frame cracks under the impact.";
        public string brokenMessage  = "The frame falls away. Something was hidden behind it.";
        public float  inspectDuration = 5f;

        void Awake()
        {
            currentHealth = maxHealth;
            // Hidden objects start inactive (defensive; the builder also sets this).
            if (objectsToReveal != null)
                foreach (var o in objectsToReveal) if (o != null) o.SetActive(false);
            if (brokenVisual != null) brokenVisual.SetActive(false);
        }

        // ── IInteractable ───────────────────────────────────────────────────
        public string GetPrompt() => broken ? "" : prompt;

        public void Interact(GameObject interactor)
        {
            if (broken) return;
            Msg(inspectMessage, inspectDuration);
        }

        // ── IDamageable ─────────────────────────────────────────────────────
        public void TakeDamage(float amount, Vector3 hitPoint, GameObject attacker)
        {
            if (broken) return;
            if (!canBeBrokenByAxe && !canBeBrokenByBullets) return; // indestructible

            currentHealth -= amount;
            if (currentHealth <= 0f) { Break(); return; }
            if (!string.IsNullOrEmpty(damagedMessage)) Msg(damagedMessage, 2.5f);
        }

        public void Break()
        {
            if (broken) return;
            broken = true;

            if (intactVisual != null) intactVisual.SetActive(false);
            if (brokenVisual != null) brokenVisual.SetActive(true);

            if (revealObjectsOnBreak && objectsToReveal != null)
                foreach (var o in objectsToReveal) if (o != null) o.SetActive(true);

            if (collidersToDisableOnBreak != null)
                foreach (var c in collidersToDisableOnBreak) if (c != null) c.enabled = false;
            if (collidersToEnableOnBreak != null)
                foreach (var c in collidersToEnableOnBreak) if (c != null) c.enabled = true;

            if (!string.IsNullOrEmpty(brokenMessage)) Msg(brokenMessage, 3.5f);
        }

        // Short message → InGameMessageUI (preferred) → SimpleTextUI → Debug.Log (fallback).
        static void Msg(string text, float dur)
        {
            if (InGameMessageUI.Instance != null) InGameMessageUI.Instance.ShowMessage(text, dur);
            else if (SimpleTextUI.Instance != null) SimpleTextUI.Instance.ShowMessage(text, dur);
            else Debug.Log("[Breakable] " + text);
        }
    }
}
