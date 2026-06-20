using UnityEngine;

// Numeric keypad that unlocks/opens a SimpleDoor when correct code is entered.
// Input happens through OnGUI — no new Input System needed.
// INSPECTOR SETUP:
//   - correctCode: the 4-digit code (default "0417" for the Dr. Varga puzzle)
//   - linkedDoor: the SimpleDoor to open on success
//   - prompt: text shown in HUD
namespace SurvivalHorrorDemo
{
    public class KeypadDoor : MonoBehaviour, IInteractable
    {
        [Header("Settings")]
        public string correctCode = "0417";
        public SimpleDoor linkedDoor;
        [Tooltip("Fallback: name of the door GameObject to search for at Start() if linkedDoor is null.")]
        public string linkedDoorName = "";
        public string prompt = "Use keypad";

        [Header("Options")]
        public bool oneTimeUse = true; // disable after successful unlock
        [Tooltip("Destroy the linked door GO on success instead of animating it open. Always works.")]
        public bool destroyDoorOnUnlock = false;

        // Runtime
        bool _active = false;
        bool _solved = false;
        string _input = "";

        GUIStyle _panelStyle;
        GUIStyle _digitStyle;
        GUIStyle _hintStyle;
        bool _stylesInit;

        void Start()
        {
            // Resolve by name at runtime — editor cross-references can be null
            // if the builder didn't mark the component dirty before saving.
            if (linkedDoor == null && !string.IsNullOrEmpty(linkedDoorName))
            {
                var go = GameObject.Find(linkedDoorName);
                if (go != null) linkedDoor = go.GetComponent<SimpleDoor>();
                if (linkedDoor == null)
                    Debug.LogWarning($"[KeypadDoor] '{name}': could not find door '{linkedDoorName}'.");
            }
        }

        public string GetPrompt() => _solved ? "Already unlocked" : prompt;

        public void Interact(GameObject interactor)
        {
            if (_solved) return;
            _active = true;
            _input = "";
        }

        void Update()
        {
            if (!_active) return;

            // Number input
            for (int i = 0; i <= 9; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha0 + i) || Input.GetKeyDown(KeyCode.Keypad0 + i))
                {
                    if (_input.Length < 6) _input += i.ToString();
                }
            }

            // Backspace
            if (Input.GetKeyDown(KeyCode.Backspace) && _input.Length > 0)
                _input = _input.Substring(0, _input.Length - 1);

            // Submit
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                Submit();

            // Cancel
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                _active = false;
                _input = "";
            }
        }

        void Submit()
        {
            if (_input == correctCode)
            {
                Debug.Log("[Keypad] Access granted.");
                SimpleTextUI.Instance?.ShowMessage("Access granted.", 2f);
                _active = false;
                _solved = true;

                if (linkedDoor != null)
                {
                    if (destroyDoorOnUnlock)
                        Destroy(linkedDoor.gameObject);
                    else
                        linkedDoor.UnlockAndOpen();
                }

                if (oneTimeUse) enabled = false;
            }
            else
            {
                Debug.Log("[Keypad] Wrong code.");
                SimpleTextUI.Instance?.ShowMessage("Wrong code.", 2f);
                _input = "";
            }
        }

        void InitStyles()
        {
            if (_stylesInit) return;
            _stylesInit = true;

            _panelStyle = new GUIStyle(GUI.skin.box);
            _panelStyle.normal.background = MakeTex(2, 2, new Color(0f, 0.05f, 0f, 0.92f));
            _panelStyle.fontSize = 13;

            _digitStyle = new GUIStyle(GUI.skin.label);
            _digitStyle.fontSize = 28;
            _digitStyle.fontStyle = FontStyle.Bold;
            _digitStyle.alignment = TextAnchor.MiddleCenter;
            _digitStyle.normal.textColor = new Color(0.4f, 1f, 0.4f);

            _hintStyle = new GUIStyle(GUI.skin.label);
            _hintStyle.fontSize = 12;
            _hintStyle.alignment = TextAnchor.MiddleCenter;
            _hintStyle.normal.textColor = new Color(0.6f, 0.6f, 0.6f);
        }

        void OnGUI()
        {
            if (!_active) return;
            InitStyles();

            float w = 260f, h = 160f;
            Rect r = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

            GUI.Box(r, "", _panelStyle);
            GUI.Label(new Rect(r.x, r.y + 12f, w, 24f), "KEYPAD", _hintStyle);

            // Display input as asterisks
            string display = _input.Length > 0 ? _input : "_ _ _ _";
            GUI.Label(new Rect(r.x, r.y + 46f, w, 42f), display, _digitStyle);

            GUI.Label(new Rect(r.x, r.y + 96f, w, 20f), "[0-9] Enter digits   [Enter] Submit", _hintStyle);
            GUI.Label(new Rect(r.x, r.y + 116f, w, 20f), "[Backspace] Delete   [Esc] Cancel", _hintStyle);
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
