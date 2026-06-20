using UnityEngine;

// A puddle of corrosive acid left by an AcidGlob. Damages the player over time while they
// stand in it, then fades and removes itself. Built procedurally (a flattened cylinder) so
// no prefab or art is required.
//
// Detection is a polled OverlapSphere (every 0.5s) rather than trigger events, so it works
// regardless of the player's collider setup — same robustness approach as ToxicGasVolume.
//
// Created by AcidGlob on impact; you don't place this by hand.
namespace SurvivalHorrorDemo
{
    public class AcidPool : MonoBehaviour
    {
        public float damagePerSecond = 7f;
        public float duration        = 5f;
        public float radius          = 1.4f;

        float _life;
        float _tick;
        readonly Collider[] _buf = new Collider[16];

        // Set parameters right after AddComponent (before Start runs).
        public void Configure(float dps, float dur, float rad)
        {
            damagePerSecond = dps; duration = dur; radius = rad;
        }

        void Start()
        {
            // Flatten into a thin disc of the right footprint (cylinder is 1 unit wide, 2 tall).
            transform.localScale = new Vector3(radius * 2f, 0.04f, radius * 2f);

            var rend = GetComponent<Renderer>();
            if (rend != null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (sh != null)
                {
                    var m = new Material(sh);
                    Color c = new Color(0.45f, 0.85f, 0.2f, 1f); // sickly acid green
                    m.color = c; m.SetColor("_BaseColor", c);
                    rend.sharedMaterial = m;
                }
            }

            // Trigger so it never physically blocks/pushes the player.
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        void Update()
        {
            _life += Time.deltaTime;
            if (_life >= duration) { Destroy(gameObject); return; }

            _tick -= Time.deltaTime;
            if (_tick > 0f) return;
            _tick = 0.5f;

            int n = Physics.OverlapSphereNonAlloc(
                transform.position, radius, _buf, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (!_buf[i].CompareTag("Player")) continue;
                var ph = _buf[i].GetComponent<PlayerHealth>()
                      ?? _buf[i].GetComponentInParent<PlayerHealth>();
                if (ph != null)
                {
                    ph.Damage(damagePerSecond * 0.5f); // one tick = 0.5s of damage
                    SimpleTextUI.Instance?.ShowMessage("Acid burns! Get out of the puddle!", 1f);
                }
                break;
            }
        }
    }
}
