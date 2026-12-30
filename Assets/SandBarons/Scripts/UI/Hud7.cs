using System.Collections.Generic; using System.Linq; using UnityEngine;
namespace SandBarons
{
    /// <summary>Screens of 0.15: the control panel with every machine and every player, the written chat, the keys.</summary>
    public partial class Hud
    {
        // ---------------- the control panel
        class Group { public BKind k; public int n, run, bad; public float rate, worth; public string why; } readonly List<Group> groups = new List<Group>(); readonly List<(Building b, string t, bool bad, float d)> row = new List<(Building, string, bool, float)>(); float panelT; BKind panelK = BKind.Count; int panelTab, seekId; float allRate, allWorth; int allBad; Vector2 leftAt, rightAt; Building seek => seekId != 0 && w.byId.TryGetValue(seekId, out var b) ? b : null;
        /// <summary>What a machine does just now, in a few words, and whether that needs somebody.</summary>
        string State(Building b, out bool bad)
        {
            bad = true; var t = Trouble(b); if (t != null) return t; bool pow = b.Def.power <= 0 || w.powerMade > 0 || w.charge > 1; if (!pow) return L.T("No power", "Χωρίς ρεύμα"); if (b.Def.power > 0 && w.PowerRatio < .6f && b.on) return L.T("Slow: too little power", "Αργό: λίγο ρεύμα"); int cap = World.Cap(b);
            switch (b.kind)
            {
                case BKind.Digger: if (b.turn < 0 && !b.on) return L.T("No sand left", "Τελείωσε η άμμος"); if (b.Total >= cap) return L.T("Full: nothing takes its sand", "Γεμάτο: δεν φεύγει η άμμος"); break;
                case BKind.Funnel: if (b.turn < 0) return L.T("No sand left", "Τελείωσε η άμμος"); if (b.Total >= cap) return L.T("Full: nothing takes its sand", "Γεμάτο: δεν φεύγει η άμμος"); bad = false; return b.turn == 1 ? L.T("The drill moves on", "Προχωράει το τρυπάνι") : L.T("Sucks from below", "Ρουφάει από κάτω");
                case BKind.Pump: { var e = w.OutletOf(b); if (e == null) return L.T("No pipe end", "Χωρίς έξοδο σωλήνα"); if (e.Total >= World.Cap(e)) return L.T("Its pipe end is full", "Γέμισε η έξοδος του σωλήνα"); if (!b.on) return L.T("No sand left", "Τελείωσε η άμμος"); break; }
                case BKind.Silo: case BKind.Hopper: case BKind.Outlet: case BKind.WormDock: case BKind.Station: case BKind.Cable: case BKind.Tunnel: if (b.Total >= cap) return L.T("Full", "Γεμάτο"); bad = false; return N(b.Total) + " / " + N(cap);
                case BKind.Crane: if (!w.CraneReady(b, -1)) return L.T("Nothing to take from", "Δεν έχει από πού να πάρει"); if (!w.CraneReady(b, 1)) return L.T("Nothing to put into", "Δεν έχει πού να αφήσει"); break;
                case BKind.Wall: if (!w.Shelter(b.CX + Rules.WindX * 3, b.CZ + Rules.WindZ * 3)) return L.T("Buried to the top", "Θάφτηκε ως πάνω"); bad = false; return L.T("Shelters", "Προστατεύει");
                case BKind.Tree: bad = false; return b.fed < 100 ? L.T("Growing ", "Μεγαλώνει ") + b.fed + "%" : L.T("Shelters", "Προστατεύει"); case BKind.Solar: case BKind.Turbine: bad = false; return w.Sun <= 0 && b.kind == BKind.Solar ? L.T("Night", "Νύχτα") : L.T("Makes power", "Βγάζει ρεύμα");
            }
            bad = false; return b.on || b.rate > 0 ? L.T("Works", "Δουλεύει") : L.T("Waits", "Περιμένει");
        }
        void Count(bool now)
        {
            panelT -= Time.unscaledDeltaTime; if (!now && panelT > 0) return; panelT = .5f; groups.Clear(); row.Clear(); allBad = 0; allRate = allWorth = 0; var by = new Dictionary<BKind, Group>(); var why = new Dictionary<BKind, Dictionary<string, int>>(); var me = G.ctl.pos;
            foreach (var b in w.list)
            {
                if (b.kind == BKind.Belt || World.Split(b.kind)) continue; if (!by.TryGetValue(b.kind, out var g)) { by[b.kind] = g = new Group { k = b.kind }; groups.Add(g); why[b.kind] = new Dictionary<string, int>(); } string t = State(b, out bool bad); g.n++; g.rate += b.rate; g.worth += b.worth; if (bad) { g.bad++; allBad++; why[b.kind].TryGetValue(t, out int c); why[b.kind][t] = c + 1; } else if (b.on || b.rate > 0 || b.Def.power < 0) g.run++;
                if (b.kind == BKind.Digger || b.kind == BKind.Pump || b.kind == BKind.Funnel || b.kind == BKind.WormDock || b.kind == BKind.Intake) { allRate += b.kind == BKind.Pump ? 0 : b.rate; allWorth += b.kind == BKind.Pump ? 0 : b.worth; } if (b.kind == BKind.Outlet) { allRate += b.rate; allWorth += b.worth; } if (b.kind == panelK) row.Add((b, t, bad, new Vector2(b.CX - me.x, b.CZ - me.z).magnitude));
            }
            foreach (var g in groups) if (g.bad > 0) g.why = why[g.k].OrderByDescending(q => q.Value).First().Key; groups.Sort((a, b) => a.bad > 0 != b.bad > 0 ? (a.bad > 0 ? -1 : 1) : a.k.CompareTo(b.k)); row.Sort((a, b) => a.bad != b.bad ? (a.bad ? -1 : 1) : a.d.CompareTo(b.d)); if (panelK == BKind.Count && groups.Count > 0) { panelK = groups[0].k; panelT = 0; }
        }
        static string Rate(float loads) => loads.ToString("0") + L.T(" loads/min", " φορτία/λεπτό");
        void PanelPage()
        {
            if (Event.current.type == EventType.Repaint) Count(false); Box(new Rect(0, 0, W, H), new Color(0, 0, 0, .45f), false); float x = W / 2 - 790, y = 70, ww = 1580; Box(new Rect(x, y, ww, 940), new Color(Ink.r, Ink.g, Ink.b, .97f)); Txt(new Rect(x + 30, y + 16, 500, 50), L.T("Control panel", "Πίνακας ελέγχου"), 38, Cream, true);
            if (Btn(new Rect(x + 560, y + 20, 220, 46), L.T("Machines", "Μηχανήματα"), true, panelTab == 0, 22)) panelTab = 0; if (Btn(new Rect(x + 790, y + 20, 220, 46), L.T("Players", "Παίκτες"), true, panelTab == 1, 22)) panelTab = 1; if (Btn(new Rect(x + 1020, y + 20, 220, 46), L.T("Roles", "Ειδικότητες"), true, panelTab == 2, 22)) panelTab = 2; if (Btn(new Rect(x + ww - 66, y + 20, 46, 46), "X")) page = Page.None; if (panelTab == 1) { People(x, y + 90, ww); return; } if (panelTab == 2) { Roles(x, y + 100, ww); return; }
            // the whole base in one line
            float cx = x + 30; void Cell(string t, string v, Color c, float q) { Box(new Rect(cx, y + 84, q - 12, 74), new Color(.17f, .13f, .09f, .95f)); Txt(new Rect(cx + 16, y + 88, q - 44, 24), t, 17, Dim); Txt(new Rect(cx + 16, y + 110, q - 44, 40), v, 27, c, true); cx += q; }
            Cell(L.T("Dug by machines", "Σκάβουν τα μηχανήματα"), Rate(allRate), Cream, 390); Cell(L.T("Worth", "Αξία"), "$" + N((long)(allWorth * w.Deal)) + L.T(" a minute", " το λεπτό"), Amber, 390); Cell(L.T("Power", "Ρεύμα"), w.powerUsed + " / " + w.powerMade + " kW" + (w.Store > 0 ? "   " + Mathf.RoundToInt(w.charge / w.Store * 100) + "%" : ""), w.powerUsed > w.powerMade ? Red : Cream, 380); Cell(L.T("Need you", "Σε χρειάζονται"), allBad == 0 ? L.T("none", "κανένα") : N(allBad), allBad == 0 ? Green : Red, 372);
            if (groups.Count == 0) { Txt(new Rect(x + 30, y + 200, 900, 40), L.T("Nothing is built yet: B opens the build menu", "Δεν έχεις χτίσει τίποτα ακόμα: με B ανοίγει το χτίσιμο"), 24, Dim); return; }
            var lv = new Rect(0, 0, 800, groups.Count * 76); leftAt = GUI.BeginScrollView(new Rect(x + 30, y + 176, 820, 740), leftAt, lv, false, false, GUIStyle.none, GUIStyle.none);
            for (int i = 0; i < groups.Count; i++)
            {
                var g = groups[i]; var r = new Rect(0, i * 76, 806, 70); bool cur = g.k == panelK, over = r.Contains(Event.current.mousePosition); Box(r, cur ? new Color(.36f, .26f, .15f, .97f) : over ? new Color(.27f, .20f, .13f, .95f) : new Color(.17f, .13f, .09f, .95f)); if (thumbs != null && thumbs[(int)g.k]) GUI.DrawTexture(new Rect(8, r.y + 2, 66, 66), thumbs[(int)g.k], ScaleMode.ScaleToFit); var d = Rules.Def(g.k);
                Txt(new Rect(88, r.y + 6, 380, 32), L.T(d.en, d.el) + "  x" + g.n, 24, Cream, true); Txt(new Rect(88, r.y + 38, 420, 26), g.bad > 0 ? (g.bad == g.n ? "" : g.bad + ": ") + g.why : g.run > 0 ? L.T("all is well", "όλα καλά") : L.T("waiting", "περιμένουν"), 19, g.bad > 0 ? Red : Dim); if (g.rate > 0) { Txt(new Rect(520, r.y + 6, 270, 30), Rate(g.rate), 20, Cream, false, TextAnchor.UpperRight); Txt(new Rect(520, r.y + 36, 270, 28), "$" + N((long)(g.worth * w.Deal)) + L.T(" a min", " το λεπτό"), 19, Amber, false, TextAnchor.UpperRight); }
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { panelK = g.k; panelT = 0; rightAt = Vector2.zero; G.sfx.Play("click", .5f); }
            }
            GUI.EndScrollView(); Building go = null; var def = panelK < BKind.Count ? Rules.Def(panelK) : null; if (def != null) Txt(new Rect(x + 880, y + 172, 660, 40), L.T(def.en, def.el), 28, Cream, true);
            rightAt = GUI.BeginScrollView(new Rect(x + 880, y + 216, 680, 700), rightAt, new Rect(0, 0, 660, row.Count * 62), false, false, GUIStyle.none, GUIStyle.none); for (int i = 0; i < row.Count; i++)
            {
                var q = row[i]; var r = new Rect(0, i * 62, 664, 56); if (r.y + 60 < rightAt.y || r.y > rightAt.y + 700) continue; Box(r, new Color(.17f, .13f, .09f, .95f)); Box(new Rect(0, r.y, 6, 56), q.bad ? Red : Green); Txt(new Rect(22, r.y + 3, 440, 28), q.t, 20, q.bad ? Red : Cream, true); Txt(new Rect(22, r.y + 30, 440, 24), Mathf.RoundToInt(q.d) + L.T(" m away", " μ. μακριά") + (World.Better(q.b.kind) > 0 ? L.T("    level ", "    επίπεδο ") + (q.b.lv + 1) : "") + (q.b.rate > 0 ? "    " + Rate(q.b.rate) : ""), 17, Dim); if (Btn(new Rect(480, r.y + 7, 176, 42), seekId == q.b.id ? L.T("Stop showing", "Μην το δείχνεις") : L.T("Show me", "Δείξ' το μου"), true, seekId == q.b.id, 18)) go = q.b;
            }
            GUI.EndScrollView(); if (go != null) { if (seekId == go.id) seekId = 0; else { seekId = go.id; page = Page.None; } }
        }
        /// <summary>The way to the machine that was picked in the panel. It goes out when he stands before it.</summary>
        void Seek() { var b = seek; if (b == null || World.Below(G.Me.y)) { if (b == null) seekId = 0; return; } if (new Vector2(b.CX - G.ctl.pos.x, b.CZ - G.ctl.pos.z).magnitude < 3.5f + Mathf.Max(b.W, b.D) * .5f) { seekId = 0; return; } Point(new Vector3(b.CX, b.y + Mathf.Min(3.5f, Views.Solid[(int)b.kind]) + .6f, b.CZ), L.T(b.Def.en, b.Def.el), new Color(.45f, .85f, 1)); }

        // ---------------- who did what
        void People(float x, float y, float ww)
        {
            var l = w.deeds.OrderByDescending(d => d.dug + d.mach).ToList(); var here = new HashSet<string>(w.players.Values.Select(p => string.IsNullOrEmpty(p.name) ? "Baron" : p.name)); if (l.Count == 0) { Txt(new Rect(x + 30, y + 40, 900, 40), L.T("Nobody has done anything yet", "Κανείς δεν έχει κάνει κάτι ακόμα"), 24, Dim); return; }
            string[] head = { L.T("Player", "Παίκτης"), L.T("Sand by hand", "Άμμος με το χέρι"), L.T("Sand by his machines", "Από μηχανές του"), L.T("Money by hand", "Λεφτά με το χέρι"), L.T("Built", "Έχτισε"), L.T("Repaired", "Επισκεύασε"), L.T("Treasures", "Θησαυροί"), L.T("Hits", "Χτυπήματα"), L.T("Walked", "Περπάτησε"), L.T("Time", "Ώρα") }; float[] at = { 30, 290, 480, 690, 880, 980, 1100, 1210, 1330, 1450, 1560 };
            for (int i = 0; i < head.Length; i++) Txt(new Rect(x + at[i], y, at[i + 1] - at[i] - 10, 30), head[i], 17, Dim, false, i == 0 ? TextAnchor.UpperLeft : TextAnchor.UpperRight); double[] V(Deed d) => new[] { d.dug, d.mach, d.cash, d.built, d.repaired, d.finds, d.hits, d.walked, d.time }; var best = new double[9]; foreach (var d in l) { var v = V(d); for (int i = 0; i < 9; i++) best[i] = System.Math.Max(best[i], v[i]); }
            for (int k = 0; k < l.Count && k < 12; k++)
            {
                var d = l[k]; float q = y + 34 + k * 66; Box(new Rect(x + 20, q, ww - 40, 58), d.name == G.Me?.name ? new Color(.30f, .22f, .13f, .97f) : new Color(.17f, .13f, .09f, .95f)); Txt(new Rect(x + 34, q, 246, 58), d.name, 23, here.Contains(d.name) ? Cream : Dim, true, TextAnchor.MiddleLeft); var v = V(d);
                string M3(double u) => (u * Rules.UnitVolume).ToString(u < 10000 ? "0.0" : "N0", L.El ? el : System.Globalization.CultureInfo.InvariantCulture) + " m³"; string[] s = { M3(v[0]), M3(v[1]), "$" + N(d.cash), N(d.built), N(d.repaired), N(d.finds), N(d.hits), d.walked >= 1000 ? (d.walked / 1000).ToString("0.0", L.El ? el : System.Globalization.CultureInfo.InvariantCulture) + " km" : (int)d.walked + " m", (int)(d.time / 3600) + ":" + ((int)(d.time / 60) % 60).ToString("00") };
                for (int i = 0; i < 9; i++) Txt(new Rect(x + at[i + 1], q, at[i + 2 > 10 ? 10 : i + 2] - at[i + 1] - 10, 58), s[i], 20, v[i] > 0 && v[i] >= best[i] && l.Count > 1 ? Amber : Cream, v[i] > 0 && v[i] >= best[i] && l.Count > 1, TextAnchor.MiddleRight);
            }
            Txt(new Rect(x + 30, y + 800, 1000, 30), L.T("The best of each column is in gold. Whoever is not here now is grey.", "Ο πρώτος σε κάθε στήλη είναι χρυσός. Όποιος δεν παίζει τώρα είναι γκρι."), 18, Dim);
        }
        static readonly System.Globalization.CultureInfo el = new System.Globalization.CultureInfo("en-US") { NumberFormat = { NumberDecimalSeparator = ",", NumberGroupSeparator = "." } };

        // ---------------- written words
        readonly List<(string who, string s, bool mine, float t)> talk = new List<(string, string, bool, float)>(); string sayS = ""; int sayAt; public void Heard(string who, string s, bool mine) { talk.Add((who, s, mine, Time.unscaledTime)); if (talk.Count > 40) talk.RemoveAt(0); }
        public void TestSay(string s) { page = s == null ? Page.None : Page.Chat; sayS = s ?? ""; } public int Heard_ => talk.Count; public string LastHeard => talk.Count == 0 ? "" : talk[talk.Count - 1].who + ": " + talk[talk.Count - 1].s;
        public void TestTab(int t) { panelTab = t; }
        public bool CanSay => G.net != null && G.playing;
        void Talk()
        {
            bool open = page == Page.Chat; float y = H - 200; int n = 0; for (int i = talk.Count - 1; i >= 0 && n < (open ? 12 : 6); i--, n++)
            {
                var q = talk[i]; float age = Time.unscaledTime - q.t, a = open ? 1 : Mathf.Clamp01((12 - age) * .8f); if (a <= 0) break; float nw = Measure(q.who + ":", 20) + 8; st.font = fText; st.fontSize = 20; st.wordWrap = true; float h = Mathf.Max(28, st.CalcHeight(new GUIContent(q.s), 600 - nw)); st.wordWrap = false; y -= h + 6; Box(new Rect(24, y, 640, h + 4), new Color(Ink.r, Ink.g, Ink.b, .62f * a)); raw = true; Txt(new Rect(38, y + 1, nw, 28), q.who + ":", 20, new Color(q.mine ? Amber.r : .45f, q.mine ? Amber.g : .85f, q.mine ? Amber.b : 1, a), true); Txt(new Rect(38 + nw, y + 1, 600 - nw, h), q.s, 20, new Color(Cream.r, Cream.g, Cream.b, a), false, TextAnchor.UpperLeft, true); raw = false;
            }
            if (!open) return; var e = Event.current; bool send = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) && Time.frameCount > sayAt + 1; var r = new Rect(24, H - 190, 640, 50); Box(r, new Color(.17f, .13f, .09f, .97f)); st.font = fText; st.fontSize = 22; st.alignment = TextAnchor.MiddleLeft; st.wordWrap = false; st.normal.textColor = Cream; st.clipping = TextClipping.Clip; GUI.SetNextControlName("say"); sayS = GUI.TextField(new Rect(r.x + 14, r.y, r.width - 28, r.height), sayS, Game.MaxSay, st); GUI.FocusControl("say"); st.clipping = TextClipping.Overflow; Txt(new Rect(24, H - 138, 640, 24), L.T("Enter sends     Esc closes", "Enter στέλνει     Esc κλείνει"), 16, Dim); if (send) { G.Say(sayS); sayS = ""; page = Page.None; e.Use(); }
        }
        void ChatKey() { if (!Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.KeypadEnter)) return; if (page != Page.None || !CanSay) return; G.ctl.Cancel(); sayS = ""; sayAt = Time.frameCount; page = Page.Chat; }

        // ---------------- the keys
        int asking = -1; bool raw; void KeyWait()
        {
            if (asking < 0) return; if (Input.GetKeyDown(KeyCode.Escape)) { asking = -1; escaped = Time.frameCount; return; } if (!Input.anyKeyDown) return; foreach (KeyCode k in System.Enum.GetValues(typeof(KeyCode))) if (Keys.Fits(k) && Input.GetKeyDown(k)) { Keys.Set(Keys.All[asking].k, k); G.sfx.Play("up", .6f); asking = -1; return; }
        }
        int escaped = -9; void KeysPage(System.Action back)
        {
            float x = W / 2 - 560, y = 100; Box(new Rect(x, y, 1120, 880), new Color(Ink.r, Ink.g, Ink.b, .96f)); Txt(new Rect(x + 30, y + 16, 500, 50), L.T("Keys", "Πλήκτρα"), 40, Cream, true); Txt(new Rect(x + 300, y + 28, 790, 30), L.T("Click one, then press the key you want. Two that meet change places", "Κάνε κλικ σε ένα και πάτα το πλήκτρο που θέλεις. Αν το έχει άλλο, αλλάζουν θέση"), 19, Dim, false, TextAnchor.UpperRight); raw = true;
            for (int i = 0; i < Keys.All.Length; i++) { var q = Keys.All[i]; var r = new Rect(x + 30 + i / 12 * 535, y + 84 + i % 12 * 58, 525, 52); Box(r, new Color(.17f, .13f, .09f, .95f)); Txt(new Rect(r.x + 16, r.y, 280, 52), L.T(q.en, q.el), 21, Cream, false, TextAnchor.MiddleLeft); if (Btn(new Rect(r.x + 325, r.y + 6, 190, 40), asking == i ? L.T("Press a key...", "Πάτα πλήκτρο...") : Keys.Name(Keys.To(q.k)), true, asking == i || Keys.To(q.k) != q.k, 20)) asking = asking == i ? -1 : i; }
            Txt(new Rect(x + 30, y + 786, 560, 30), L.T("Esc menu     F1 help     Enter chat     middle mouse button: mark a spot", "Esc μενού     F1 βοήθεια     Enter chat     μεσαίο κουμπί ποντικιού: σημάδι"), 18, Dim); raw = false; if (Btn(new Rect(x + 30, y + 812, 300, 52), L.T("As they were", "Όπως ήταν"), Keys.Changed, false, 22)) { Keys.Reset(); asking = -1; } if (Btn(new Rect(x + 830, y + 812, 260, 52), L.T("Back", "Πίσω"), true, true)) { asking = -1; back(); }
        }
    }
}
