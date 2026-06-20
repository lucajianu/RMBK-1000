using UnityEngine;

// ═══════════════════════════════════════════════════════════════════
// SIMPLE DOOR  —  pivot/hinge-based door with auto-pivot fallback
// ═══════════════════════════════════════════════════════════════════
//
// OPTION A — Assign DoorPivot manually (best for custom models):
//   DoorRoot          ← attach SimpleDoor.cs here
//   └── DoorPivot     ← empty Transform at the HINGE EDGE
//       └── DoorMesh  ← visible cube, offset so hinge is at pivot
//   Drag DoorPivot into the "Door Pivot" field in the Inspector.
//
// OPTION B — Auto pivot (works with plain cubes from the builder):
//   Leave DoorPivot empty.
//   Set "Auto Pivot Side" to PositiveX or NegativeX.
//   At runtime, a pivot GO is created at the chosen door edge and the
//   door cube is re-parented to it automatically. No scene edits needed.
//
// SLIDE DOORS: leave DoorPivot empty, set moveType = Slide.
// ═══════════════════════════════════════════════════════════════════
namespace SurvivalHorrorDemo
{
    public class SimpleDoor : MonoBehaviour, IInteractable
    {
        public enum MoveType { Rotate, Slide }

        public enum InteractionMode
        {
            LockedOnly,           // Only external systems (keypad/fuse/button) can open it.
            ToggleIfUnlocked,     // Player can press E to open AND close if unlocked.
            OpenOnlyIfUnlocked    // Player can press E to open if unlocked, but not close.
        }

        public enum AutoPivotSide
        {
            None,       // Rotate around center (original behaviour, warns).
            PositiveX,  // Hinge at the door's +X edge (local right side).
            NegativeX,  // Hinge at the door's -X edge (local left side).
        }

        // ── Inspector ────────────────────────────────────────────────────

        [Header("Pivot / Visual Reference")]
        [Tooltip("Empty child GO placed at the hinge edge. Leave null to use Auto Pivot Side instead.")]
        public Transform doorPivot;

        [Tooltip("If DoorPivot is unassigned, create a runtime pivot at this edge of the door cube. " +
                 "PositiveX = right edge, NegativeX = left edge (in the door's local space).")]
        public AutoPivotSide autoPivotSide = AutoPivotSide.PositiveX;

        [Tooltip("The visual mesh child (used only for Slide mode target). Leave null to slide this object.")]
        public Transform slideTarget;

        [Header("Behaviour")]
        public MoveType        moveType        = MoveType.Rotate;
        public InteractionMode interactionMode = InteractionMode.ToggleIfUnlocked;

        [Header("State")]
        public bool startsLocked = false;
        public bool startOpen    = false;
        public bool openOnUnlock = true;

        [Header("Rotate Settings")]
        [Tooltip("Y-axis degrees the pivot rotates when fully open. Negative = opens toward -X, Positive = toward +X.")]
        public float openAngle  = -90f;
        [Tooltip("Degrees per second.")]
        public float rotateSpeed = 180f;

        [Header("Slide Settings")]
        [Tooltip("Local-space offset added to the slide target when fully open.")]
        public Vector3 slideOffset = new Vector3(0f, 2.5f, 0f);
        [Tooltip("Units per second.")]
        public float slideSpeed = 3f;

        // ── Runtime ──────────────────────────────────────────────────────

        bool _isLocked;
        bool _isOpen;
        bool _moving;

        Transform  _moveTarget;
        Vector3    _closedPos;
        Quaternion _closedRot;
        Vector3    _openPos;
        Quaternion _openRot;

        // ── Lifecycle ────────────────────────────────────────────────────

        void Awake()
        {
            _isLocked = startsLocked;

            if (moveType == MoveType.Rotate)
            {
                if (doorPivot != null)
                {
                    _moveTarget = doorPivot;
                }
                else if (autoPivotSide != AutoPivotSide.None)
                {
                    _moveTarget = BuildAutoPivot();
                }
                else
                {
                    // Fall back to rotating own center — works but looks wrong
                    Debug.LogWarning($"[SimpleDoor] '{name}': No DoorPivot assigned and autoPivotSide = None. " +
                                     "Rotating around center — set autoPivotSide to PositiveX or NegativeX " +
                                     "for correct hinge behaviour.");
                    _moveTarget = transform;
                }
            }
            else // Slide
            {
                _moveTarget = slideTarget != null ? slideTarget
                            : doorPivot  != null ? doorPivot
                            : transform;
            }

            _closedPos = _moveTarget.localPosition;
            _closedRot = _moveTarget.localRotation;

            if (moveType == MoveType.Slide)
                _openPos = _closedPos + slideOffset;
            else
                _openRot = _closedRot * Quaternion.Euler(0f, openAngle, 0f);

            _isOpen = false;
            if (startOpen) SnapToOpen();
        }

        // Creates a pivot GO at the door's edge and re-parents the door mesh under it.
        Transform BuildAutoPivot()
        {
            float sign = autoPivotSide == AutoPivotSide.PositiveX ? 0.5f : -0.5f;

            // World-space position of the chosen edge
            Vector3 pivotWorldPos = transform.position
                                  + transform.right * sign * transform.lossyScale.x;

            // Create the pivot GO as a sibling of this door
            var pivotGO = new GameObject($"{name}_AutoPivot");
            pivotGO.transform.SetParent(transform.parent, worldPositionStays: false);
            pivotGO.transform.position = pivotWorldPos;
            pivotGO.transform.rotation = transform.rotation;

            // Re-parent this door cube under the pivot (preserving world position)
            transform.SetParent(pivotGO.transform, worldPositionStays: true);

            return pivotGO.transform;
        }

        void Update()
        {
            if (!_moving) return;

            if (moveType == MoveType.Slide)
            {
                Vector3 target = _isOpen ? _openPos : _closedPos;
                _moveTarget.localPosition = Vector3.MoveTowards(
                    _moveTarget.localPosition, target, slideSpeed * Time.deltaTime);

                if (Vector3.Distance(_moveTarget.localPosition, target) < 0.005f)
                {
                    _moveTarget.localPosition = target;
                    _moving = false;
                }
            }
            else
            {
                Quaternion target = _isOpen ? _openRot : _closedRot;
                _moveTarget.localRotation = Quaternion.RotateTowards(
                    _moveTarget.localRotation, target, rotateSpeed * Time.deltaTime);

                if (Quaternion.Angle(_moveTarget.localRotation, target) < 0.2f)
                {
                    _moveTarget.localRotation = target;
                    _moving = false;
                }
            }
        }

        // ── Public API ───────────────────────────────────────────────────

        public bool IsLocked => _isLocked;
        public bool IsOpen   => _isOpen;

        public void Lock()
        {
            _isLocked = true;
            Debug.Log($"[Door] '{name}' locked.");
        }

        public void Unlock()
        {
            _isLocked = false;
            Debug.Log($"[Door] '{name}' unlocked.");
            if (openOnUnlock) Open();
        }

        public void Open()
        {
            if (_isOpen) return;
            _isOpen = true;
            _moving = true;
            Debug.Log($"[Door] '{name}' opening.");
        }

        public void Close()
        {
            if (!_isOpen) return;
            _isOpen = false;
            _moving = true;
            Debug.Log($"[Door] '{name}' closing.");
        }

        public void Toggle()
        {
            if (_isOpen) Close(); else Open();
        }

        public void UnlockAndOpen()
        {
            _isLocked = false;
            Open();
        }

        // ── IInteractable ────────────────────────────────────────────────

        public string GetPrompt()
        {
            if (_isLocked) return "Locked";
            if (interactionMode == InteractionMode.LockedOnly) return "";
            return _isOpen ? "Close door" : "Open door";
        }

        public void Interact(UnityEngine.GameObject interactor)
        {
            if (_isLocked)
            {
                SimpleTextUI.Instance?.ShowMessage("The door is locked.", 2f);
                return;
            }

            if (interactionMode == InteractionMode.LockedOnly) return;

            if (interactionMode == InteractionMode.OpenOnlyIfUnlocked)
            {
                if (!_isOpen) { Open(); SimpleTextUI.Instance?.ShowMessage("Door opened.", 1.5f); }
                return;
            }

            if (_isOpen) { Close(); SimpleTextUI.Instance?.ShowMessage("Door closed.", 1.5f); }
            else         { Open();  SimpleTextUI.Instance?.ShowMessage("Door opened.", 1.5f); }
        }

        // ── Helpers ──────────────────────────────────────────────────────

        void SnapToOpen()
        {
            _isOpen = true;
            if (moveType == MoveType.Slide)
                _moveTarget.localPosition = _openPos;
            else
                _moveTarget.localRotation = _openRot;
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            Transform pivot = doorPivot != null ? doorPivot : transform;
            UnityEditor.Handles.color = Color.cyan;
            UnityEditor.Handles.DrawLine(
                pivot.position - pivot.up * 1.5f,
                pivot.position + pivot.up * 1.5f);
            UnityEditor.Handles.DrawWireDisc(pivot.position, pivot.up, 0.15f);
        }
#endif
    }
}
