using UnityEngine;

// Displays messages and notes to the player using OnGUI (no TextMeshPro required).
// Attach to a persistent GameObject (e.g. GameManager or Player).
// Other scripts call SimpleTextUI.Instance.ShowMessage() / ShowNote() / Hide().
namespace SurvivalHorrorDemo
{
    public class SimpleTextUI : MonoBehaviour
    {
        public static SimpleTextUI Instance { get; private set; }

        [Header("Display Settings")]
        public float messageDisplayTime = 3f;     // auto-hide after this many seconds (0 = manual close)
        public bool pauseOnNote = false;           // pause time scale when showing a note

        // Runtime state
        enum DisplayMode { None, Message, Note }
        DisplayMode _mode = DisplayMode.None;
        string _message = "";
        string _noteTitle = "";
        string _noteBody = "";
        float _autoHideTimer = 0f;

        // GUI style cache
        GUIStyle _boxStyle;
        GUIStyle _titleStyle;
        GUIStyle _bodyStyle;
        bool _stylesInit = false;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void Update()
        {
            if (_mode == DisplayMode.None) return;

            // Auto-hide timed messages
            if (_autoHideTimer > 0f)
            {
                _autoHideTimer -= Time.unscaledDeltaTime;
                if (_autoHideTimer <= 0f) Hide();
            }

            // Manual close with E or Escape
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape))
                Hide();
        }

        public void ShowMessage(string text, float duration = -1f)
        {
            float d = (duration >= 0f) ? duration : messageDisplayTime;

            // Prefer the in-game subtitle line (white, bottom-center, fades). All existing
            // callers route here, so they pick up the new style automatically.
            if (InGameMessageUI.Instance != null)
            {
                InGameMessageUI.Instance.ShowMessage(text, d);
                return;
            }

            // Fallback: old OnGUI message bar (if no InGameMessageUI is present).
            _mode = DisplayMode.Message;
            _message = text;
            _autoHideTimer = d;
            if (_autoHideTimer == 0f) _autoHideTimer = -1f; // manual close only
        }

        public void ShowNote(string title, string body)
        {
            _mode = DisplayMode.Note;
            _noteTitle = title;
            _noteBody = body;
            _autoHideTimer = -1f; // notes close on E/Escape
            if (pauseOnNote) Time.timeScale = 0f;
        }

        public void Hide()
        {
            _mode = DisplayMode.None;
            if (pauseOnNote) Time.timeScale = 1f;
        }

        public bool IsShowing => _mode != DisplayMode.None;

        void InitStyles()
        {
            if (_stylesInit) return;
            _stylesInit = true;

            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = MakeTex(2, 2, new Color(0f, 0f, 0f, 0.82f));
            _boxStyle.padding = new RectOffset(16, 16, 12, 12);

            _titleStyle = new GUIStyle(GUI.skin.label);
            _titleStyle.fontSize = 22;
            _titleStyle.fontStyle = FontStyle.Bold;
            _titleStyle.normal.textColor = new Color(0.9f, 0.85f, 0.6f);
            _titleStyle.wordWrap = true;
            _titleStyle.alignment = TextAnchor.UpperCenter;

            _bodyStyle = new GUIStyle(GUI.skin.label);
            _bodyStyle.fontSize = 18;
            _bodyStyle.normal.textColor = new Color(0.85f, 0.85f, 0.85f);
            _bodyStyle.wordWrap = true;
            _bodyStyle.alignment = TextAnchor.UpperLeft;
        }

        void OnGUI()
        {
            if (_mode == DisplayMode.None) return;
            InitStyles();

            float sw = Screen.width;
            float sh = Screen.height;

            if (_mode == DisplayMode.Message)
            {
                // Bottom-center message bar
                float w = Mathf.Min(sw * 0.7f, 760f);
                float h = 76f;
                Rect r = new Rect((sw - w) * 0.5f, sh - h - 30f, w, h);
                GUI.Box(r, "", _boxStyle);
                GUI.Label(new Rect(r.x + 10, r.y + 10, r.width - 20, r.height - 20), _message, _bodyStyle);
            }
            else if (_mode == DisplayMode.Note)
            {
                // Centered note panel
                float w = Mathf.Min(sw * 0.55f, 520f);
                float h = Mathf.Min(sh * 0.65f, 420f);
                Rect r = new Rect((sw - w) * 0.5f, (sh - h) * 0.5f, w, h);
                GUI.Box(r, "", _boxStyle);
                GUI.Label(new Rect(r.x + 16, r.y + 14, r.width - 32, 30f), _noteTitle, _titleStyle);
                GUI.Label(new Rect(r.x + 16, r.y + 50f, r.width - 32, r.height - 70f), _noteBody, _bodyStyle);
                GUI.Label(new Rect(r.x + 16, r.y + r.height - 24f, r.width - 32, 20f),
                    "[E] or [Esc] to close", _bodyStyle);
            }
        }

        static Texture2D MakeTex(int w, int h, Color col)
        {
            Color[] pix = new Color[w * h];
            for (int i = 0; i < pix.Length; i++) pix[i] = col;
            Texture2D tex = new Texture2D(w, h);
            tex.SetPixels(pix);
            tex.Apply();
            return tex;
        }
    }
}
