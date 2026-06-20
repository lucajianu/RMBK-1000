using UnityEngine;

// Small white center crosshair (dot + thin plus). Hidden whenever a menu/UI is open — every
// menu (inventory, crafting, terminal, pause, document) unlocks the cursor, so we just hide
// the crosshair while the cursor is unlocked.
//
// INSPECTOR: attach to the Player (or any persistent object). Builder adds it automatically.
namespace SurvivalHorrorDemo
{
    public class Crosshair : MonoBehaviour
    {
        public float armLength = 7f;
        public float thickness = 2f;
        public float dotSize   = 3f;
        public float gap       = 3f;
        [Range(0f,1f)] public float opacity = 0.85f;

        Texture2D _tex;

        void OnGUI()
        {
            // Hidden while any menu is open (those unlock the cursor) or a document is open.
            if (Cursor.lockState != CursorLockMode.Locked) return;
            if (DocumentViewerUI.Instance != null && DocumentViewerUI.Instance.IsOpen) return;

            if (_tex == null) { _tex = new Texture2D(1,1); _tex.SetPixel(0,0,Color.white); _tex.Apply(); }

            float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, opacity);

            GUI.DrawTexture(new Rect(cx - dotSize*0.5f, cy - dotSize*0.5f, dotSize, dotSize), _tex); // dot
            GUI.DrawTexture(new Rect(cx - thickness*0.5f, cy - gap - armLength, thickness, armLength), _tex); // up
            GUI.DrawTexture(new Rect(cx - thickness*0.5f, cy + gap, thickness, armLength), _tex);             // down
            GUI.DrawTexture(new Rect(cx - gap - armLength, cy - thickness*0.5f, armLength, thickness), _tex); // left
            GUI.DrawTexture(new Rect(cx + gap, cy - thickness*0.5f, armLength, thickness), _tex);             // right

            GUI.color = prev;
        }
    }
}
