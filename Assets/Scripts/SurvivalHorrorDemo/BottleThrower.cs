using UnityEngine;

// Throw a glass bottle to make noise somewhere ELSE and lure sound-hunting enemies (the
// BlindSoundEnemy) off your path. Press the throw key (default F) to lob a bottle from the
// camera; it shatters on impact and emits noise AT THE LANDING POINT — not at you.
//
// This is the clearest expression of the "freedom" pillar: every blind-enemy encounter now
// has a non-violent option (distract and slip past) alongside fight or sneak.
//
// INSPECTOR: attach to the Player. Needs GlassBottle items in the inventory.
namespace SurvivalHorrorDemo
{
    public class BottleThrower : MonoBehaviour
    {
        [Header("Input")]
        public KeyCode throwKey = KeyCode.F;

        [Header("Throw")]
        public float throwForce = 12f;
        public float upwardBias = 2.5f;
        [Tooltip("Noise radius emitted when the bottle shatters on impact.")]
        public float shatterNoiseRadius = 15f;

        PlayerInventory _inv;
        Camera          _cam;

        void Awake()
        {
            _inv = GetComponent<PlayerInventory>() ?? GetComponentInParent<PlayerInventory>();
            _cam = GetComponentInChildren<Camera>();
            if (_cam == null) _cam = Camera.main;
        }

        void Update()
        {
            if (!Input.GetKeyDown(throwKey)) return;
            // Only during normal gameplay (cursor locked = not in a menu) and never while hidden.
            if (Cursor.lockState != CursorLockMode.Locked) return;
            if (PlayerHiding.PlayerIsHiding) return;
            TryThrow();
        }

        void TryThrow()
        {
            if (_inv == null || !_inv.HasItem(ItemKind.GlassBottle))
            {
                SimpleTextUI.Instance?.ShowMessage("No bottles to throw.", 1.5f);
                return;
            }
            _inv.ConsumeItem(ItemKind.GlassBottle, 1);
            SpawnBottle();
            SimpleTextUI.Instance?.ShowMessage(
                $"You hurl a bottle.  ({_inv.CountItem(ItemKind.GlassBottle)} left)", 1.5f);
        }

        void SpawnBottle()
        {
            if (_cam == null) return;

            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ThrownBottle";
            go.transform.position   = _cam.transform.position + _cam.transform.forward * 0.6f;
            go.transform.localScale = Vector3.one * 0.18f;

            var rend = go.GetComponent<Renderer>();
            if (rend != null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (sh != null)
                {
                    var m = new Material(sh);
                    Color c = new Color(0.4f, 0.65f, 0.4f, 1f); // bottle-glass green
                    m.color = c; m.SetColor("_BaseColor", c);
                    rend.sharedMaterial = m;
                }
            }

            // Don't let the bottle collide with the player who threw it.
            var col = go.GetComponent<Collider>();
            var cc  = GetComponent<CharacterController>(); // CharacterController IS a Collider
            if (col != null && cc != null) Physics.IgnoreCollision(col, cc);

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.4f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = _cam.transform.forward * throwForce + Vector3.up * upwardBias;

            var bottle = go.AddComponent<ThrownBottle>();
            bottle.noiseRadius = shatterNoiseRadius;
        }
    }
}
