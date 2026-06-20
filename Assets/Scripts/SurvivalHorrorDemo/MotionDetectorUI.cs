    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.UI; // optional Canvas hooks

    // Alien-Isolation-style handheld motion tracker.
    //
    //   • HOLD a key (default Space) to "raise" the tracker. It only shows while held.
    //   • Requires the RadioDetector item AND battery charge.
    //   • Slow SONAR sweep: a line rotates slowly; contacts light up as the sweep passes
    //     them, then fade — so movement reads as pulsing blips, not a constant readout.
    //   • Battery drains while raised. At zero it auto-loads a spare Battery item if you
    //     have one; otherwise the tracker dies and can't be raised until you find a battery.
    //
    // R is intentionally NOT used here (it's the pistol reload). While raised, jumping is
    // suppressed (see SimpleFPSController) so holding Space doesn't make you hop.
    //
    // INSPECTOR: attach to the Player. Uses EnemyRegistry (already in project).
    namespace SurvivalHorrorDemo
    {
        public class MotionDetectorUI : MonoBehaviour
        {
            [Header("Activation")]
            [Tooltip("Hold to raise the tracker (default Space).")]
            public KeyCode holdKey = KeyCode.Space;
            public bool    requireDetectorItem = true;

            [Header("Radar")]
            public float maxDetectionDistance = 25f;
            [Tooltip("On-screen radar radius in pixels. Bigger = takes more of the screen.")]
            public float radarRadiusPixels = 200f;
            [Tooltip("Sweep speed in degrees/second. Low = slow sonar feel.")]
            public float sweepDegPerSec = 55f;
            [Tooltip("How fast pinged blips fade (per second). Low = contacts linger between sweeps.")]
            public float blipFadePerSec = 0.15f;

            [Header("Battery")]
            public float batteryMax            = 100f;
            public float battery               = 100f;
            public float batteryDrainPerSecond = 4f;   // ~25s of use per full battery

            [Header("Optional Canvas hooks")]
            public GameObject detectorPanel;
            public Text       statusText;

            // Global flag so the FPS controller can suppress jump while the tracker is up.
            public static bool IsRaised { get; private set; }

            // Runtime
            PlayerInventory _inv;
            float _sweepAngle, _prevSweep;
            float _nearestDist = Mathf.Infinity;
            bool  _warnedNoItem, _warnedDead, _wasRaised;

            class BlipState { public Vector2 pos; public float fresh; }
            readonly Dictionary<EnemyBase, BlipState> _blips = new Dictionary<EnemyBase, BlipState>();
            readonly List<EnemyBase> _toRemove = new List<EnemyBase>();

            Texture2D _bgTex, _blipTex, _selfTex, _sweepTex, _battTex, _battBgTex;
            GUIStyle  _label;

            void Awake()
            {
                _inv = GetComponent<PlayerInventory>() ?? GetComponentInParent<PlayerInventory>();
                battery = Mathf.Clamp(battery, 0f, batteryMax);
            }

            void Update()
            {
                bool holding = Input.GetKey(holdKey);
                bool hasItem = !requireDetectorItem || (_inv != null && _inv.HasItem(ItemKind.RadioDetector));

                if (holding && !hasItem)
                {
                    if (!_warnedNoItem) { SimpleTextUI.Instance?.ShowMessage("You do not have the motion tracker.", 2f); _warnedNoItem = true; }
                }
                else _warnedNoItem = false;

                bool raised = false;
                if (holding && hasItem)
                {
                    // Out of charge → try to load a spare battery.
                    if (battery <= 0f)
                    {
                        if (_inv != null && _inv.HasItem(ItemKind.Battery))
                        {
                            _inv.ConsumeItem(ItemKind.Battery, 1);
                            battery = batteryMax;
                            SimpleTextUI.Instance?.ShowMessage("Loaded a fresh battery into the tracker.", 2f);
                        }
                        else if (!_warnedDead)
                        {
                            SimpleTextUI.Instance?.ShowMessage("Motion tracker: dead battery.", 2f);
                            _warnedDead = true;
                        }
                    }
                    if (battery > 0f) { raised = true; _warnedDead = false; }
                }
                if (!holding) _warnedDead = false;

                IsRaised = raised;
                if (detectorPanel != null && detectorPanel.activeSelf != raised)
                    detectorPanel.SetActive(raised);

                if (!raised)
                {
                    _blips.Clear();
                    _wasRaised = false;
                    if (statusText != null) statusText.text = "";
                    return;
                }

                // First frame raised → instant full scan so contacts appear immediately
                // (otherwise the slow sweep could take a few seconds to reach them).
                if (!_wasRaised) PingAllInRange();
                _wasRaised = true;

                // Drain while in use.
                battery = Mathf.Max(0f, battery - batteryDrainPerSecond * Time.deltaTime);

                // Advance the sweep and ping/fade contacts.
                _prevSweep  = _sweepAngle;
                _sweepAngle = Mathf.Repeat(_sweepAngle + sweepDegPerSec * Time.deltaTime, 360f);
                UpdateContacts();

                if (statusText != null) statusText.text = StatusString();
            }

            // ── Sonar contact tracking ──────────────────────────────────────────

            void UpdateContacts()
            {
                _nearestDist = Mathf.Infinity;

                var all = EnemyRegistry.All;
                for (int i = 0; i < all.Count; i++)
                {
                    EnemyBase e = all[i];
                    if (!TryRadarPos(e, out Vector2 radarPos, out float dist)) continue;
                    if (dist < _nearestDist) _nearestDist = dist;

                    // Ping when the sweep line crosses this contact's bearing.
                    float bearing = Mathf.Repeat(Mathf.Atan2(radarPos.x, radarPos.y) * Mathf.Rad2Deg, 360f);
                    if (SweepCrossed(_prevSweep, _sweepAngle, bearing))
                        Ping(e, radarPos);
                }

                // Fade and cull.
                _toRemove.Clear();
                foreach (var kv in _blips)
                {
                    kv.Value.fresh -= blipFadePerSec * Time.deltaTime;
                    if (kv.Value.fresh <= 0f || kv.Key == null || kv.Key.IsDead)
                        _toRemove.Add(kv.Key);
                }
                for (int i = 0; i < _toRemove.Count; i++) _blips.Remove(_toRemove[i]);
            }

            // Instant scan: ping every in-range contact now (used the moment the radar is raised).
            void PingAllInRange()
            {
                _nearestDist = Mathf.Infinity;
                var all = EnemyRegistry.All;
                for (int i = 0; i < all.Count; i++)
                {
                    if (!TryRadarPos(all[i], out Vector2 radarPos, out float dist)) continue;
                    if (dist < _nearestDist) _nearestDist = dist;
                    Ping(all[i], radarPos);
                }
            }

            void Ping(EnemyBase e, Vector2 radarPos)
            {
                if (!_blips.TryGetValue(e, out BlipState b)) { b = new BlipState(); _blips[e] = b; }
                b.pos = radarPos;
                b.fresh = 1f;
            }

            // Player-relative radar position (+Y = forward). False if out of range / invalid.
            bool TryRadarPos(EnemyBase e, out Vector2 radarPos, out float dist)
            {
                radarPos = Vector2.zero; dist = 0f;
                if (e == null || e.IsDead) return false;

                Vector3 offset = e.transform.position - transform.position;
                Vector2 flat = new Vector2(offset.x, offset.z);
                dist = flat.magnitude;
                if (dist > maxDetectionDistance) return false;

                float yaw = -transform.eulerAngles.y * Mathf.Deg2Rad;
                float cos = Mathf.Cos(yaw), sin = Mathf.Sin(yaw);
                radarPos = new Vector2(
                    flat.x * cos - flat.y * sin,
                    flat.x * sin + flat.y * cos) / maxDetectionDistance * radarRadiusPixels;
                if (radarPos.magnitude > radarRadiusPixels)
                    radarPos = radarPos.normalized * radarRadiusPixels;
                return true;
            }

            static bool SweepCrossed(float prev, float cur, float target)
            {
                if (prev <= cur) return target > prev && target <= cur;
                return target > prev || target <= cur; // wrapped past 360°
            }

            string StatusString()
            {
                if (_nearestDist == Mathf.Infinity) return "MOTION: no contacts";
                if (_nearestDist <= maxDetectionDistance * 0.2f) return "MOTION: DANGER CLOSE";
                if (_nearestDist <= maxDetectionDistance * 0.5f) return "MOTION: MOVEMENT NEARBY";
                return "MOTION: WEAK SIGNAL";
            }

            // ── OnGUI radar (big, centred while held) ───────────────────────────

            void OnGUI()
            {
                if (!IsRaised) return;
                EnsureGui();

                float r  = radarRadiusPixels;
                float cx = Screen.width  * 0.5f;
                float cy = Screen.height * 0.54f;

                // Backdrop
                GUI.DrawTexture(new Rect(cx - r - 10f, cy - r - 10f, (r + 10f) * 2f, (r + 10f) * 2f), _bgTex);

                // Slow sweep line
                Matrix4x4 m = GUI.matrix;
                GUIUtility.RotateAroundPivot(_sweepAngle, new Vector2(cx, cy));
                GUI.DrawTexture(new Rect(cx - 1.5f, cy - r, 3f, r), _sweepTex);
                GUI.matrix = m;

                // Player marker + forward tick
                GUI.DrawTexture(new Rect(cx - 4f, cy - 4f, 8f, 8f), _selfTex);
                GUI.DrawTexture(new Rect(cx - 1.5f, cy - 18f, 3f, 14f), _selfTex);

                // Blips (fade with freshness; radar +Y = forward → invert Y for screen)
                foreach (var kv in _blips)
                {
                    BlipState b = kv.Value;
                    float a = Mathf.Clamp01(b.fresh);
                    float bx = cx + b.pos.x;
                    float by = cy - b.pos.y;
                    float sz = 10f + 6f * a;
                    GUI.color = new Color(1f, 0.25f, 0.18f, a);
                    GUI.DrawTexture(new Rect(bx - sz * 0.5f, by - sz * 0.5f, sz, sz), _blipTex);
                }
                GUI.color = Color.white;

                // Status text above
                GUI.Label(new Rect(cx - r, cy - r - 34f, r * 2f, 26f), StatusString(), _label);

                // Battery bar below
                float bw = r * 1.4f, bh = 16f;
                float bxp = cx - bw * 0.5f, byp = cy + r + 14f;
                GUI.DrawTexture(new Rect(bxp, byp, bw, bh), _battBgTex);
                float pct = batteryMax > 0f ? Mathf.Clamp01(battery / batteryMax) : 0f;
                GUI.color = pct < 0.25f ? new Color(0.9f, 0.2f, 0.15f, 0.95f) : new Color(0.2f, 0.85f, 0.35f, 0.95f);
                GUI.DrawTexture(new Rect(bxp, byp, bw * pct, bh), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(bxp, byp - 2f, bw, bh + 4f), $"BATTERY {battery:0}/{batteryMax:0}", _label);
            }

            void EnsureGui()
            {
                if (_label == null)
                {
                    _label = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
                    _label.normal.textColor = new Color(0.55f, 1f, 0.65f);
                }
                if (_bgTex     == null) _bgTex     = Solid(new Color(0.02f, 0.07f, 0.03f, 0.80f));
                if (_blipTex   == null) _blipTex   = Solid(Color.white);
                if (_selfTex   == null) _selfTex   = Solid(new Color(0.4f, 1f, 0.5f, 0.95f));
                if (_sweepTex  == null) _sweepTex  = Solid(new Color(0.35f, 1f, 0.45f, 0.55f));
                if (_battBgTex == null) _battBgTex = Solid(new Color(0f, 0f, 0f, 0.7f));
            }

            static Texture2D Solid(Color c)
            {
                var t = new Texture2D(1, 1);
                t.SetPixel(0, 0, c);
                t.Apply();
                return t;
            }
        }
    }
