using UnityEngine;

// A patch of fire left by a fire grenade. Burns any enemy standing in it for a set time,
// then fades. Damages ENEMIES only (it's the player's weapon). Same procedural-disc +
// polled-overlap approach as AcidPool, plus a point light so it glows in the dark.
//
// Created by GrenadeProjectile (Fire kind); you don't place this by hand.
namespace SurvivalHorrorDemo
{
    public class FirePool : MonoBehaviour
    {
        public float damagePerSecond = 10f;
        public float duration        = 3f;
        public float radius          = 1.8f;

        float _life;
        float _tick;
        readonly Collider[] _buf = new Collider[24];

        public void Configure(float dps, float dur, float rad)
        {
            damagePerSecond = dps; duration = dur; radius = rad;
        }

        void Start()
        {
            transform.localScale = new Vector3(radius * 2f, 0.05f, radius * 2f);

            var rend = GetComponent<Renderer>();
            if (rend != null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (sh != null)
                {
                    var m = new Material(sh);
                    Color c = new Color(1f, 0.45f, 0.1f, 1f);
                    m.color = c; m.SetColor("_BaseColor", c);
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", c * 1.5f);
                    rend.sharedMaterial = m;
                }
            }

            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            // Glow so it lights the area.
            var lt = gameObject.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(1f, 0.5f, 0.15f);
            lt.range = radius * 2.5f;
            lt.intensity = 2f;
        }

        void Update()
        {
            _life += Time.deltaTime;
            if (_life >= duration) { Destroy(gameObject); return; }

            _tick -= Time.deltaTime;
            if (_tick > 0f) return;
            _tick = 1f; // one tick per second → damagePerSecond per burn tick

            int n = Physics.OverlapSphereNonAlloc(
                transform.position, radius, _buf, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var e = _buf[i].GetComponentInParent<EnemyBase>();
                if (e != null && !e.IsDead) e.TakeDamage(damagePerSecond, transform.position, gameObject);
            }
        }
    }
}
