using System; using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>The building lesson: a small practice desert, one thing at a time, with a blue drawing where the next piece goes.</summary>
    public class Tutorial
    {
        class Step { public string en, el, hen, hel; public Func<bool> done; public Action<World> show; public BKind? kind; public Func<Vector3> at; }
        readonly List<Step> steps = new List<Step>(); public int n; readonly Holo holo = new Holo(); GameObject pointer; float okT; bool ok; Game G => Game.I; World W => G.world; public int Count => steps.Count; public bool Over => n >= steps.Count;
        Building Pad => W.list.Find(b => b.kind == BKind.TradePad); Building Nth(BKind k, int i) { foreach (var b in W.list) if (b.kind == k && i-- == 0) return b; return null; }
        static readonly Vector3Int D1 = new Vector3Int(-18, 12, 1), D2 = new Vector3Int(-14, -10, 0); int snapX, snapZ; bool snapOn; public bool RotOk = true;

        /// <summary>Level ground with one long dune across it, all machines but the last ones, no storms, no worms.</summary>
        public static World Desert()
        {
            var w = new World(); w.New(4242); w.money = 20000000; w.earned = Rules.Licence[4]; w.stormIn = w.wildIn = 1e9f; w.misIn = 1e9f; w.time = Rules.DayLength * .06f; w.finds.Clear(); float h0 = w.f.Height(0, 8);
            for (int j = 0; j < Field.N; j++) for (int i = 0; i < Field.N; i++)
            {
                float x = i * Field.Size - Field.Half, z = j * Field.Size - Field.Half, d = Mathf.Max(Mathf.Max(-30 - x, x - 12), Mathf.Max(-18 - z, z - 28)); if (d > 12) continue; int c = j * Field.N + i;
                float r = (z - 1.5f) / 2.6f, y = h0 + .10f * Mathf.Sin(x * .5f + z * .3f) + 1.45f * Mathf.Exp(-r * r) * Mathf.Clamp01((-4 - x) / 5); w.f.Set(c, Mathf.Max(w.f.rock[c] + .05f, Mathf.Lerp(y, w.f.h[c], Mathf.SmoothStep(0, 1, d / 12))), false);
            }
            w.f.Count(true); w.Tick(.55f); w.ev.Clear(); return w;
        }
        public Tutorial()
        {
            void S(string en, string el, string hen, string hel, Func<bool> done, Action<World> show = null, BKind? kind = null, Func<Vector3> at = null) => steps.Add(new Step { en = en, el = el, hen = hen, hel = hel, done = done, show = show, kind = kind, at = at });
            Building d1() => Nth(BKind.Digger, 0); Building d2() => Nth(BKind.Digger, 1); bool Home(Building b) => b != null && W.Leads(b) == Pad;
            void Mach(BKind k, int x, int z, int r) { snapOn = true; snapX = x; snapZ = z; var t = new Building { kind = k, x = x, z = z, rot = r, y = W.f.Height(x + 1.5f, z + 1.5f) }; holo.Machine(W, t, 2); RotOk = G.ctl.ghost != k || G.ctl.rot == r; }
            void Line(int ax, int az, int bx, int bz) { snapOn = false; var l = W.Plan(ax, az, bx, bz, 0, false, out _); if (l.Exists(c => c.err != 0)) { var m = W.Plan(ax, az, bx, bz, 0, true, out _); if (!m.Exists(c => c.err != 0)) l = m; } holo.Line(W, l, true); }
            S("Machines have an exit, the orange chute. Put an auto digger on the blue drawing, with its big arrow the same way.", "Κάθε μηχανή έχει μία έξοδο, την πορτοκαλί. Βάλε έναν αυτόματο εκσκαφέα πάνω στο γαλάζιο σχέδιο, με το μεγάλο βέλος προς την ίδια μεριά.", "B  build menu     R  turn     left click  place", "B  μενού χτισίματος     R  στρίψιμο     αριστερό κλικ  τοποθέτηση", () => d1() != null, w => Mach(BKind.Digger, D1.x, D1.y, D1.z), BKind.Digger);
            S("It needs power. Build two solar panels anywhere nearby: power needs no cables.", "Θέλει ρεύμα. Χτίσε δύο ηλιακά πάνελ όπου θες εκεί κοντά: το ρεύμα δεν χρειάζεται καλώδια.", "B  build menu     top right: power used / made", "B  μενού χτισίματος     πάνω δεξιά: ρεύμα που ξοδεύεις / βγάζεις", () => Nth(BKind.Solar, 1) != null, w => Mach(BKind.Solar, -22, Nth(BKind.Solar, 0) == null ? 16 : 19, 0), BKind.Solar);
            S("Now a belt. Pick it, point at the digger, hold the left button, drag to the trade pad and let go. It makes its corner by itself.", "Τώρα ιμάντας. Διάλεξέ τον, σημάδεψε τον εκσκαφέα, κράτα αριστερό κλικ, σύρε ως την πίστα εμπορίου και άφησε. Τη στροφή την κάνει μόνος του.", "R while dragging: the corner goes the other way", "R όσο σέρνεις: η στροφή πάει από την άλλη", () => Home(d1()), w => { var b = d1(); if (b != null) Line(b.x + 1, b.z + 1, -1, 8); }, BKind.Belt);
            S("Watch the sand go round the corner and be sold. A belt with two red lights leads nowhere: go on from there and it turns by itself.", "Δες την άμμο να στρίβει και να πουλιέται. Ιμάντας με δύο κόκκινα φωτάκια δεν βγάζει πουθενά: συνέχισε από εκεί και στρίβει μόνος του.", "Look at any machine to read what it is missing", "Κοίτα μια μηχανή για να διαβάσεις τι της λείπει", () => W.sold[1] >= 4, null, null, () => { var p = Pad; return new Vector3(p.CX, p.y + 3, p.CZ); });
            S("A second digger, on the other side of the dune.", "Δεύτερος εκσκαφέας, από την άλλη μεριά του αμμόλοφου.", "B  build menu     R  turn", "B  μενού χτισίματος     R  στρίψιμο", () => d2() != null, w => Mach(BKind.Digger, D2.x, D2.y, D2.z), BKind.Digger);
            S("Belts climb. Drag from this digger over the dune, straight into the side of the first line: they join.", "Οι ιμάντες ανεβαίνουν. Σύρε από αυτόν τον εκσκαφέα πάνω από τον αμμόλοφο, ίσια στο πλάι της πρώτης γραμμής: ενώνονται.", "You can lay it in two goes: start again from the last belt", "Γίνεται και σε δύο φορές: ξαναρχίζεις από τον τελευταίο ιμάντα", () => Home(d2()), w => { var b = d2(); if (b != null) Line(b.x + 1, b.z + 1, b.x + 1, 13); }, BKind.Belt);
            S("To split a line, put a splitter on top of a belt, or drag a new belt out of its middle. It shares the loads between front, left and right.", "Για να χωρίσεις μια γραμμή, βάλε διαχωριστή πάνω σε ιμάντα, ή τράβα νέο ιμάντα από τη μέση της. Μοιράζει τα φορτία μπροστά, αριστερά και δεξιά.", "Its arrows show the three exits", "Τα βέλη του δείχνουν τις τρεις εξόδους", () => Nth(BKind.Splitter, 0) != null, w => { var c = Cut(); if (c != null) Mach(BKind.Splitter, c.x, c.z, c.rot); }, BKind.Splitter);
            S("A silo next to it. Loads may go in from any side and come out of the big arrow. It keeps 400 for bad days.", "Ένα σιλό δίπλα του. Τα φορτία μπαίνουν από όποια πλευρά θες και βγαίνουν από το μεγάλο βέλος. Κρατάει 400 για ώρα ανάγκης.", "B  build menu     R  turn", "B  μενού χτισίματος     R  στρίψιμο", () => Nth(BKind.Silo, 0) != null, w => { var s = Nth(BKind.Splitter, 0); if (s != null) Mach(BKind.Silo, s.x - 1, s.z + 4, 1); }, BKind.Silo);
            S("Two belts: from the splitter into the silo, and from the silo to the trade pad.", "Δύο ιμάντες: από τον διαχωριστή στο σιλό, και από το σιλό στην πίστα.", "Drag from machine to machine     X  remove", "Σύρε από μηχανή σε μηχανή     X  γκρέμισμα", () => { var s = Nth(BKind.Splitter, 0); var f = Nth(BKind.Silo, 0); return s != null && f != null && Fed(s, f) && Home(f); }, w => { var s = Nth(BKind.Splitter, 0); var f = Nth(BKind.Silo, 0); if (s == null || f == null) return; if (!Fed(s, f)) Line(s.x, s.z, s.x, f.z); else if (!Home(f)) Line(f.x + 1, f.z + 1, 1, 8); else holo.Clear(); }, BKind.Belt);
            S("Storms blow from the south-west, always. Plant three desert trees there: what stands within 7 m behind them stays clean.", "Οι θύελλες φυσάνε πάντα από νοτιοδυτικά. Φύτεψε εκεί τρία δέντρα: ό,τι είναι ως 7 μ. πίσω τους μένει καθαρό.", "They grow in two and a half minutes. E sweeps a machine clean", "Μεγαλώνουν σε δυόμισι λεπτά. Με E καθαρίζεις μια μηχανή", () => Nth(BKind.Tree, 2) != null, w => { int n = 0; while (n < 2 && Nth(BKind.Tree, n) != null) n++; Mach(BKind.Tree, -22, 8 + n * 2, G.ctl.rot); }, BKind.Tree);
        }
        bool Fed(Building s, Building f) { for (int d = 0; d < 4; d++) if (d != ((s.rot + 2) & 3) && d != s.rot && Follow(s.x + World.DX(d), s.z + World.DZ(d)) == f) return true; return false; }
        Building Follow(int x, int z) { for (int i = 0; i < 60; i++) { var b = W.At(x, z); if (b == null) return null; if (b.kind != BKind.Belt) return b; x += World.DX(b.rot); z += World.DZ(b.rot); } return null; }
        /// <summary>A good belt of the first line to put the splitter on: straight, with room to the north.</summary>
        Building Cut() { Building r = null; int best = 999; foreach (var b in W.list) if (b.kind == BKind.Belt && b.rot == 1 && W.Shape(b).turn == 0 && W.At(b.x, b.z + 1) == null && W.Follow1(b) == Pad) { int s = Mathf.Abs(b.x + 8) + (W.At(b.x, b.z - 1) != null ? 40 : 0); if (s < best) { best = s; r = b; } } return r; }

        public string Text => Over ? "" : L.T(steps[n].en, steps[n].el); public string Hint => Over ? "" : !RotOk ? L.T("Press R until the arrows point the same way", "Πάτα R ώσπου τα βέλη να δείχνουν προς την ίδια μεριά") : L.T(steps[n].hen, steps[n].hel); public bool Done => ok; public BKind? Wants => Over ? null : steps[n].kind;
        /// <summary>Near the drawing the machine in hand jumps onto it.</summary>
        public bool Snap(BKind k, ref int x, ref int z) { if (Over || !snapOn || steps[n].kind != k || Mathf.Abs(x - snapX) > 2 || Mathf.Abs(z - snapZ) > 2) return false; x = snapX; z = snapZ; return true; }
        public void Tick(float dt)
        {
            if (Over) return; var s = steps[n]; if (!ok) { RotOk = true; snapOn = false; if (s.show != null) s.show(W); else holo.Clear(); if (s.done()) { ok = true; okT = 1.6f; holo.Clear(); G.sfx.Play("up", .8f); } } else { okT -= dt; if (okT <= 0) { ok = false; n++; holo.Clear(); if (Over) { PlayerPrefs.SetInt("lesson", 1); if (pointer) pointer.SetActive(false); G.sfx.Play("rank", 1); G.hud.LessonOver(); return; } } }
            if (!pointer) { pointer = new GameObject("pointer"); pointer.AddComponent<MeshFilter>().sharedMesh = Views.Turn(.001f, 0, .34f, .62f, .13f, .62f, .13f, 1.25f, 0, 1.25f); pointer.AddComponent<MeshRenderer>().sharedMaterial = Holo.Blue; }
            Vector3 p = s.at != null ? s.at() : holo.Middle; pointer.SetActive(!ok && (s.at != null || holo.Any)); pointer.transform.SetPositionAndRotation(p + Vector3.up * (.35f + .22f * Mathf.Sin(Time.time * 3.4f)), Quaternion.Euler(0, Time.time * 60, 0));
        }
        public Vector3? Where => pointer && pointer.activeSelf ? pointer.transform.position : (Vector3?)null;
        public void End() { holo.Clear(); if (pointer) UnityEngine.Object.Destroy(pointer); }

        /// <summary>For the self-test: does what the lesson asks, by the same way as a player.</summary>
        public void Play()
        {
            if (Over || ok) return; if (snapOn) { int r = holo.LastRot; var k = steps[n].kind.Value; int e = W.Build(k, snapX, snapZ, r); if (e != 0) Debug.LogError("lesson " + (n + 1) + ": " + k + " " + e); }
            else if (holo.Last != null) foreach (var c in holo.Last) { int e = c.err != 0 ? c.err : W.Build(BKind.Belt, c.x, c.z, c.rot); if (e != 0) Debug.LogError("lesson " + (n + 1) + ": belt " + e); }
        }
    }
}
