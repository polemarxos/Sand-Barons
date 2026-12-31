using System; using System.Collections.Generic; using System.Text.RegularExpressions; using UnityEngine;
namespace SandBarons
{
    /// <summary>Every key can be another one. The game goes on asking for the old key; here it is told which one is pressed for it.</summary>
    public static class Keys
    {
        public static readonly (KeyCode k, string en, string el)[] All = {
            (KeyCode.W, "Forward", "Μπροστά"), (KeyCode.S, "Back", "Πίσω"), (KeyCode.A, "Left", "Αριστερά"), (KeyCode.D, "Right", "Δεξιά"), (KeyCode.LeftShift, "Run", "Τρέξιμο"), (KeyCode.Space, "Jump, handbrake", "Άλμα, χειρόφρενο"), (KeyCode.E, "Use", "Χρήση"), (KeyCode.F, "Light", "Φακός"), (KeyCode.H, "Hose, horn", "Λάστιχο, κόρνα"), (KeyCode.V, "Camera: eyes or behind", "Κάμερα: μάτια ή πίσω"), (KeyCode.T, "Talk", "Ομιλία"),
            (KeyCode.B, "Build", "Χτίσιμο"), (KeyCode.Tab, "Upgrades", "Αναβαθμίσεις"), (KeyCode.K, "Control panel", "Πίνακας ελέγχου"), (KeyCode.M, "Map", "Χάρτης"), (KeyCode.O, "Achievements", "Επιτεύγματα"), (KeyCode.G, "Signs", "Χειρονομίες"), (KeyCode.I, "Instruments", "Μουσικά όργανα"), (KeyCode.L, "Things for the tent", "Στολισμός σκηνής"), (KeyCode.X, "Tear down", "Γκρέμισμα"), (KeyCode.C, "Move a machine", "Μετακίνηση"), (KeyCode.U, "Better machine", "Αναβάθμιση μηχανής"), (KeyCode.R, "Turn", "Στρίψιμο"), (KeyCode.Q, "Stop, put away", "Ακύρωση"), (KeyCode.J, "Answer the radio", "Απάντηση ασυρμάτου"), (KeyCode.N, "Name of a worm", "Όνομα σκουληκιού") };
        static readonly Dictionary<KeyCode, KeyCode> map = new Dictionary<KeyCode, KeyCode>(); static readonly Dictionary<string, string> shown = new Dictionary<string, string>(); static Regex find; public static bool Changed => map.Count > 0;
        public static KeyCode To(KeyCode k) => map.Count > 0 && map.TryGetValue(k, out var v) ? v : k;
        static bool Mine(KeyCode k) { foreach (var q in All) if (q.k == k) return true; return false; }
        /// <summary>May this key be used at all? Escape, Enter and F1 stay what they are, and the two mouse buttons too.</summary>
        public static bool Fits(KeyCode k) => k != KeyCode.None && k != KeyCode.Escape && k != KeyCode.Return && k != KeyCode.KeypadEnter && k != KeyCode.F1 && k != KeyCode.Mouse0 && k != KeyCode.Mouse1 && k != KeyCode.Mouse2 && (k < KeyCode.JoystickButton0) && k != KeyCode.LeftWindows && k != KeyCode.RightWindows;
        /// <summary>If another action had that key, the two change places.</summary>
        public static bool Set(KeyCode act, KeyCode key)
        {
            if (!Fits(key) || !Mine(act)) return false; var was = To(act); if (was == key) return true; foreach (var q in All) if (q.k != act && To(q.k) == key) { Put(q.k, was); break; } Put(act, key); Save(); return true;
        }
        static void Put(KeyCode a, KeyCode k) { if (a == k) map.Remove(a); else map[a] = k; }
        public static void Reset() { map.Clear(); Save(); }
        static void Save() { var s = ""; foreach (var q in map) s += (int)q.Key + ":" + (int)q.Value + ";"; if (!AutoTest.Running) PlayerPrefs.SetString("keys", s); Fresh(); }
        public static void Load() { map.Clear(); foreach (var p in PlayerPrefs.GetString("keys", "").Split(';')) { var q = p.Split(':'); if (q.Length == 2 && int.TryParse(q[0], out int a) && int.TryParse(q[1], out int b) && Mine((KeyCode)a) && Fits((KeyCode)b)) map[(KeyCode)a] = (KeyCode)b; } Fresh(); }
        public static string Name(KeyCode k) { string s = k.ToString(); if (s.StartsWith("Alpha")) return s.Substring(5); if (s.StartsWith("Keypad")) return "Num " + s.Substring(6); if (k == KeyCode.LeftShift) return "Shift"; if (k == KeyCode.RightShift) return "R Shift"; if (k == KeyCode.LeftControl) return "Ctrl"; if (k == KeyCode.LeftAlt) return "Alt"; if (k == KeyCode.UpArrow) return "Up"; if (k == KeyCode.DownArrow) return "Down"; if (k == KeyCode.LeftArrow) return "Left"; if (k == KeyCode.RightArrow) return "Right"; if (s.StartsWith("Mouse")) return "Mouse " + (s[5] - '0' + 1); return s; }
        static void Fresh()
        {
            shown.Clear(); find = null; var l = new List<string>(); foreach (var q in All) { if (To(q.k) == q.k) continue; string n = Name(q.k); if (n == "A" || n == "W" || n == "S" || n == "D") { if (!l.Contains("WASD")) l.Add("WASD"); } else l.Add(n); } if (l.Count > 0) find = new Regex(@"(?<![\p{L}\p{N}])(" + string.Join("|", l) + @")(?![\p{L}\p{N}])");
        }
        /// <summary>The texts on screen name the keys: they have to name the new ones.</summary>
        public static string Show(string s)
        {
            if (find == null || string.IsNullOrEmpty(s) || Pad.On) return s; if (shown.TryGetValue(s, out var r)) return r; if (shown.Count > 3000) shown.Clear();
            r = find.Replace(s, m => { if (m.Value == "WASD") return Name(To(KeyCode.W)) + " " + Name(To(KeyCode.A)) + " " + Name(To(KeyCode.S)) + " " + Name(To(KeyCode.D)); foreach (var q in All) if (Name(q.k) == m.Value) return Name(To(q.k)); return m.Value; }); shown[s] = r; return r;
        }
    }
}
