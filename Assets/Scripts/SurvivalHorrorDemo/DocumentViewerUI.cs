using UnityEngine;

// SCP: Containment Breach-style full-screen document viewer.
// Singleton — one instance in the scene on a persistent GameObject.
// Called by DocumentInteractable and NoteInteractable.
//
// BEHAVIOUR:
//   - Opens full-screen with dark paper background.
//   - Shows title + scrollable body text.
//   - Unlock cursor, optionally pause.
//   - Press Escape (or close button) to dismiss and restore control.
//
// SETUP:  Add to any persistent GameObject (e.g. SimpleTextUI object or Player).
namespace SurvivalHorrorDemo
{
    public class DocumentViewerUI : MonoBehaviour
    {
        public static DocumentViewerUI Instance { get; private set; }

        [Header("Settings")]
        public bool pauseWhileReading  = false;
        public bool disablePlayerLook  = true;

        // Runtime state
        bool   _open;
        string _title;
        string _body;
        Sprite _image;
        Vector2 _scroll;

        // Style cache
        GUIStyle _overlayStyle;
        GUIStyle _paperStyle;
        GUIStyle _titleStyle;
        GUIStyle _bodyStyle;
        GUIStyle _closeStyle;
        GUIStyle _scrollStyle;
        bool     _styled;

        // Player reference for disabling look
        SimpleFPSController _fps;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        void Start()
        {
            _fps = FindFirstObjectByType<SimpleFPSController>();
        }

        void Update()
        {
            if (!_open) return;
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        // ── Public API ────────────────────────────────────────────────────

        public void Open(string title, string body, Sprite image = null)
        {
            _title  = title;
            _body   = body;
            _image  = image;
            _scroll = Vector2.zero;
            _open   = true;

            if (pauseWhileReading) Time.timeScale = 0f;
            if (disablePlayerLook && _fps != null) _fps.enabled = false;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible   = true;
        }

        public void Open(DocumentData data)
        {
            if (data == null) return;
            Open(data.documentTitle, data.documentBody, data.documentImage);
        }

        public void Close()
        {
            _open = false;

            if (pauseWhileReading) Time.timeScale = 1f;
            if (disablePlayerLook && _fps != null) _fps.enabled = true;

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible   = false;
        }

        public bool IsOpen => _open;

        // ── OnGUI ─────────────────────────────────────────────────────────

        void OnGUI()
        {
            if (!_open) return;
            InitStyles();

            float sw = Screen.width;
            float sh = Screen.height;

            // Full-screen dark overlay
            GUI.color = new Color(0f, 0f, 0f, 0.88f);
            GUI.DrawTexture(new Rect(0, 0, sw, sh), Texture2D.whiteTexture);
            GUI.color = Color.white;

            // Paper panel — aged paper look (enlarged for readability)
            float pw = Mathf.Min(sw * 0.82f, 980f);
            float ph = Mathf.Min(sh * 0.90f, 860f);
            float px = (sw - pw) * 0.5f;
            float py = (sh - ph) * 0.5f;
            Rect paperRect = new Rect(px, py, pw, ph);

            GUI.Box(paperRect, "", _paperStyle);

            // Red classification bar at top
            GUI.color = new Color(0.6f, 0.05f, 0.05f, 1f);
            GUI.DrawTexture(new Rect(px, py, pw, 6f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(px, py + ph - 6f, pw, 6f), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float contentX = px + 28f;
            float contentW = pw - 56f;
            float curY     = py + 20f;

            // Document ID top-right (like a real government doc)
            GUIStyle idStyle = new GUIStyle(_bodyStyle);
            idStyle.fontSize  = 15;
            idStyle.alignment = TextAnchor.UpperRight;
            idStyle.normal.textColor = new Color(0.55f, 0.45f, 0.35f);
            GUI.Label(new Rect(px + 10f, curY, pw - 20f, 24f), $"[CLASSIFIED]   {_title.ToUpper()}", idStyle);
            curY += 30f;

            // Horizontal divider
            GUI.color = new Color(0.4f, 0.35f, 0.25f, 0.7f);
            GUI.DrawTexture(new Rect(contentX, curY, contentW, 1f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            curY += 8f;

            // Title
            float titleH = _titleStyle.CalcHeight(new GUIContent(_title), contentW);
            GUI.Label(new Rect(contentX, curY, contentW, titleH), _title, _titleStyle);
            curY += titleH + 10f;

            // Optional image
            if (_image != null)
            {
                float imgH = 180f;
                float imgW = _image.rect.width / _image.rect.height * imgH;
                GUI.DrawTexture(new Rect(contentX, curY, imgW, imgH),
                    _image.texture, ScaleMode.ScaleToFit);
                curY += imgH + 8f;
            }

            // Divider
            GUI.color = new Color(0.4f, 0.35f, 0.25f, 0.5f);
            GUI.DrawTexture(new Rect(contentX, curY, contentW, 1f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            curY += 6f;

            // Scrollable body
            float bodyAreaH = py + ph - curY - 56f;
            Rect scrollView    = new Rect(contentX, curY, contentW, bodyAreaH);
            float bodyTextH    = _bodyStyle.CalcHeight(new GUIContent(_body), contentW - 16f);
            Rect scrollContent = new Rect(0, 0, contentW - 20f, Mathf.Max(bodyTextH, bodyAreaH));

            _scroll = GUI.BeginScrollView(scrollView, _scroll, scrollContent,
                false, bodyTextH > bodyAreaH);
            GUI.Label(new Rect(0, 0, scrollContent.width, scrollContent.height), _body, _bodyStyle);
            GUI.EndScrollView();

            // Close hint
            GUIStyle hint = new GUIStyle(_bodyStyle);
            hint.fontSize  = 16;
            hint.alignment = TextAnchor.MiddleCenter;
            hint.normal.textColor = new Color(0.5f, 0.45f, 0.35f);
            GUI.Label(new Rect(px, py + ph - 46f, pw, 28f),
                "[ ESC ]  Close document", hint);

            // Clickable close button
            GUIStyle closeBtn = new GUIStyle(GUI.skin.button);
            closeBtn.fontSize = 16;
            closeBtn.normal.textColor = new Color(0.8f, 0.7f, 0.55f);
            if (GUI.Button(new Rect(px + pw - 110f, py + ph - 48f, 96f, 32f), "CLOSE", closeBtn))
                Close();
        }

        // ── Style init ────────────────────────────────────────────────────

        void InitStyles()
        {
            if (_styled) return;
            _styled = true;

            _paperStyle = new GUIStyle(GUI.skin.box);
            _paperStyle.normal.background = MakeTex(2, 2, new Color(0.14f, 0.12f, 0.10f, 0.97f));
            _paperStyle.border = new RectOffset(2, 2, 2, 2);

            _titleStyle = new GUIStyle(GUI.skin.label);
            _titleStyle.fontSize  = 26;
            _titleStyle.fontStyle = FontStyle.Bold;
            _titleStyle.wordWrap  = true;
            _titleStyle.normal.textColor = new Color(0.90f, 0.82f, 0.60f);

            _bodyStyle = new GUIStyle(GUI.skin.label);
            _bodyStyle.fontSize  = 20;
            _bodyStyle.wordWrap  = true;
            _bodyStyle.richText  = true;
            _bodyStyle.normal.textColor = new Color(0.80f, 0.76f, 0.68f);

            _closeStyle = new GUIStyle(GUI.skin.button);
            _closeStyle.fontSize = 13;
        }

        static Texture2D MakeTex(int w, int h, Color col)
        {
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = col;
            var t = new Texture2D(w, h);
            t.SetPixels(px); t.Apply();
            return t;
        }
    }
}
