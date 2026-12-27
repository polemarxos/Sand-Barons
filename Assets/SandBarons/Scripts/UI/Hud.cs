using System.Collections.Generic; using System.Globalization; using UnityEngine;
namespace SandBarons
{
    /// <summary>Every screen: main menu, build menu, upgrades, pause and what is shown while playing.</summary>
    public class Hud : MonoBehaviour
    {
        enum Page { None, Build, Upgrades, Pause, Settings } Page page; int menu; string ip = "127.0.0.1"; public bool cinematic; int hostSlot; public bool MenuOpen => page != Page.None || !Game.I.playing; readonly List<(string s, int k, float t)> pops = new List<(string, int, float)>(); float rankT; int rankL; float fullT;
        Font fText, fBold; GUIStyle st; Texture2D white, round, ringT; float W, H; static readonly Color Ink = new Color(.055f, .042f, .032f, .82f), Amber = new Color(1f, .66f, .22f), Cream = new Color(.97f, .92f, .84f), Dim = new Color(.97f, .92f, .84f, .62f), Red = new Color(1f, .42f, .3f), Green = new Color(.55f, .9f, .55f);
        Texture2D[] thumbs; Game G => Game.I; World w => G.world;
        public static string N(long v) => v.ToString("N0", CultureInfo.InvariantCulture).Replace(",", L.El ? "." : ",");
        void Awake()
        {
            fText = Resources.Load<Font>("Fonts/Text"); fBold = Resources.Load<Font>("Fonts/Bold"); white = Texture2D.whiteTexture; round = Rounded(48, 12); ringT = Ring(64);
        }
        static Texture2D Rounded(int n, float r) { var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float dx = Mathf.Max(0, Mathf.Abs(x + .5f - n / 2f) - (n / 2f - r)), dy = Mathf.Max(0, Mathf.Abs(y + .5f - n / 2f) - (n / 2f - r)); t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + .5f))); } t.Apply(); return t; }
        static Texture2D Ring(int n) { var t = new Texture2D(n, n, TextureFormat.RGBA32, false); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float d = Mathf.Sqrt((x - n / 2f + .5f) * (x - n / 2f + .5f) + (y - n / 2f + .5f) * (y - n / 2f + .5f)); t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(4 - Mathf.Abs(d - n / 2f + 6)))); } t.Apply(); return t; }
        public void Begin() { page = Page.None; pops.Clear(); rankT = 0; menu = 0; }
        public void Open(string p) { page = p == "build" ? Page.Build : p == "up" ? Page.Upgrades : p == "pause" ? Page.Pause : Page.None; }
        public void Pop(string s, int kind) { pops.Add((s, kind, Time.time)); if (pops.Count > 6) pops.RemoveAt(0); }
        public void Rank(int l) { rankL = l; rankT = 6; } public void Full() { if (Time.time - fullT > 3) { fullT = Time.time; G.sfx.Play("no", .5f); Pop(L.T("Your pack is full: sell it at the trade pad", "Το σακίδιο γέμισε: πούλα την άμμο στην πίστα εμπορίου"), 2); } }
        public static string Why(int e) => e == 1 ? L.T("You need a higher licence", "Θέλει ανώτερη άδεια") : e == 2 ? L.T("Not enough money", "Δεν φτάνουν τα χρήματα") : e == 3 ? L.T("Something is already here", "Υπάρχει ήδη κάτι εδώ") : e == 4 ? L.T("Too far: build an outpost first", "Πολύ μακριά: χτίσε πρώτα φυλάκιο") : e == 5 ? L.T("The ground is too steep", "Το έδαφος έχει μεγάλη κλίση") : e == 6 ? L.T("Someone is standing here", "Στέκεται κάποιος εδώ") : L.T("The last trade pad has to stay", "Η τελευταία πίστα εμπορίου πρέπει να μείνει");
        float denyT; public void Deny(int e) { if (Time.time - denyT < .6f) return; denyT = Time.time; G.sfx.Play("no", .6f); Pop(Why(e), 2); }

        void Update()
        {
            rankT -= Time.deltaTime; pops.RemoveAll(p => Time.time - p.t > 4.5f); if (!G.playing || AutoTest.Running) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { if (page == Page.Settings) page = Page.Pause; else if (page != Page.None) page = Page.None; else if (G.ctl.ghost != null || G.ctl.removing) G.ctl.Cancel(); else page = Page.Pause; }
            if (Input.GetKeyDown(KeyCode.B)) { G.ctl.Cancel(); page = page == Page.Build ? Page.None : Page.Build; } if (Input.GetKeyDown(KeyCode.Tab)) { G.ctl.Cancel(); page = page == Page.Upgrades ? Page.None : Page.Upgrades; } G.paused = page == Page.Pause || page == Page.Settings;
        }

        // ---------------- drawing helpers
        void Box(Rect r, Color c, bool rnd = true) { if (rnd) { GUI.DrawTexture(r, white, ScaleMode.StretchToFill, true, 0, c, 0, Mathf.Min(10, r.height / 2)); } else { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; } }
        float Txt(Rect r, string s, int size, Color c, bool bold = false, TextAnchor a = TextAnchor.UpperLeft, bool wrap = false)
        {
            if (st == null) st = new GUIStyle(); st.font = bold ? fBold : fText; st.fontSize = size; st.alignment = a; st.wordWrap = wrap; st.clipping = TextClipping.Overflow; if (!wrap) while (st.fontSize > 11 && st.CalcSize(new GUIContent(s)).x > r.width) st.fontSize--; st.normal.textColor = new Color(Mathf.LinearToGammaSpace(c.r), Mathf.LinearToGammaSpace(c.g), Mathf.LinearToGammaSpace(c.b), c.a); GUI.Label(r, s, st); return wrap ? st.CalcHeight(new GUIContent(s), r.width) : st.CalcSize(new GUIContent(s)).x;
        }
        void Shade(Rect r, string s, int size, Color c, bool bold = false, TextAnchor a = TextAnchor.UpperLeft) { var q = r; q.x += 1.5f; q.y += 1.5f; Txt(q, s, size, new Color(0, 0, 0, .7f * c.a), bold, a); Txt(r, s, size, c, bold, a); }
        bool Btn(Rect r, string s, bool on = true, bool hot = false, int size = 24)
        {
            bool over = on && r.Contains(Event.current.mousePosition); Box(r, !on ? new Color(.2f, .17f, .14f, .7f) : hot ? (over ? new Color(1, .74f, .34f) : Amber) : over ? new Color(.42f, .30f, .17f, .95f) : new Color(.22f, .165f, .11f, .92f)); Txt(new Rect(r.x + 12, r.y, r.width - 24, r.height), s, size, !on ? Dim : hot ? new Color(.12f, .07f, .02f) : Cream, true, TextAnchor.MiddleCenter);
            if (on && GUI.Button(r, GUIContent.none, GUIStyle.none)) { G.sfx.Play("click", .5f); return true; } return false;
        }
        void Bar(Rect r, float k, Color c) { Box(r, new Color(0, 0, 0, .5f)); if (k > .01f) Box(new Rect(r.x + 2, r.y + 2, Mathf.Max(r.height - 4, (r.width - 4) * Mathf.Clamp01(k)), r.height - 4), c); }

        void OnGUI()
        {
            if (cinematic || w == null) return; float s = Screen.height / 1080f; GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1)); W = Screen.width / s; H = 1080; if (thumbs == null && Event.current.type == EventType.Repaint) MakeThumbs();
            if (!G.playing) { Menu(); return; } Play(); if (page == Page.Build) BuildMenu(); else if (page == Page.Upgrades) Upgrades(); else if (page == Page.Pause) Pause(); else if (page == Page.Settings) { Box(new Rect(0, 0, W, H), new Color(0, 0, 0, .5f), false); Settings(new Rect(W / 2 - 330, 230, 660, 590), () => page = Page.Pause); }
        }

        void Play()
        {
            var me = G.Me; if (me == null) return; int lv = w.LicenceLevel; Box(new Rect(28, 26, 372, 112), Ink); Txt(new Rect(48, 32, 330, 54), "$" + N(w.money), 46, Cream, true); Txt(new Rect(48, 88, 220, 26), L.T(Rules.LicenceEn[lv], Rules.LicenceEl[lv]), 20, Amber, true);
            if (lv < 4) { long a = Rules.Licence[lv], b = Rules.Licence[lv + 1]; Txt(new Rect(210, 88, 170, 26), "$" + N(w.earned) + " / " + N(b), 18, Dim, false, TextAnchor.UpperRight); Bar(new Rect(46, 114, 336, 11), (w.earned - a) / (float)(b - a), Amber); }
            if (w.powerMade > 0 || w.powerUsed > 0) { bool low = w.powerUsed > w.powerMade; Box(new Rect(W - 268, 26, 240, 60), Ink); Txt(new Rect(W - 250, 30, 204, 24), L.T("Power", "Ρεύμα"), 18, Dim); Txt(new Rect(W - 250, 29, 204, 26), w.powerUsed + " / " + w.powerMade + " kW", 21, low ? Red : Cream, true, TextAnchor.UpperRight); Bar(new Rect(W - 250, 62, 204, 12), w.powerMade == 0 ? 1 : w.powerUsed / (float)w.powerMade, low ? Red : Green); }
            // pack
            float pk = me.sand / (float)w.Pack; Box(new Rect(W / 2 - 190, H - 92, 380, 64), Ink); Txt(new Rect(W / 2 - 172, H - 88, 200, 28), L.T(Rules.ToolEn[w.Tool], Rules.ToolEl[w.Tool]), 20, Dim); Txt(new Rect(W / 2 - 28, H - 89, 200, 30), N(me.sand) + " / " + N(w.Pack), 23, pk >= 1 ? Red : Cream, true, TextAnchor.UpperRight); Bar(new Rect(W / 2 - 174, H - 54, 348, 14), pk, pk >= 1 ? Red : new Color(.88f, .62f, .34f));
            // aim
            if (page == Page.None) { var c = G.ctl; GUI.color = new Color(1, 1, 1, c.canDig || c.look != null || c.lookFind >= 0 ? .9f : .4f); GUI.DrawTexture(new Rect(W / 2 - 2.5f, H / 2 - 2.5f, 5, 5), round); if (c.removing && c.RemoveHold > 0) { GUI.color = Red; float q = 22 + 40 * (1 - c.RemoveHold / .45f); GUI.DrawTexture(new Rect(W / 2 - q, H / 2 - q, q * 2, q * 2), ringT); } GUI.color = Color.white; Look(c); }
            Goal(); float y = 158; foreach (var p in pops) { float t = Time.time - p.t, a = Mathf.Clamp01(t * 6) * Mathf.Clamp01((4.5f - t) * 2); float ww = Mathf.Min(520, Measure(p.s, 21) + 34); Box(new Rect(28, y, ww, 38), new Color(Ink.r, Ink.g, Ink.b, .8f * a)); var col = p.k == 2 ? Red : p.k == 1 ? Amber : Green; col.a = a; Txt(new Rect(45, y, ww - 30, 38), p.s, 21, col, true, TextAnchor.MiddleLeft); y += 44; }
            if (rankT > 0) { float a = Mathf.Clamp01(rankT) * Mathf.Clamp01((6 - rankT) * 3); Box(new Rect(W / 2 - 400, 180, 800, 152), new Color(Ink.r, Ink.g, Ink.b, .86f * a)); Txt(new Rect(W / 2 - 380, 190, 760, 34), L.T("New licence", "Νέα άδεια"), 24, new Color(Dim.r, Dim.g, Dim.b, a * .7f), false, TextAnchor.UpperCenter); Txt(new Rect(W / 2 - 380, 216, 760, 64), L.T(Rules.LicenceEn[rankL], Rules.LicenceEl[rankL]), 54, new Color(Amber.r, Amber.g, Amber.b, a), true, TextAnchor.UpperCenter); string u = ""; foreach (var d in Rules.B) if (d.licence == rankL) u += (u == "" ? "" : ", ") + L.T(d.en, d.el); Txt(new Rect(W / 2 - 380, 288, 760, 30), L.T("Now you can build: ", "Τώρα χτίζεις: ") + u, 20, new Color(Cream.r, Cream.g, Cream.b, a), false, TextAnchor.UpperCenter); }
            if (Game.I.net != null) { int i = 0; foreach (var p in w.players.Values) if (p.id != G.myId) { var v = G.cam.WorldToScreenPoint(new Vector3(p.x, p.y + 2.15f, p.z)); if (v.z > 0) { float s = Screen.height / 1080f; Shade(new Rect(v.x / s - 150, H - v.y / s - 24, 300, 26), p.name, 20, Cream, true, TextAnchor.MiddleCenter); } i++; } }
            if (page == Page.None && G.ctl.ghost == null && !G.ctl.removing) Shade(new Rect(30, H - 52, 700, 26), L.T("B build     Tab upgrades     X remove     Esc menu", "B χτίσιμο     Tab αναβαθμίσεις     X γκρέμισμα     Esc μενού"), 19, Cream);
        }
        float Measure(string s, int size) { if (st == null) st = new GUIStyle(); st.font = fBold; st.fontSize = size; st.wordWrap = false; return st.CalcSize(new GUIContent(s)).x; }

        void Look(PlayerCtl c)
        {
            string a = null, b = null; if (c.removing) { b = L.T("Hold left mouse on a machine to remove it (half its price back)", "Κράτα αριστερό κλικ σε μια μηχανή για να την γκρεμίσεις (παίρνεις πίσω τη μισή τιμή)"); if (c.look != null) a = L.T(c.look.Def.en, c.look.Def.el); }
            else if (c.ghost != null) { var d = Rules.Def(c.ghost.Value); int n = Mathf.Max(1, c.DragCount); a = L.T(d.en, d.el) + "  $" + N(d.cost * n); b = c.err != 0 ? Why(c.err) : c.ghost == BKind.Belt ? L.T("Hold and drag to lay a line.  R turn   Right click stop", "Κράτα και σύρε για ολόκληρη γραμμή.  R στρίψιμο   Δεξί κλικ τέλος") : L.T("Left click place   R turn   Right click stop", "Αριστερό κλικ τοποθέτηση   R στρίψιμο   Δεξί κλικ τέλος"); }
            else if (c.lookFind >= 0) { var q = w.finds[c.lookFind]; a = q.kind == FindKind.Relic ? L.T("Ancient relic", "Αρχαίο κειμήλιο") : q.kind == FindKind.Crate ? L.T("Buried crate", "Θαμμένο κιβώτιο") : L.T("Desert crystal", "Κρύσταλλος της ερήμου"); b = L.T("E  take it", "E  πάρ' το"); }
            else if (c.look != null) Describe(c.look, out a, out b); if (a == null && b == null) return; float ww = Mathf.Max(a == null ? 0 : Measure(a, 24), b == null ? 0 : Measure(b, 20)) + 44, x = W / 2 - ww / 2, y = H / 2 + 74; Box(new Rect(x, y, ww, a != null && b != null ? 70 : 42), Ink); if (a != null) { Txt(new Rect(x + 16, y + 5, ww - 32, 32), a, 24, Cream, true, TextAnchor.UpperCenter); y += 30; } if (b != null) Txt(new Rect(x + 16, y + 6, ww - 32, 28), b, 20, c.ghost != null && c.err != 0 ? Red : Amber, false, TextAnchor.UpperCenter);
        }
        void Describe(Building o, out string a, out string b)
        {
            a = L.T(o.Def.en, o.Def.el); b = null; int sand = G.Me.sand; string full = L.T("Full", "Γεμάτο"), wait = L.T("Waiting for sand", "Περιμένει άμμο"), jam = L.T("Nothing takes what it makes: put a belt in front", "Κανείς δεν παίρνει ό,τι βγάζει: βάλε ιμάντα μπροστά"), dark = L.T("No power", "Δεν έχει ρεύμα"); bool pow = o.Def.power <= 0 || w.powerMade > 0;
            switch (o.kind)
            {
                case BKind.TradePad: b = sand > 0 ? L.T("E  sell ", "E  πούλα ") + N(sand) + L.T(" sand for $", " άμμο για $") + N((long)Mathf.Max(1, sand * w.Deal)) : L.T("Bring sand here", "Φέρε εδώ την άμμο"); break; case BKind.Hopper: case BKind.Silo: b = N(o.Total) + " / " + o.Def.buffer + (sand >= 10 ? L.T("     E  empty your pack", "     E  άδειασε το σακίδιο") : ""); break;
                case BKind.Digger: b = !pow ? dark : o.turn < 0 && !o.on ? L.T("No sand left in reach: move it", "Τελείωσε η άμμος γύρω του: μετακίνησέ τον") : o.outCount >= o.Def.buffer ? jam : L.T("Working", "Δουλεύει"); break; case BKind.Furnace: b = !pow ? dark : o.on ? L.T("Making glass", "Φτιάχνει γυαλί") : o.outCount > 5 ? jam : wait; break; case BKind.Sifter: b = !pow ? dark : o.on ? L.T("Sifting spice", "Κοσκινίζει μπαχαρικό") : o.outCount > 5 ? jam : wait + " " + o.stock[1] + "/5"; break;
                case BKind.Grower: b = !pow ? dark : o.on ? L.T("Growing a crystal", "Μεγαλώνει κρύσταλλο") : o.outCount > 5 ? jam : L.T("Glass ", "Γυαλί ") + o.stock[2] + "/2   " + L.T("sand ", "άμμος ") + o.stock[1] + "/1"; break; case BKind.Thumper: b = o.on ? L.T("Calling...", "Καλεί...") : L.T("Spice ", "Μπαχαρικό ") + o.fed + " / " + Rules.SpiceToCall; break;
                case BKind.WormDock: { var q = w.worms.Find(v => v.dock == o.id); b = (q == null ? L.T("No worm yet", "Χωρίς σκουλήκι ακόμα") : q.st == WormState.Waiting ? L.T("The worm is resting", "Το σκουλήκι ξεκουράζεται") : L.T("The worm is working", "Το σκουλήκι δουλεύει")) + L.T("   spice ", "   μπαχαρικό ") + o.fed + L.T("   loads ", "   φορτία ") + o.stock[1]; break; }
                case BKind.DronePort: b = N(o.Total) + " / " + o.Def.buffer; break; case BKind.Solar: case BKind.Turbine: b = L.T("Makes power", "Βγάζει ρεύμα"); break; case BKind.Outpost: b = L.T("Build within 42 m", "Χτίζεις ως 42 μ. γύρω"); break;
            }
        }
        bool Has(BKind k) => w.list.Exists(o => o.kind == k);
        void Goal()
        {
            string g; int lv = w.LicenceLevel; var me = G.Me; bool any = me.sand >= Mathf.Min(10, w.Pack);
            if (w.earned == 0) g = !any ? L.T("Hold left mouse on the sand and dig with your spoon", "Κράτα αριστερό κλικ στην άμμο και σκάψε με το κουταλάκι σου") : L.T("Go to the trade pad, look at it and press E to sell", "Πήγαινε στην πίστα εμπορίου, κοίτα την και πάτα E για να πουλήσεις");
            else if (w.up[0] == 0) g = L.T("Save $45 and buy a trowel: Tab", "Μάζεψε $45 και πάρε μυστρί: Tab"); else if (lv < 1) g = L.T("Sell sand worth $300 to get your first building licence", "Πούλα άμμο αξίας $300 για την πρώτη σου άδεια χτισίματος"); else if (!Has(BKind.Digger) || !Has(BKind.Solar)) g = L.T("Press B: an auto digger, a solar panel, and a belt from the digger to the trade pad", "Πάτα B: αυτόματος εκσκαφέας, ηλιακό πάνελ και ιμάντας ως την πίστα εμπορίου");
            else if (lv < 2) g = L.T("Earn $4,000 in all for the Trader licence", "Βγάλε συνολικά $4.000 για την άδεια Εμπόρου"); else if (!Has(BKind.Furnace)) g = L.T("Put a glass furnace between the digger and the trade pad: glass pays twice as much", "Βάλε φούρνο γυαλιού ανάμεσα στον εκσκαφέα και την πίστα: το γυαλί πληρώνει διπλά"); else if (lv < 3) g = L.T("Earn $25,000 in all. Something is buried under every dune", "Βγάλε συνολικά $25.000. Κάτω από κάθε αμμόλοφο κάτι είναι θαμμένο"); else if (!Has(BKind.Sifter)) g = L.T("Build a spice sifter. Worms love spice", "Χτίσε κόσκινο μπαχαρικού. Τα σκουλήκια το λατρεύουν"); else if (lv < 4) g = L.T("Earn $120,000 in all and become a Sand Baron", "Βγάλε συνολικά $120.000 και γίνε Βαρόνος της Άμμου");
            else if (!Has(BKind.WormDock)) g = L.T("Build a worm dock, with a belt that brings it spice", "Χτίσε αποβάθρα σκουληκιού, με ιμάντα που της φέρνει μπαχαρικό"); else if (w.worms.Count == 0) g = L.T("Build a thumper and feed it 12 spice", "Χτίσε σφυροκόπο και δώσ' του 12 μπαχαρικά"); else { if (Time.time > clrT) { clrT = Time.time + 5; clr = w.f.Cleared(45); } g = L.T("Down to the last grain: ", "Ως τον τελευταίο κόκκο: ") + (clr * 100).ToString("0.0", CultureInfo.InvariantCulture) + L.T("% of the home basin is clear", "% της λεκάνης έχει καθαριστεί"); }
            float ww = Measure(g, 21) + 40; Box(new Rect(W / 2 - ww / 2, 26, ww, 42), Ink); Txt(new Rect(W / 2 - ww / 2 + 14, 26, ww - 28, 42), g, 21, Cream, true, TextAnchor.MiddleCenter);
        }
        float clrT, clr;

        void MakeThumbs()
        {
            thumbs = new Texture2D[(int)BKind.Count]; var c = new GameObject("thumb cam").AddComponent<Camera>(); c.enabled = false; c.cullingMask = 1 << 30; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0, 0, 0, 0); c.fieldOfView = 24; c.allowHDR = false; var li = new GameObject("l").AddComponent<Light>(); li.type = LightType.Directional; li.cullingMask = 1 << 30; li.intensity = .55f; li.transform.rotation = Quaternion.Euler(38, 150, 0); var rt = RenderTexture.GetTemporary(256, 256, 24, RenderTextureFormat.ARGB32); c.targetTexture = rt; bool fog = RenderSettings.fog; RenderSettings.fog = false; var old = RenderTexture.active; float sd = QualitySettings.shadowDistance; QualitySettings.shadowDistance = 0;
            for (int k = 0; k < thumbs.Length; k++) { var m = Model.Make(((BKind)k).ToString().ToLower(), null, null, false, 30); m.transform.position = new Vector3(0, 900, 0); var b = new Bounds(m.transform.position, Vector3.zero); foreach (var r in m.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds); var d = Quaternion.Euler(24, 215, 0) * Vector3.forward; c.transform.position = b.center - d * b.extents.magnitude * 4.6f; c.transform.rotation = Quaternion.LookRotation(d); c.nearClipPlane = .1f; c.farClipPlane = 200; c.Render(); RenderTexture.active = rt; var t = new Texture2D(256, 256, TextureFormat.RGBA32, true); t.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); t.Apply(); thumbs[k] = t; DestroyImmediate(m.gameObject); }
            RenderTexture.active = old; RenderSettings.fog = fog; QualitySettings.shadowDistance = sd; c.targetTexture = null; Destroy(c.gameObject); Destroy(li.gameObject); RenderTexture.ReleaseTemporary(rt);
        }

        void BuildMenu()
        {
            int n = (int)BKind.Count, cols = 5; float cw = 252, ch = 206, x0 = W / 2 - cols * cw / 2, y0 = 206; Box(new Rect(x0 - 26, y0 - 78, cols * cw + 40, 3 * ch + 104), new Color(Ink.r, Ink.g, Ink.b, .94f)); Txt(new Rect(x0, y0 - 66, 600, 50), L.T("Build", "Χτίσιμο"), 40, Cream, true); if (Btn(new Rect(x0 + cols * cw - 58, y0 - 64, 44, 44), "X")) page = Page.None;
            for (int i = 0; i < n; i++)
            {
                var d = Rules.B[i]; var r = new Rect(x0 + i % cols * cw, y0 + i / cols * ch, cw - 14, ch - 14); bool lic = w.LicenceLevel >= d.licence, pay = w.money >= d.cost, over = r.Contains(Event.current.mousePosition); Box(r, over && lic ? new Color(.36f, .26f, .15f, .95f) : new Color(.17f, .13f, .09f, .95f)); if (thumbs != null && thumbs[i]) { GUI.color = lic ? Color.white : new Color(.2f, .18f, .16f, .9f); GUI.DrawTexture(new Rect(r.x + 54, r.y + 2, 130, 130), thumbs[i], ScaleMode.ScaleToFit, true); GUI.color = Color.white; }
                Txt(new Rect(r.x + 10, r.y + 128, r.width - 20, 28), L.T(d.en, d.el), 21, lic ? Cream : Dim, true, TextAnchor.UpperCenter); Txt(new Rect(r.x + 10, r.y + 156, r.width - 20, 28), lic ? "$" + N(d.cost) + (d.power > 0 ? "   " + d.power + " kW" : "") : L.T("Licence: ", "Άδεια: ") + L.T(Rules.LicenceEn[d.licence], Rules.LicenceEl[d.licence]), 18, !lic ? Dim : pay ? Amber : Red, false, TextAnchor.UpperCenter);
                if (over) info = i; if (lic && GUI.Button(r, GUIContent.none, GUIStyle.none)) { G.sfx.Play("click", .5f); page = Page.None; G.ctl.Cancel(); G.ctl.ghost = (BKind)i; }
            }
            if (info >= 0) { var d = Rules.B[info]; Txt(new Rect(x0 + 190, y0 - 56, cols * cw - 270, 34), L.T(d.infoEn, d.infoEl), 21, Amber, false, TextAnchor.MiddleRight); }
        }
        int info = -1;
        void Upgrades()
        {
            float x0 = W / 2 - 560, y0 = 190; Box(new Rect(x0 - 26, y0 - 76, 1172, 740), new Color(Ink.r, Ink.g, Ink.b, .94f)); Txt(new Rect(x0, y0 - 64, 700, 50), L.T("Upgrades", "Αναβαθμίσεις"), 40, Cream, true); Txt(new Rect(x0 + 330, y0 - 50, 700, 30), L.T("Shared by the whole crew", "Ισχύουν για όλη την παρέα"), 20, Dim, false, TextAnchor.UpperRight); if (Btn(new Rect(x0 + 1078, y0 - 62, 44, 44), "X")) page = Page.None;
            int[] lic = { 0, 0, 0, 1, 2, 3, 3, 4, 1, 2 }; for (int i = 0; i < (int)Up.Count; i++)
            {
                var u = (Up)i; int l = w.up[i], c = Rules.UpCost(u, l); var r = new Rect(x0 + i % 2 * 562, y0 + i / 2 * 130, 548, 118); Box(r, new Color(.17f, .13f, .09f, .95f)); Txt(new Rect(r.x + 18, r.y + 10, 320, 32), L.T(Rules.UpEn[i], Rules.UpEl[i]), 25, Cream, true); string now, nx; Effect(u, l, out now, out nx); Txt(new Rect(r.x + 18, r.y + 44, 330, 28), now + (c >= 0 ? "   >   " + nx : ""), 19, Amber); for (int k = 0; k < Rules.UpMax(u); k++) Box(new Rect(r.x + 18 + k * 42, r.y + 86, 36, 9), k < l ? Amber : new Color(1, 1, 1, .13f));
                var b = new Rect(r.x + 366, r.y + 30, 164, 58); if (c < 0) Txt(b, L.T("Complete", "Πλήρες"), 22, Green, true, TextAnchor.MiddleCenter); else if (w.LicenceLevel < lic[i]) Txt(b, L.T("Later", "Αργότερα"), 20, Dim, false, TextAnchor.MiddleCenter); else if (Btn(b, "$" + N(c), w.money >= c, true)) G.AskBuy(u);
            }
        }
        void Effect(Up u, int l, out string a, out string b)
        {
            if (u == Up.Tool) { a = L.T(Rules.ToolEn[l], Rules.ToolEl[l]); b = l < 4 ? L.T(Rules.ToolEn[l + 1], Rules.ToolEl[l + 1]) : ""; } else if (u == Up.Pack) { a = N(Rules.PackSize[l]) + L.T(" sand", " άμμος"); b = l < 4 ? N(Rules.PackSize[l + 1]) : ""; } else { float k = u == Up.Boots ? 9 / 46f : u == Up.Worm || u == Up.Power ? .35f : u == Up.Deals ? .1f : .4f; a = "+" + Mathf.RoundToInt(k * l * 100) + "%"; b = "+" + Mathf.RoundToInt(k * (l + 1) * 100) + "%"; }
        }
        void Pause()
        {
            Box(new Rect(0, 0, W, H), new Color(0, 0, 0, .5f), false); float x = W / 2 - 190, y = 330; Txt(new Rect(W / 2 - 400, 210, 800, 90), "Sand Barons", 76, Cream, true, TextAnchor.MiddleCenter); if (Btn(new Rect(x, y, 380, 62), L.T("Continue", "Συνέχεια"), true, true)) page = Page.None; if (Btn(new Rect(x, y + 76, 380, 62), L.T("Settings", "Ρυθμίσεις"))) page = Page.Settings;
            if (SteamService.Ready && SteamService.CurrentLobby.HasValue) { if (Btn(new Rect(x, y + 152, 380, 62), L.T("Invite friends", "Κάλεσε φίλους"))) SteamService.Invite(); } else if (G.net != null && G.IsHost) Txt(new Rect(x - 100, y + 152, 580, 62), L.T("Friends join on UDP port ", "Οι φίλοι μπαίνουν στη θύρα UDP ") + UdpTransport.DefaultPort, 20, Dim, false, TextAnchor.MiddleCenter);
            if (Btn(new Rect(x, y + 228, 380, 62), G.IsHost ? L.T("Save and leave", "Αποθήκευση και έξοδος") : L.T("Leave", "Έξοδος"))) G.Leave(); Txt(new Rect(x - 200, y + 310, 780, 30), L.T("The game saves by itself every minute", "Το παιχνίδι αποθηκεύεται μόνο του κάθε λεπτό"), 19, Dim, false, TextAnchor.UpperCenter);
        }
        void Settings(Rect r, System.Action back)
        {
            Box(r, new Color(Ink.r, Ink.g, Ink.b, .95f)); Txt(new Rect(r.x + 30, r.y + 18, 500, 50), L.T("Settings", "Ρυθμίσεις"), 40, Cream, true); float y = r.y + 92; if (Row(r, ref y, L.T("Language", "Γλώσσα"), new[] { "English", "Ελληνικά" }, L.El ? 1 : 0, out int v)) { L.El = v == 1; PlayerPrefs.SetInt("lang", v); } if (Row(r, ref y, L.T("Graphics", "Γραφικά"), new[] { L.T("Low", "Χαμηλά"), L.T("Medium", "Μεσαία"), L.T("High", "Υψηλά") }, PostFx.quality, out v)) { PostFx.quality = v; PlayerPrefs.SetInt("quality", v); PostFx.Apply(); }
            float s = Slide(r, ref y, L.T("Sound", "Ήχος"), AudioListener.volume, 0, 1); if (s != AudioListener.volume) { AudioListener.volume = s; PlayerPrefs.SetFloat("vol", s); } s = Slide(r, ref y, L.T("Mouse speed", "Ταχύτητα ποντικιού"), PlayerCtl.Sens, .3f, 6); if (s != PlayerCtl.Sens) { PlayerCtl.Sens = s; PlayerPrefs.SetFloat("sens", s); } s = Slide(r, ref y, L.T("Field of view", "Οπτικό πεδίο"), G.cam.fieldOfView, 60, 95); if (s != G.cam.fieldOfView) { G.cam.fieldOfView = s; PlayerPrefs.SetFloat("fov", s); } if (Btn(new Rect(r.x + r.width / 2 - 130, r.yMax - 82, 260, 56), L.T("Back", "Πίσω"), true, true)) back();
        }
        bool Row(Rect r, ref float y, string n, string[] o, int cur, out int v) { Txt(new Rect(r.x + 30, y, 220, 50), n, 23, Cream, false, TextAnchor.MiddleLeft); v = cur; bool ch = false; float ww = 370f / o.Length; for (int i = 0; i < o.Length; i++) if (Btn(new Rect(r.x + 260 + i * ww, y, ww - 8, 50), o[i], true, i == cur, 20) && i != cur) { v = i; ch = true; } y += 72; return ch; }
        float Slide(Rect r, ref float y, string n, float v, float a, float b) { Txt(new Rect(r.x + 30, y, 230, 50), n, 23, Cream, false, TextAnchor.MiddleLeft); var q = new Rect(r.x + 262, y + 20, 360, 12); Bar(q, (v - a) / (b - a), Amber); Box(new Rect(q.x + (q.width - 24) * (v - a) / (b - a), y + 14, 24, 24), Cream); v = GUI.HorizontalSlider(new Rect(q.x, y + 6, q.width, 40), v, a, b, GUIStyle.none, GUIStyle.none); y += 72; return v; }

        void Menu()
        {
            Shade(new Rect(110, 120, 900, 130), "Sand Barons", 118, Cream, true); Box(new Rect(646, 150, 104, 44), Amber); Txt(new Rect(646, 150, 104, 44), "BETA", 27, new Color(.12f, .07f, .02f), true, TextAnchor.MiddleCenter); Shade(new Rect(116, 252, 900, 40), L.T("One spoon. One desert. Every last grain.", "Ένα κουταλάκι. Μια έρημος. Ως τον τελευταίο κόκκο."), 28, Amber, true); float x = 114, y = 350; if (G.joining) { Shade(new Rect(x, y, 700, 40), G.status, 26, Cream, true); if (Btn(new Rect(x, y + 60, 260, 58), L.T("Stop", "Ακύρωση"))) G.Leave(); return; }
            if (menu == 0) { if (Btn(new Rect(x, y, 420, 66), L.T("Play alone", "Παίξε μόνος"), true, true, 27)) { hostSlot = 0; menu = 1; } if (Btn(new Rect(x, y + 82, 420, 66), L.T("Play with friends (up to 4)", "Παίξε με φίλους (ως 4)"), true, false, 25)) menu = 2; if (Btn(new Rect(x, y + 164, 420, 66), L.T("Settings", "Ρυθμίσεις"), true, false, 25)) menu = 3; if (Btn(new Rect(x, y + 246, 420, 66), L.T("Quit", "Έξοδος"), true, false, 25)) Application.Quit(); }
            else if (menu == 1) Slots(x, y, hostSlot); else if (menu == 2)
            {
                if (Btn(new Rect(x, y, 420, 66), L.T("Host with Steam invites", "Φιλοξένησε με προσκλήσεις Steam"), SteamService.Ready, true, 24)) { hostSlot = 1; menu = 1; } if (!SteamService.Ready) Shade(new Rect(x + 440, y, 600, 66), L.T("Open Steam first, then the game", "Άνοιξε πρώτα το Steam και μετά το παιχνίδι"), 20, Cream, false, TextAnchor.MiddleLeft); if (Btn(new Rect(x, y + 82, 420, 66), L.T("Host on the local network", "Φιλοξένησε στο τοπικό δίκτυο"), true, false, 24)) { hostSlot = 2; menu = 1; }
                Box(new Rect(x, y + 164, 420, 66), Ink); GUI.SetNextControlName("ip"); if (st != null) { st.font = fText; st.fontSize = 26; st.alignment = TextAnchor.MiddleLeft; st.normal.textColor = Cream; st.wordWrap = false; ip = GUI.TextField(new Rect(x + 18, y + 164, 250, 66), ip, 40, st); } if (Btn(new Rect(x + 282, y + 170, 130, 54), L.T("Join", "Μπες"), true, true, 23)) { try { G.Join(UdpTransport.Connect(ip.Trim(), UdpTransport.DefaultPort)); } catch (System.Exception e) { G.status = e.Message; G.joining = false; } } Back(x, y + 246);
            }
            else Settings(new Rect(x, y - 30, 660, 590), () => menu = 0); if (G.status != "" && menu != 3) Shade(new Rect(x, y + 420, 900, 36), G.status, 23, Red, true); if (Updater.Status != null) Shade(new Rect(W - 760, 34, 720, 34), Updater.Status, 22, Amber, true, TextAnchor.UpperRight); Shade(new Rect(W - 440, H - 50, 410, 28), "beta  v" + Application.version, 18, Dim, false, TextAnchor.UpperRight);
        }
        void Back(float x, float y) { if (Btn(new Rect(x, y, 200, 56), L.T("Back", "Πίσω"))) menu = 0; }
        int ask = -1; void Slots(float x, float y, int how)
        {
            void Go(int i, bool fresh) { ask = -1; menu = 0; G.status = ""; if (how == 0) G.Play(i, fresh, null); else if (how == 1) G.HostSteam(i, fresh); else G.HostLan(i, fresh); }
            for (int i = 0; i < 3; i++) { bool has = Game.HasSave(i); var r = new Rect(x, y + i * 82, 420, 66); if (Btn(r, L.T("Desert ", "Έρημος ") + (i + 1) + (has ? "" : L.T("  (new)", "  (νέα)")), true, has, 25)) Go(i, false); if (has && Btn(new Rect(x + 434, y + i * 82, ask == i ? 330 : 190, 66), ask == i ? L.T("Really erase it and start over?", "Σίγουρα διαγραφή και από την αρχή;") : L.T("Start over", "Από την αρχή"), true, false, 21)) { if (ask == i) Go(i, true); else ask = i; } } Back(x, y + 252);
        }
    }
}
