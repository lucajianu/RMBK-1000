using UnityEngine;
using UnityEngine.SceneManagement;

// Start menu, pause menu (Esc), and game-over / restart screen — all OnGUI, no packages,
// no TextMeshPro. One component drives all three via a small state machine.
//
// Runs EARLY (DefaultExecutionOrder -100) so its Esc check happens before sub-UIs that also
// use Esc (inventory / crafting / supply terminal). Combined with the "only pause if the
// cursor is locked" rule, this means Esc closes an open sub-menu instead of pausing over it,
// and pauses only when you're actually in gameplay.
//
// RESTART reloads the active scene, so that scene MUST be in Build Settings
// (File ▸ Build Settings ▸ Add Open Scenes). Otherwise Restart logs a warning.
//
// INSPECTOR: the builder adds this on a "GameMenu" object automatically.
namespace SurvivalHorrorDemo
{
    [DefaultExecutionOrder(-100)]
    public class GameMenuManager : MonoBehaviour
    {
        public string gameTitle = "RBMK-1000";
        public KeyCode pauseKey = KeyCode.Escape;

        enum State { StartMenu, Playing, Paused, GameOver }
        State _state;
        static bool s_startedOnce;   // survives a scene reload → restart skips the start menu

        SimpleFPSController _fps;
        GUIStyle _titleStyle, _subStyle, _btnStyle;
        Texture2D _bgTex;

        void Start()
        {
            _fps = FindFirstObjectByType<SimpleFPSController>();
            if (s_startedOnce) EnterPlaying();  // came from a Restart
            else               EnterStartMenu();
        }

        void Update()
        {
            if (!Input.GetKeyDown(pauseKey)) return;
            // Pause only from active gameplay (cursor locked = no sub-menu open).
            if (_state == State.Playing && Cursor.lockState == CursorLockMode.Locked) EnterPaused();
            else if (_state == State.Paused) EnterPlaying();
        }

        // ── State transitions ───────────────────────────────────────────────
        void EnterStartMenu() { _state = State.StartMenu; Time.timeScale = 0f; SetPlayer(false); SetCursor(true); }
        void EnterPlaying()   { _state = State.Playing; s_startedOnce = true; Time.timeScale = 1f; SetPlayer(true);  SetCursor(false); }
        void EnterPaused()    { _state = State.Paused; Time.timeScale = 0f; SetPlayer(false); SetCursor(true); }
        public void ShowGameOver() { _state = State.GameOver; Time.timeScale = 0f; SetCursor(true); }

        // Reload the scene but force the start menu to show afterwards.
        void ReturnToMainMenu()
        {
            s_startedOnce = false;
            Restart();
        }

        void Restart()
        {
            Time.timeScale = 1f;
            Scene s = SceneManager.GetActiveScene();
            if (s.buildIndex >= 0) SceneManager.LoadScene(s.buildIndex);
            else
            {
                Debug.LogWarning("[GameMenu] Scene isn't in Build Settings — add it " +
                                 "(File ▸ Build Settings ▸ Add Open Scenes) for Restart to work.");
                SceneManager.LoadScene(s.name);
            }
        }

        void Quit()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        void SetPlayer(bool active)
        {
            if (_fps == null) _fps = FindFirstObjectByType<SimpleFPSController>();
            if (_fps != null) _fps.enabled = active;
        }

        void SetCursor(bool shown)
        {
            Cursor.lockState = shown ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible   = shown;
        }

        // ── OnGUI ───────────────────────────────────────────────────────────
        void OnGUI()
        {
            if (_state == State.Playing) return;
            EnsureStyles();

            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _bgTex);

            float cx = Screen.width * 0.5f;
            float w = 280f, bh = 52f, gap = 14f;
            float bx = cx - w * 0.5f;

            switch (_state)
            {
                case State.StartMenu:
                    GUI.Label(new Rect(0, Screen.height*0.20f, Screen.width, 80f), gameTitle, _titleStyle);
                    GUI.Label(new Rect(0, Screen.height*0.20f + 78f, Screen.width, 30f),
                        "SURVIVAL HORROR PROTOTYPE", _subStyle);
                    float sy = Screen.height*0.50f;
                    if (GUI.Button(new Rect(bx, sy,            w, bh), "Start Game", _btnStyle)) EnterPlaying();
                    if (GUI.Button(new Rect(bx, sy + bh+gap,   w, bh), "Quit",       _btnStyle)) Quit();
                    break;

                case State.Paused:
                    GUI.Label(new Rect(0, Screen.height*0.20f, Screen.width, 60f), "PAUSED", _titleStyle);
                    float py = Screen.height*0.38f;
                    if (GUI.Button(new Rect(bx, py,              w, bh), "Resume",    _btnStyle)) EnterPlaying();
                    if (GUI.Button(new Rect(bx, py + bh+gap,     w, bh), "Restart",   _btnStyle)) Restart();
                    if (GUI.Button(new Rect(bx, py + 2*(bh+gap), w, bh), "Main Menu", _btnStyle)) ReturnToMainMenu();
                    if (GUI.Button(new Rect(bx, py + 3*(bh+gap), w, bh), "Quit",      _btnStyle)) Quit();
                    break;

                case State.GameOver:
                    GUI.Label(new Rect(0, Screen.height*0.22f, Screen.width, 60f), "YOU DIED", _titleStyle);
                    float gy = Screen.height*0.42f;
                    if (GUI.Button(new Rect(bx, gy,              w, bh), "Restart",   _btnStyle)) Restart();
                    if (GUI.Button(new Rect(bx, gy + bh+gap,     w, bh), "Main Menu", _btnStyle)) ReturnToMainMenu();
                    if (GUI.Button(new Rect(bx, gy + 2*(bh+gap), w, bh), "Quit",      _btnStyle)) Quit();
                    break;
            }
        }

        void EnsureStyles()
        {
            if (_bgTex == null)
            {
                _bgTex = new Texture2D(1, 1);
                _bgTex.SetPixel(0, 0, new Color(0.03f, 0.03f, 0.04f, 0.94f));
                _bgTex.Apply();
            }
            if (_titleStyle == null) _titleStyle = new GUIStyle(GUI.skin.label) {
                fontSize = 54, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.80f, 0.20f, 0.15f) } };
            if (_subStyle == null) _subStyle = new GUIStyle(GUI.skin.label) {
                fontSize = 18, alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.6f, 0.6f, 0.6f) } };
            if (_btnStyle == null) _btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 22 };
        }
    }
}
