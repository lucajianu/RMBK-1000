using UnityEngine;

// Night vision goggles. Requires NightVisionGoggles item + Battery in inventory.
// Press N (or call Toggle()) to activate. Each battery lasts batteryLifeSeconds.
// When battery runs out, tries to consume next battery from inventory;
// if none left, deactivates automatically.
//
// SETUP: Added to Player by the builder automatically.
//        Goggles item + batteries are pickups in the Security Room (dark area).
namespace SurvivalHorrorDemo
{
    public class NightVisionDevice : MonoBehaviour
    {
        [Header("Input")]
        public KeyCode toggleKey = KeyCode.N;

        [Header("Battery")]
        public float batteryLifeSeconds = 30f;
        [Tooltip("Developer mode: never drain or require a battery.")]
        public bool infiniteBattery = false;

        [Header("NV Light Settings")]
        public float lightRange     = 18f;
        public float lightIntensity = 4f;
        public float lightAngle     = 85f;

        // Runtime
        bool _active;
        float _batteryTimeLeft;
        Light _nvLight;
        PlayerInventory _inv;
        SimpleFPSController _fps;

        // ── Lifecycle ─────────────────────────────────────────────────────

        void Awake()
        {
            _inv = GetComponent<PlayerInventory>() ?? GetComponentInParent<PlayerInventory>();
            _fps = GetComponent<SimpleFPSController>() ?? GetComponentInParent<SimpleFPSController>();
        }

        void Start()
        {
            // Find camera transform for attaching the NV spotlight
            Transform cam = _fps != null ? _fps.cameraTransform : null;
            if (cam == null)
            {
                var c = GetComponentInChildren<Camera>();
                if (c != null) cam = c.transform;
            }

            if (cam != null)
            {
                var lightGO = new GameObject("NV_Spotlight");
                lightGO.transform.SetParent(cam);
                lightGO.transform.localPosition = Vector3.zero;
                lightGO.transform.localRotation = Quaternion.identity;

                _nvLight = lightGO.AddComponent<Light>();
                _nvLight.type      = LightType.Spot;
                _nvLight.range     = lightRange;
                _nvLight.spotAngle = lightAngle;
                _nvLight.intensity = lightIntensity;
                _nvLight.color     = new Color(0.72f, 1f, 0.72f); // slight green tint
                _nvLight.enabled   = false;
            }
            else
            {
                Debug.LogWarning("[NightVision] Could not find a Camera to attach the NV light to.");
            }
        }

        // ── Public API ────────────────────────────────────────────────────

        public bool IsActive => _active;

        public void Toggle()
        {
            if (_active) { Deactivate(); return; }

            if (_inv == null || !_inv.HasItem(ItemKind.NightVisionGoggles))
            {
                SimpleTextUI.Instance?.ShowMessage("You don't have night vision goggles.", 2f);
                return;
            }
            if (!infiniteBattery)
            {
                if (!_inv.HasItem(ItemKind.Battery))
                {
                    SimpleTextUI.Instance?.ShowMessage("Night vision: no battery.", 2.5f);
                    return;
                }
                _inv.ConsumeItem(ItemKind.Battery, 1);
            }
            _batteryTimeLeft = batteryLifeSeconds;
            Activate();
        }

        // ── Update ────────────────────────────────────────────────────────

        void Update()
        {
            if (Input.GetKeyDown(toggleKey)) Toggle();

            if (!_active) return;
            if (infiniteBattery) return; // dev mode: never drain

            _batteryTimeLeft -= Time.deltaTime;
            if (_batteryTimeLeft > 0f) return;

            // Battery drained — try the next one
            if (_inv != null && _inv.HasItem(ItemKind.Battery))
            {
                _inv.ConsumeItem(ItemKind.Battery, 1);
                _batteryTimeLeft = batteryLifeSeconds;
                int left = _inv.CountItem(ItemKind.Battery);
                SimpleTextUI.Instance?.ShowMessage(
                    $"Battery consumed. {left} remaining.", 2f);
            }
            else
            {
                Deactivate();
                SimpleTextUI.Instance?.ShowMessage("Night vision: battery depleted!", 3f);
            }
        }

        // ── OnGUI ─────────────────────────────────────────────────────────

        void OnGUI()
        {
            if (!_active) return;

            // Full-screen green phosphor tint
            GUI.color = new Color(0.05f, 0.45f, 0.05f, 0.20f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // Status line
            GUIStyle s = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                normal   = { textColor = new Color(0.25f, 1f, 0.25f) }
            };
            int batLeft = _inv != null ? _inv.CountItem(ItemKind.Battery) : 0;
            GUI.Label(new Rect(10, 52, 280, 20),
                $"[NV ON]  {_batteryTimeLeft:F0}s  |  Batteries: {batLeft}  |  [N] off", s);
        }

        // ── Internal ──────────────────────────────────────────────────────

        void Activate()
        {
            _active = true;
            if (_nvLight != null) _nvLight.enabled = true;
            int bat = _inv != null ? _inv.CountItem(ItemKind.Battery) : 0;
            SimpleTextUI.Instance?.ShowMessage(
                $"Night vision ON. Batteries remaining: {bat}", 2.5f);
        }

        void Deactivate()
        {
            _active = false;
            if (_nvLight != null) _nvLight.enabled = false;
        }
    }
}
