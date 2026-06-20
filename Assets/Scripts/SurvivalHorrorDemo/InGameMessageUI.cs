using UnityEngine;
using UnityEngine.UI; // optional Canvas/Text hooks (built-in module, no TextMeshPro)

// In-game short message / subtitle line — old-horror-game style. White text, bottom-center,
// black outline for readability, fades out, NEVER pauses the game or unlocks the cursor.
//
// Usage:  InGameMessageUI.Instance.ShowMessage("The door is locked.");
//         InGameMessageUI.Instance.ShowMessage("Access granted.", 2f);
//
// Optional Canvas mode: assign uiText (+ optional uiGroup for fading). If left null, it draws
// itself with OnGUI. Short status/inspect lines go here; long notes/files use DocumentViewerUI.
namespace SurvivalHorrorDemo
{
    public class InGameMessageUI : MonoBehaviour
    {
        public static InGameMessageUI Instance { get; private set; }

        [Header("Timing")]
        public float defaultDuration = 3f;
        public float fadeTime = 0.5f;

        [Header("Optional Canvas UI (leave null for OnGUI fallback)")]
        public Text        uiText;
        public CanvasGroup uiGroup;

        [Header("OnGUI style")]
        public int   fontSize = 22;
        public float bottomMargin = 40f;

        string _msg = "";
        float  _timer;
        float  _alpha;
        bool   _showing;
        GUIStyle _style;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            if (uiText != null) uiText.text = "";
            if (uiGroup != null) uiGroup.alpha = 0f;
        }

        public void ShowMessage(string message) => ShowMessage(message, defaultDuration);

        // New messages replace the previous one cleanly.
        public void ShowMessage(string message, float duration)
        {
            _msg     = message ?? "";
            _timer   = duration <= 0f ? defaultDuration : duration;
            _alpha   = 1f;
            _showing = !string.IsNullOrEmpty(_msg);
            if (uiText != null) uiText.text = _msg;
        }

        void Update()
        {
            if (!_showing) return;

            // Unscaled so it works regardless of timeScale; never pauses the game.
            _timer -= Time.unscaledDeltaTime;
            _alpha  = _timer < fadeTime ? Mathf.Clamp01(_timer / Mathf.Max(0.01f, fadeTime)) : 1f;

            if (_timer <= 0f)
            {
                _showing = false; _alpha = 0f; _msg = "";
                if (uiText != null) uiText.text = "";
            }

            if (uiGroup != null) uiGroup.alpha = _alpha;
        }

        void OnGUI()
        {
            if (uiText != null) return;              // Canvas mode handles drawing
            if (!_showing || string.IsNullOrEmpty(_msg)) return;
            EnsureStyle();

            float w = Mathf.Min(Screen.width * 0.85f, 1000f);
            float h = 120f;
            Rect r = new Rect((Screen.width - w) * 0.5f, Screen.height - h - bottomMargin, w, h);

            Color prev = GUI.color;
            const float o = 2f;
            GUI.color = new Color(0f, 0f, 0f, _alpha * 0.9f);          // outline
            GUI.Label(new Rect(r.x - o, r.y, r.width, r.height), _msg, _style);
            GUI.Label(new Rect(r.x + o, r.y, r.width, r.height), _msg, _style);
            GUI.Label(new Rect(r.x, r.y - o, r.width, r.height), _msg, _style);
            GUI.Label(new Rect(r.x, r.y + o, r.width, r.height), _msg, _style);
            GUI.color = new Color(1f, 1f, 1f, _alpha);                  // white text
            GUI.Label(r, _msg, _style);
            GUI.color = prev;
        }

        void EnsureStyle()
        {
            if (_style != null && _style.fontSize == fontSize) return;
            _style = new GUIStyle(GUI.skin.label)
            {
                fontSize  = fontSize,
                wordWrap  = true,
                alignment = TextAnchor.LowerCenter,
            };
            _style.normal.textColor = Color.white;
        }
    }
}
