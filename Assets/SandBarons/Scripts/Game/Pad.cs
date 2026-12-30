using System; using System.Runtime.InteropServices; using UnityEngine;
namespace SandBarons
{
    /// <summary>Keyboard, mouse and gamepad as one. The game asks for keys; the buttons of the pad stand in for them, a little different on foot and at the wheel.</summary>
    public static class Pad
    {
        /// <summary>The pad was the last thing used: the texts on screen name its buttons.</summary>
        public static bool On; public static bool Car, Menu, Placing, Calling; static readonly bool[] now = new bool[16], was = new bool[16]; static float lt, rt; static Vector2 dp, move, look; static int seen = -1; static bool scroll;
        public const int A = 0, B = 1, X = 2, Y = 3, LB = 4, RB = 5, Back = 6, Start = 7, LS = 8, RS = 9, LT = 10, RT = 11, Up = 12, Down = 13, Left = 14, Right = 15; /// <summary>For the self-test: buttons held down without a pad.</summary>
        public static readonly bool[] Fake = new bool[16]; public static Vector2 FakeMove, FakeLook;
        static float Ax(string n) { try { return Input.GetAxisRaw("Pad " + n); } catch { return 0; } }
        static void Poll()
        {
            if (seen == Time.frameCount) return; seen = Time.frameCount; Array.Copy(now, was, 16); move = new Vector2(Ax("LX"), Ax("LY")) + FakeMove; look = new Vector2(Ax("RX"), Ax("RY")) + FakeLook; lt = Ax("LT"); rt = Ax("RT"); dp = new Vector2(Ax("DX"), Ax("DY")); for (int i = 0; i < 10; i++) now[i] = Fake[i] || Input.GetKey(KeyCode.JoystickButton0 + i); now[LT] = lt > .4f || Fake[LT]; now[RT] = rt > .4f || Fake[RT]; now[Up] = dp.y > .5f || Fake[Up]; now[Down] = dp.y < -.5f || Fake[Down]; now[Left] = dp.x < -.5f || Fake[Left]; now[Right] = dp.x > .5f || Fake[Right];
            bool any = move.sqrMagnitude > .1f || look.sqrMagnitude > .1f; foreach (bool b in now) any |= b; if (any) On = true; else if (Mathf.Abs(Input.GetAxisRaw("Mouse X")) + Mathf.Abs(Input.GetAxisRaw("Mouse Y")) > .4f || Input.GetMouseButtonDown(0) || Input.anyKeyDown) { if (!moved) On = false; } moved = false; Cursor_();
        }
        static bool moved;
        static bool Btn(int b, bool edge) => b >= 0 && now[b] && (!edge || !was[b]);
        static int Of(KeyCode k)
        {
            if (k == KeyCode.Escape) return Menu ? B : Start; if (Menu) return -1; switch (k)
            {
                case KeyCode.E: return X; case KeyCode.F: return Car ? -1 : Right; case KeyCode.M: return Left; case KeyCode.G: return Down; case KeyCode.J: return Calling ? Back : -1; case KeyCode.H: return Car ? B : RS; case KeyCode.V: return Car ? Y : -1; case KeyCode.LeftShift: return LS; case KeyCode.Space: return A;
                case KeyCode.B: return Car ? -1 : Y; case KeyCode.Tab: return Car ? -1 : Up; case KeyCode.X: return Car ? -1 : LB; case KeyCode.R: return Car ? -1 : RB; case KeyCode.O: return -1; case KeyCode.Q: return Car ? -1 : B; case KeyCode.T: return LT; default: return -1;
            }
        }
        public static bool Get(KeyCode k) { Poll(); if (k == KeyCode.T && Car) return Input.GetKey(Keys.To(k)) || Btn(Down, false); return Input.GetKey(Keys.To(k)) || Btn(Of(k), false); } public static bool Hit(KeyCode k) { Poll(); return Input.GetKeyDown(Keys.To(k)) || Btn(Of(k), true); }
        public static bool M(int b) { Poll(); return Input.GetMouseButton(b) || !Menu && b == 0 && Btn(Car ? RB : RT, false); } public static bool MHit(int b) { Poll(); return Input.GetMouseButtonDown(b) || !Menu && (b == 0 && Btn(Car ? RB : RT, true) || b == 2 && Btn(Back, true) && !Calling || b == 1 && Placing && Btn(B, true)); }
        /// <summary>Left stick, and what the triggers do in a car.</summary>
        public static Vector2 Move { get { Poll(); return Menu ? Vector2.zero : Vector2.ClampMagnitude(move, 1); } } public static float Gas { get { Poll(); return Menu ? 0 : Mathf.Max(rt, Fake[RT] ? 1 : 0) - lt; } }
        /// <summary>Mouse and right stick. The stick turns faster the further it is pushed.</summary>
        public static Vector2 Look(float dt) { Poll(); var m = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * PlayerCtl.Sens; float l = look.magnitude; if (l > .05f && !Menu) m += look * (l * 150 * Sens * dt); return m; }
        public static float Sens = 1;
        public static string Name(string s) => !On ? s : s.Replace("E  ", "(X)  ").Replace("N  ", "").Replace("J  ", "(Back)  ");

        // ---------------- in menus the left stick moves the pointer, A clicks, the right stick is the wheel
        #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [StructLayout(LayoutKind.Sequential)] struct P { public int x, y; } [DllImport("user32.dll")] static extern bool GetCursorPos(out P p); [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y); [DllImport("user32.dll")] static extern void mouse_event(uint f, uint x, uint y, int d, UIntPtr e); static Vector2 rest;
        static void Cursor_()
        {
            if (!Menu || !Application.isFocused) return; if (move.sqrMagnitude > .03f) { moved = true; float v = Screen.height * .95f * move.magnitude * Time.unscaledDeltaTime; rest += new Vector2(move.x, -move.y) * v; int dx = (int)rest.x, dy = (int)rest.y; rest -= new Vector2(dx, dy); if ((dx != 0 || dy != 0) && GetCursorPos(out var p)) SetCursorPos(p.x + dx, p.y + dy); }
            if (now[A] && !was[A]) { mouse_event(2, 0, 0, 0, UIntPtr.Zero); moved = true; } if (!now[A] && was[A]) { mouse_event(4, 0, 0, 0, UIntPtr.Zero); moved = true; } if (Mathf.Abs(look.y) > .5f) { if (!scroll) mouse_event(0x800, 0, 0, look.y > 0 ? 120 : -120, UIntPtr.Zero); scroll = true; } else scroll = false;
        }
        #else
        static void Cursor_() { }
        #endif
    }
}
