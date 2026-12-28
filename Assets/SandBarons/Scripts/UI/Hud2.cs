using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>The map with the numbers of every line, the achievements and the choice of a filter.</summary>
    public partial class Hud
    {
        // ---------------- the map
        Texture2D mapT; Color32[] mapC; float mapAt = -9; float zoom = 1; int mapTab; const int MN = 640; Texture2D disc; Vector2 mapMid;
        static readonly Color32 CBelt = new Color32(255, 176, 60, 255), CMach = new Color32(236, 226, 206, 255), CPower = new Color32(120, 200, 255, 255), CPad = new Color32(120, 230, 130, 255), CRail = new Color32(40, 34, 30, 255), CDock = new Color32(214, 120, 200, 255), CBad = new Color32(240, 84, 60, 255);
        static readonly Vector3 MapSun = new Vector3(-.6f, .65f, .47f).normalized;
        /// <summary>The desert from above: light and shade of the dunes, bare rock, everything that is built.</summary>
        void DrawMap()
        {
            if (!mapT) { mapT = new Texture2D(MN, MN, TextureFormat.RGBA32, true, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; mapC = new Color32[MN * MN]; } var f = w.f; Color[] land = { new Color(.80f, .60f, .38f), new Color(.66f, .64f, .66f), new Color(.82f, .64f, .44f), new Color(.74f, .40f, .26f), new Color(.42f, .43f, .47f) };
            for (int j = 0; j < MN; j++) for (int i = 0; i < MN; i++)
            {
                int x = Mathf.Min(Field.Cells, i * Field.Cells / (MN - 1)), z = Mathf.Min(Field.Cells, j * Field.Cells / (MN - 1)), q = z * Field.N + x, x1 = Mathf.Min(Field.Cells, x + 2), z1 = Mathf.Min(Field.Cells, z + 2), x0 = Mathf.Max(0, x - 2), z0 = Mathf.Max(0, z - 2); float h = f.h[q]; var n = new Vector3(f.h[z * Field.N + x0] - f.h[z * Field.N + x1], 2f, f.h[z0 * Field.N + x] - f.h[z1 * Field.N + x]).normalized; float l = .30f + .95f * Mathf.Max(0, Vector3.Dot(n, MapSun)); float X = x * .5f - Field.Half, Z = z * .5f - Field.Half; Color c = land[0]; if (f.Gen > 1) for (int k = 0; k < 4; k++) c = Color.Lerp(c, land[k + 1], Field.Land(X, Z, k)); float bare = Mathf.Clamp01(1 - (h - f.rock[q]) / .15f); c = Color.Lerp(c, new Color(.36f, .30f, .26f), bare * .85f) * l * (.93f + .012f * h); c.a = 1; mapC[j * MN + i] = c;
            }
            void Dot(float X, float Z, int r, Color32 c) { int a = (int)((X + Field.Half) / 320 * MN), b = (int)((Z + Field.Half) / 320 * MN); for (int v = -r; v <= r; v++) for (int u = -r; u <= r; u++) if (a + u >= 0 && b + v >= 0 && a + u < MN && b + v < MN && u * u + v * v <= r * r + 1) mapC[(b + v) * MN + a + u] = c; }
            foreach (var t in w.tracks) for (float s = 0; s < t.len; s += .4f) { t.At(s, out float X, out _, out float Z); Dot(X, Z, 1, CRail); }
            foreach (var b in w.list) { var c = b.broken ? CBad : b.kind == BKind.Belt || World.Split(b.kind) ? CBelt : b.kind == BKind.TradePad ? CPad : b.kind == BKind.Solar || b.kind == BKind.Turbine || b.kind == BKind.Battery ? CPower : b.kind == BKind.WormDock || b.kind == BKind.Thumper ? CDock : CMach; float st = 320f / MN; for (float Z = b.z + st * .4f; Z < b.z + b.D; Z += st) for (float X = b.x + st * .4f; X < b.x + b.W; X += st) { bool edge = b.W > 1 && (X - b.x < st || Z - b.z < st || b.x + b.W - X < st || b.z + b.D - Z < st); int a = (int)((X + Field.Half) / st), e = (int)((Z + Field.Half) / st); if (a >= 0 && e >= 0 && a < MN && e < MN) mapC[e * MN + a] = edge ? new Color32((byte)(c.r / 3), (byte)(c.g / 3), (byte)(c.b / 3), 255) : c; } }
            mapT.SetPixels32(mapC); mapT.Apply(); mapAt = Time.time;
        }
        class Line { public Building b; public float X, Z; public string name; }
        readonly List<Line> lines = new List<Line>(); float linesT = -9;
        void FindLines()
        {
            linesT = Time.time; lines.Clear(); int n = 1; foreach (var b in w.list) { if (b.worth <= 0) continue; if (b.kind == BKind.Belt) lines.Add(new Line { b = b, X = b.CX, Z = b.CZ, name = L.T("Belt line ", "Γραμμή ") + n++ }); else if (b.kind == BKind.DronePort || b.kind == BKind.MassDriver) lines.Add(new Line { b = b, X = b.CX, Z = b.CZ, name = L.T(b.Def.en, b.Def.el) }); } lines.Sort((x, y) => y.b.worth.CompareTo(x.b.worth));
        }
        static string Short(double v) => v >= 1e6 ? (v / 1e6).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "M" : v >= 10000 ? (v / 1000).ToString("0", System.Globalization.CultureInfo.InvariantCulture) + "k" : N((long)v);
        void Map()
        {
            if (Time.time - mapAt > 2.5f || !mapT) DrawMap(); if (Time.time - linesT > 1) FindLines(); if (!disc) disc = Ring(64); Box(new Rect(0, 0, W, H), new Color(0, 0, 0, .6f), false); float s = 900, tot = s + 24 + 560, x = W / 2 - tot / 2, y = 90; if (tot > W - 20) { s = W - 20 - 584; x = 10; }
            var r = new Rect(x, y, s, s); Box(new Rect(x - 8, y - 8, s + 16, s + 16), Ink); var me = G.Me; if (Event.current.type == EventType.ScrollWheel) { zoom = Mathf.Clamp(zoom * (Event.current.delta.y < 0 ? 1.25f : .8f), 1, 6); Event.current.Use(); } float half = 160 / zoom; mapMid = new Vector2(Mathf.Clamp(me.x, -160 + half, 160 - half), Mathf.Clamp(me.z, -160 + half, 160 - half)); GUI.DrawTextureWithTexCoords(r, mapT, new Rect((mapMid.x - half + 160) / 320, (mapMid.y - half + 160) / 320, 1 / zoom, 1 / zoom));
            Vector2 P(float X, float Z) => new Vector2(x + s * ((X - mapMid.x) / (2 * half) + .5f), y + s * (.5f - (Z - mapMid.y) / (2 * half))); bool In(Vector2 p, float m = 0) => p.x > x + m && p.x < x + s - m && p.y > y + m && p.y < y + s - m;
            void Mark(float X, float Z, float size, Color c, string t = null, int ts = 18) { var p = P(X, Z); if (!In(p, 4)) return; Box(new Rect(p.x - size / 2 - 2, p.y - size / 2 - 2, size + 4, size + 4), new Color(0, 0, 0, .8f)); Box(new Rect(p.x - size / 2, p.y - size / 2, size, size), c); if (t != null) Shade(new Rect(p.x - 150, p.y - size / 2 - 26, 300, 24), t, ts, Cream, true, TextAnchor.MiddleCenter); }
            if (zoom < 2.2f) { (float, float)[] at = { (0, 52), (95, 128), (-95, 128), (-95, -122), (95, -122) }; for (int i = 0; i < 5; i++) { var p = P(at[i].Item1, at[i].Item2); if (In(p, 30)) Shade(new Rect(p.x - 170, p.y - 14, 340, 28), L.T(Rules.RegionEn[i], Rules.RegionEl[i]), 21, new Color(1, 1, 1, .72f), true, TextAnchor.MiddleCenter); } }
            foreach (var c in w.caves) { bool open = w.Open(c); var p = P(c.x, c.z); if (!In(p, 16)) continue; int left = 0; foreach (var q in w.finds) if (!q.taken && World.Below(q.y) && w.CaveAt(q.x, q.z) == c) left++; Box(new Rect(p.x - 15, p.y - 15, 30, 30), new Color(.10f, .06f, .14f, .9f)); Txt(new Rect(p.x - 15, p.y - 16, 30, 30), open ? left == 0 ? "-" : "" + left : "?", 23, open ? new Color(.80f, .55f, 1) : Amber, true, TextAnchor.MiddleCenter); }
            foreach (var q in w.cars) Mark(q.x, q.z, 9, new Color(.95f, .5f, .15f)); foreach (var t in w.tracks) { t.At(t.s, out float X, out _, out float Z); Mark(X, Z, 13, new Color(1, .75f, .2f)); }
            foreach (var q in w.worms) Mark(q.x, q.z, 13, q.wild ? Red : new Color(.86f, .5f, .8f), q.wild ? L.T("Wild worm", "Άγριο σκουλήκι") : q.name, 17);
            for (int i = 0; i < lines.Count && i < 9; i++) { var p = P(lines[i].X, lines[i].Z); if (!In(p, 14)) continue; Box(new Rect(p.x - 13, p.y - 13, 26, 26), Green); Txt(new Rect(p.x - 13, p.y - 14, 26, 26), "" + (i + 1), 19, new Color(.05f, .12f, .05f), true, TextAnchor.MiddleCenter); }
            foreach (var p2 in w.players.Values) { var p = P(p2.x, p2.z); if (!In(p, 4)) continue; float a = p2.yaw * Mathf.Deg2Rad; for (int k = 1; k < 6; k++) Box(new Rect(p.x + Mathf.Sin(a) * k * 4 - 2, p.y - Mathf.Cos(a) * k * 4 - 2, 4, 4), Cream); var dot = p2.id == G.myId ? new Color(.35f, .8f, 1) : Looks.Trim[Looks.T(p2.look)]; Mark(p2.x, p2.z, 12, dot, p2.id == G.myId ? null : p2.name, 18); }
            // what is under the mouse
            var mo = Event.current.mousePosition; if (AutoTest.Running && tipAt != null) mo = P(tipAt.Value.x, tipAt.Value.y); if (r.Contains(mo)) { float X = (mo.x - x) / s * 2 * half - half + mapMid.x, Z = -(mo.y - y) / s * 2 * half + half + mapMid.y; var b = w.At(Mathf.FloorToInt(X), Mathf.FloorToInt(Z)); if (b != null) { string t1 = L.T(b.Def.en, b.Def.el), t2 = Trouble(b) ?? (b.rate > 0 ? L.T("", "") + b.rate.ToString("0") + L.T(" loads a minute, worth $", " φορτία το λεπτό, αξίας $") + N((long)(b.worth * w.Deal)) : null); float ww = Mathf.Max(Measure(t1, 21), t2 == null ? 0 : Measure(t2, 18)) + 28; var q = new Rect(Mathf.Min(mo.x + 16, x + s - ww), Mathf.Min(mo.y + 12, y + s - 66), ww, t2 == null ? 36 : 62); Box(q, new Color(Ink.r, Ink.g, Ink.b, .96f)); Txt(new Rect(q.x + 14, q.y + 4, ww - 20, 28), t1, 21, Cream, true); if (t2 != null) Txt(new Rect(q.x + 14, q.y + 32, ww - 20, 26), t2, 18, Trouble(b) != null ? Red : Amber); } }
            Shade(new Rect(x + 12, y + s - 34, 700, 26), L.T("Mouse wheel: closer.   ? = a cave, dig its mouth free", "Ρόδα ποντικιού: πιο κοντά.   ? = σπηλιά, σκάψε την είσοδό της"), 18, Cream); Side(new Rect(x + s + 24, y - 8, tot - s - 24, s + 16));
        }
        Vector2? tipAt; public void TestTip(Vector2? p, float z) { tipAt = p; zoom = z; }
        void Side(Rect r)
        {
            Box(r, new Color(Ink.r, Ink.g, Ink.b, .95f)); float x = r.x + 28, y = r.y + 20, ww = r.width - 56; Txt(new Rect(x, y, 300, 44), L.T("Your business", "Η επιχείρηση"), 34, Cream, true); if (Btn(new Rect(r.xMax - 60, r.y + 16, 44, 44), "X")) page = Page.None; y += 56;
            // money, minute by minute
            float pm = Income.PerMin; Txt(new Rect(x, y, ww, 54), "$" + N((long)pm), 46, Amber, true); Txt(new Rect(x, y + 50, ww, 26), L.T("in the last minute", "το τελευταίο λεπτό"), 19, Dim); Txt(new Rect(x, y + 8, ww, 26), "$" + N(w.earned), 24, Cream, true, TextAnchor.UpperRight); Txt(new Rect(x, y + 38, ww, 26), L.T("earned in all", "συνολικά έσοδα"), 18, Dim, false, TextAnchor.UpperRight); y += 88;
            Box(new Rect(x, y, ww, 124), new Color(0, 0, 0, .32f)); float mx = 1; foreach (float v in Income.Last) mx = Mathf.Max(mx, v); int n = Income.Last.Count; float bw = (ww - 16) / Income.Len; for (int i = 0; i < n; i++) { float h = 104 * Income.Last[i] / mx; Box(new Rect(x + ww - 8 - (n - i) * bw, y + 114 - h, bw - 2, Mathf.Max(1.5f, h)), i >= n - 12 ? Amber : new Color(1, .66f, .22f, .55f), false); } Txt(new Rect(x + 10, y + 4, 300, 22), "$" + Short(mx * 12) + L.T(" / min", " / λεπτό"), 16, Dim); Txt(new Rect(x + 10, y + 124, 200, 22), L.T("5 minutes ago", "πριν 5 λεπτά"), 16, Dim); Txt(new Rect(x, y + 124, ww - 6, 22), L.T("now", "τώρα"), 16, Dim, false, TextAnchor.UpperRight); y += 158;
            // each line
            Txt(new Rect(x, y, 300, 28), L.T("What each line brings", "Τι φέρνει κάθε γραμμή"), 23, Amber, true); y += 34; if (lines.Count == 0) { Txt(new Rect(x, y, ww, 54), L.T("Nothing reaches a trade pad by itself yet.", "Τίποτα δεν φτάνει ακόμα μόνο του σε πίστα εμπορίου."), 19, Dim, false, TextAnchor.UpperLeft, true); y += 34; }
            for (int i = 0; i < lines.Count && i < 7; i++) { var l = lines[i]; Box(new Rect(x, y + 2, 26, 26), Green); Txt(new Rect(x, y + 1, 26, 26), "" + (i + 1), 18, new Color(.05f, .12f, .05f), true, TextAnchor.MiddleCenter); float px = x + 36; bool any = false; if (l.b.kind == BKind.Belt) for (int k = 1; k < Rules.Items; k++) if ((l.b.mix >> k & 1) != 0) { if (itemPic != null) GUI.DrawTexture(new Rect(px, y - 2, 34, 34), itemPic[k], ScaleMode.ScaleToFit, true); px += 36; any = true; } if (!any) { Txt(new Rect(px, y + 2, 170, 26), l.name, 19, Cream); } Txt(new Rect(x + ww - 330, y + 3, 170, 26), l.b.rate.ToString("0") + L.T(" loads", " φορτία"), 18, Dim, false, TextAnchor.UpperRight); Txt(new Rect(x + ww - 150, y, 150, 30), "$" + N((long)(l.b.worth * w.Deal)), 22, Cream, true, TextAnchor.UpperRight); y += 34; }
            if (lines.Count > 0) Txt(new Rect(x, y, ww, 22), L.T("per minute", "το λεπτό"), 16, Dim, false, TextAnchor.UpperRight); y += 28;
            // machines
            Txt(new Rect(x, y, 300, 28), L.T("Machines", "Μηχανές"), 23, Amber, true); y += 34; int row = 0; for (int k = 0; k < (int)BKind.Count && y < r.yMax - 100; k++)
            {
                var kd = (BKind)k; if (kd == BKind.Belt || World.Split(kd) || kd == BKind.Solar || kd == BKind.Turbine || kd == BKind.Battery || kd == BKind.Lamp || kd == BKind.TradePad || kd == BKind.Outpost || kd == BKind.Hopper || kd == BKind.Silo || kd == BKind.Sonic || kd == BKind.Station) continue; int all = 0, run = 0, bad = 0; float rate = 0; foreach (var b in w.list) if (b.kind == kd) { all++; if (b.on && !b.broken) run++; if (b.broken) bad++; rate += b.rate; } if (all == 0) continue; float cx = x + (row & 1) * (ww / 2 + 8), cw = ww / 2 - 8; if (thumbs != null && thumbs[k]) GUI.DrawTexture(new Rect(cx - 4, y - 6, 46, 46), thumbs[k], ScaleMode.ScaleToFit, true); Txt(new Rect(cx + 46, y - 4, cw - 46, 22), L.T(Rules.B[k].en, Rules.B[k].el), 17, Cream, true); Txt(new Rect(cx + 46, y + 16, cw - 46, 22), run + "/" + all + (bad > 0 ? L.T(" broken ", " χαλασμένες ") + bad : L.T(" working", " δουλεύουν")) + (rate > 0 ? "  " + rate.ToString("0") + L.T("/min", "/λεπτό") : ""), 16, bad > 0 ? Red : run < all ? Amber : Green); if ((row++ & 1) == 1) y += 48;
            }
            if ((row & 1) == 1) y += 48; Txt(new Rect(x, r.yMax - 44, ww, 26), L.T("Sand left in the desert: ", "Άμμος που μένει στην έρημο: ") + (w.LeftShown * 100).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "%", 20, Cream, true);
        }

        // ---------------- pictures of what travels on belts
        Texture2D[] itemPic;
        void MakeItems()
        {
            itemPic = new Texture2D[Rules.Items]; var c = new GameObject("item cam").AddComponent<Camera>(); c.enabled = false; c.cullingMask = 1 << 30; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0, 0, 0, 0); c.fieldOfView = 20; c.allowHDR = false; c.nearClipPlane = .1f; c.farClipPlane = 50; var li = new GameObject("l").AddComponent<Light>(); li.type = LightType.Directional; li.cullingMask = 1 << 30; li.intensity = .8f; li.transform.rotation = Quaternion.Euler(42, 150, 0); var rt = RenderTexture.GetTemporary(128, 128, 24, RenderTextureFormat.ARGB32); c.targetTexture = rt; bool fog = RenderSettings.fog; RenderSettings.fog = false; var old = RenderTexture.active;
            for (int i = 1; i < Rules.Items; i++) { var g = G.views.ItemPic(i, 30); g.transform.position = new Vector3(0, 700, 0); g.transform.rotation = Quaternion.Euler(0, 30, 0); var b = g.GetComponent<MeshRenderer>().bounds; var d = Quaternion.Euler(28, 200, 0) * Vector3.forward; c.transform.position = b.center - d * b.extents.magnitude * 5.4f; c.transform.rotation = Quaternion.LookRotation(d); c.Render(); RenderTexture.active = rt; var t = new Texture2D(128, 128, TextureFormat.RGBA32, true); t.ReadPixels(new Rect(0, 0, 128, 128), 0, 0); t.Apply(); itemPic[i] = t; DestroyImmediate(g); }
            RenderTexture.active = old; RenderSettings.fog = fog; c.targetTexture = null; Destroy(c.gameObject); Destroy(li.gameObject); RenderTexture.ReleaseTemporary(rt);
        }
        int filterId; public void PickItem(int id) { filterId = id; page = Page.Filter; }
        void FilterPage()
        {
            if (!w.byId.TryGetValue(filterId, out var b)) { page = Page.None; return; } float x = W / 2 - 470, y = 290; Box(new Rect(x, y, 940, 470), new Color(Ink.r, Ink.g, Ink.b, .96f)); Txt(new Rect(x + 34, y + 20, 800, 48), L.T("What goes straight on?", "Τι να περνάει ίσια;"), 38, Cream, true); if (Btn(new Rect(x + 880, y + 18, 44, 44), "X")) page = Page.None; Txt(new Rect(x + 34, y + 72, 860, 30), L.T("The rest goes out left and right.", "Τα υπόλοιπα βγαίνουν αριστερά και δεξιά."), 22, Dim);
            for (int i = 0; i < Rules.Items; i++)
            {
                var r = new Rect(x + 34 + i % 4 * 220, y + 122 + i / 4 * 160, 208, 148); bool on = b.cargo == i, over = r.Contains(Event.current.mousePosition); if (on) Box(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Amber); Box(r, on ? new Color(.30f, .21f, .11f) : over ? new Color(.36f, .26f, .15f, .95f) : new Color(.17f, .13f, .09f, .95f)); if (i > 0 && itemPic != null) GUI.DrawTexture(new Rect(r.x + 52, r.y + 6, 104, 104), itemPic[i], ScaleMode.ScaleToFit, true); else if (i == 0) for (int k = 1; k < 5 && itemPic != null; k++) GUI.DrawTexture(new Rect(r.x + 48 + (k - 1) % 2 * 56, r.y + 4 + (k - 1) / 2 * 52, 56, 56), itemPic[k], ScaleMode.ScaleToFit, true);
                string t = i == 0 ? L.T("Everything", "Όλα") : L.T(Rules.ItemEn[i], Rules.ItemEl[i]); Txt(new Rect(r.x + 6, r.y + 112, r.width - 12, 30), char.ToUpper(t[0]) + t.Substring(1), 21, on ? Amber : Cream, true, TextAnchor.UpperCenter); if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { G.AskFilter(b.id, i); page = Page.None; }
            }
        }

        // ---------------- achievements
        Goal won; float wonT; readonly Queue<Goal> wonQ = new Queue<Goal>(); public void Won(Goal g) => wonQ.Enqueue(g);
        void WonBox()
        {
            if (Event.current.type == EventType.Repaint) { wonT -= Time.unscaledDeltaTime; if (wonT <= 0) { won = null; if (wonQ.Count > 0 && rankT <= 0 && page == Page.None) { won = wonQ.Dequeue(); wonT = 5; G.sfx.Play("rank", .7f); } } } if (won == null || page != Page.None) return; float a = Mathf.Clamp01(wonT * 2) * Mathf.Clamp01((5 - wonT) * 4), y = H - 250; Box(new Rect(W / 2 - 300, y, 600, 108), new Color(Ink.r, Ink.g, Ink.b, .92f * a)); Box(new Rect(W / 2 - 280, y + 22, 64, 64), new Color(Amber.r, Amber.g, Amber.b, a)); Star(new Rect(W / 2 - 280, y + 22, 64, 64), new Color(.16f, .10f, .03f, a)); string p = Goals.Prize(won);
            Txt(new Rect(W / 2 - 200, y + 10, 480, 24), L.T("Achievement", "Επίτευγμα"), 18, new Color(Dim.r, Dim.g, Dim.b, a * .7f)); Txt(new Rect(W / 2 - 200, y + 30, 480, 40), L.T(won.en, won.el), 31, new Color(Cream.r, Cream.g, Cream.b, a), true); Txt(new Rect(W / 2 - 200, y + 71, 480, 28), p == "" ? L.T(won.den, won.del) : L.T("New for your suit. ", "Νέο για τη στολή σου. ") + p, 20, new Color(Amber.r, Amber.g, Amber.b, a));
        }
        Texture2D star; void Star(Rect r, Color c)
        {
            if (!star) { star = new Texture2D(64, 64, TextureFormat.RGBA32, true); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float hit = 0; for (int k = 0; k < 9; k++) { float dx = x + (k % 3 + .5f) / 3 - 32, dy = y + (k / 3 + .5f) / 3 - 31, a = Mathf.Repeat(Mathf.Atan2(dx, dy), 1.2566f) - .6283f, d = Mathf.Sqrt(dx * dx + dy * dy), t = .6283f - Mathf.Abs(a); Vector2 A = new Vector2(24, 0), B = 10 * new Vector2(Mathf.Cos(.6283f), Mathf.Sin(.6283f)), p = d * new Vector2(Mathf.Cos(t), Mathf.Sin(t)), e = B - A; if (e.x * (p.y - A.y) - e.y * (p.x - A.x) > 0) hit++; } star.SetPixel(x, y, new Color(1, 1, 1, hit / 9)); } star.Apply(); }
            GUI.color = c; GUI.DrawTexture(r, star); GUI.color = Color.white;
        }
        void GoalsPage(System.Action back)
        {
            Box(new Rect(0, 0, W, H), new Color(0, 0, 0, .55f), false); const int cols = 3; float cw = 470, ch = 86, x = W / 2 - cw * cols / 2, y = 70; int rows = (Goals.All.Count + cols - 1) / cols; Box(new Rect(x - 26, y - 16, cw * cols + 42, 96 + rows * ch + 18), new Color(Ink.r, Ink.g, Ink.b, .96f)); Txt(new Rect(x, y, 600, 54), L.T("Achievements", "Επιτεύγματα"), 42, Cream, true); Txt(new Rect(x + cw * cols - 420, y + 12, 330, 36), Goals.Done + " / " + Goals.All.Count, 28, Amber, true, TextAnchor.UpperRight); if (Btn(new Rect(x + cw * cols - 58, y + 4, 44, 44), "X")) back(); y += 74;
            for (int i = 0; i < Goals.All.Count; i++)
            {
                var g = Goals.All[i]; var r = new Rect(x + i % cols * cw, y + i / cols * ch, cw - 12, ch - 10); double v = g.done ? g.max : G.playing ? Goals.Now(g, w) : 0; Box(r, g.done ? new Color(.30f, .21f, .10f, .95f) : new Color(.15f, .115f, .085f, .95f)); Box(new Rect(r.x + 10, r.y + 13, 50, 50), g.done ? Amber : new Color(0, 0, 0, .35f)); Star(new Rect(r.x + 10, r.y + 13, 50, 50), g.done ? new Color(.16f, .10f, .03f) : new Color(1, 1, 1, .16f));
                Txt(new Rect(r.x + 72, r.y + 5, 240, 28), L.T(g.en, g.el), 21, g.done ? Amber : Cream, true); Txt(new Rect(r.x + 72, r.y + 31, r.width - 84, 24), L.T(g.den, g.del), 17, Dim); string p = Goals.Prize(g); if (p != "") Txt(new Rect(r.xMax - 190, r.y + 7, 180, 24), p, 17, g.done ? Green : new Color(.75f, .85f, 1), true, TextAnchor.UpperRight); if (!g.done && g.max > 1 && G.playing) { Bar(new Rect(r.x + 72, r.y + 57, r.width - 200, 10), (float)(v / g.max), Amber); Txt(new Rect(r.xMax - 122, r.y + 50, 112, 22), N((long)v) + " / " + N((long)g.max), 15, Dim, false, TextAnchor.UpperRight); }
            }
        }
    }
}
