using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace TccViewer
{
    /// <summary>
    /// Entrada que funciona com o Input Manager antigo e com o Input System novo (o que estiver ativo no projeto).
    /// </summary>
    public static class ViewerInput
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        private static Key Map(KeyCode k)
        {
            switch (k)
            {
                case KeyCode.W: return Key.W; case KeyCode.A: return Key.A; case KeyCode.S: return Key.S; case KeyCode.D: return Key.D;
                case KeyCode.Q: return Key.Q; case KeyCode.E: return Key.E; case KeyCode.R: return Key.R; case KeyCode.P: return Key.P;
                case KeyCode.M: return Key.M; case KeyCode.V: return Key.V; case KeyCode.H: return Key.H; case KeyCode.B: return Key.B;
                case KeyCode.C: return Key.C; case KeyCode.O: return Key.O; case KeyCode.K: return Key.K; case KeyCode.F: return Key.F;
                case KeyCode.LeftShift: return Key.LeftShift; case KeyCode.Space: return Key.Space; case KeyCode.Tab: return Key.Tab;
                case KeyCode.Escape: return Key.Escape; case KeyCode.F12: return Key.F12;
                case KeyCode.PageUp: return Key.PageUp; case KeyCode.PageDown: return Key.PageDown;
                case KeyCode.LeftBracket: return Key.LeftBracket; case KeyCode.RightBracket: return Key.RightBracket;
                default: return Key.None;
            }
        }

        public static bool Held(KeyCode k) { var kb = Keyboard.current; var key = Map(k); return kb != null && key != Key.None && kb[key].isPressed; }
        public static bool Down(KeyCode k) { var kb = Keyboard.current; var key = Map(k); return kb != null && key != Key.None && kb[key].wasPressedThisFrame; }
        public static Vector2 MouseDelta => Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
        public static bool RightMouse => Mouse.current != null && Mouse.current.rightButton.isPressed;
        public static float Scroll => Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0f;
#else
        public static bool Held(KeyCode k) => Input.GetKey(k);
        public static bool Down(KeyCode k) => Input.GetKeyDown(k);
        public static Vector2 MouseDelta => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
        public static bool RightMouse => Input.GetMouseButton(1);
        public static float Scroll => Input.mouseScrollDelta.y;
#endif
    }
}
