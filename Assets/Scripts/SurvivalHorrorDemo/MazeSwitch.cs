using UnityEngine;

// A wall switch in the dark maze. Interact (E) to activate it once; it turns from red to
// green and notifies its MazeSwitchManager. When every switch is on, the manager opens the
// maze's exit door.
//
// INSPECTOR: assign the owning MazeSwitchManager (the builder wires this automatically).
namespace SurvivalHorrorDemo
{
    public class MazeSwitch : MonoBehaviour, IInteractable
    {
        [Header("State")]
        public bool activated;

        [Header("Link")]
        public MazeSwitchManager manager;

        [Header("Colors")]
        public Color offColor = new Color(0.70f, 0.10f, 0.10f);
        public Color onColor  = new Color(0.15f, 0.80f, 0.20f);

        Renderer _rend;

        void Awake()
        {
            _rend = GetComponent<Renderer>() ?? GetComponentInChildren<Renderer>();
            ApplyColor();
        }

        void Start()
        {
            // Self-wire if the Inspector link was lost (editor-build serialization safety).
            if (manager == null) manager = FindFirstObjectByType<MazeSwitchManager>();
        }

        public string GetPrompt() => activated ? "" : "Activate switch";

        public void Interact(GameObject interactor)
        {
            if (activated) return;
            activated = true;
            ApplyColor();
            SimpleTextUI.Instance?.ShowMessage("The switch clicks into place.", 1.5f);
            Debug.Log($"[MazeSwitch] '{name}' activated.");
            if (manager != null) manager.NotifyActivated(this);
            else Debug.LogWarning($"[MazeSwitch] '{name}' has no MazeSwitchManager assigned.");
        }

        void ApplyColor()
        {
            if (_rend == null) return;
            Color c = activated ? onColor : offColor;
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (sh == null) return;
            var m = new Material(sh);
            m.color = c; m.SetColor("_BaseColor", c);
            // Make it glow a bit so it's findable in the dark.
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * 0.6f);
            _rend.sharedMaterial = m;
        }
    }
}
