using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>What came with 0.10 on screen: the goals of the first hour, the hose, workers, the log of the ship, the list of open games, the guests.</summary>
    public partial class Hud
    {
        // ---------------- the first hour, one goal after the other
        static readonly string[,] steps = {
            { "Fill your backpack", "Hold the left mouse button on the sand", "Γέμισε το σακίδιο", "Κράτα το αριστερό κλικ πάνω στην άμμο" },
            { "Sell your sand", "Look at the trade pad and press E", "Πούλα την άμμο σου", "Κοίτα την πίστα εμπορίου και πάτα E" },
            { "Buy a trowel", "Tab opens the upgrades. It digs four times as much", "Αγόρασε μυστρί", "Με Tab ανοίγουν οι αναβαθμίσεις. Σκάβει τετραπλάσια" },
            { "Buy a bigger backpack", "Tab. Fewer walks to the trade pad", "Αγόρασε μεγαλύτερο σακίδιο", "Με Tab. Λιγότερα πήγαινε-έλα" },
            { "Earn $300 in all", "Then you get your first building licence", "Βγάλε συνολικά $300", "Τότε παίρνεις την πρώτη άδεια χτισίματος" },
            { "Build a solar panel", "B opens the build menu. No cables needed", "Χτίσε ηλιακό πάνελ", "Με B ανοίγει το χτίσιμο. Δεν χρειάζονται καλώδια" },
            { "A digger that sells by itself", "Build an auto digger, then drag a belt from its orange exit to the trade pad", "Εκσκαφέας που πουλάει μόνος του", "Χτίσε αυτόματο εκσκαφέα και τράβα ιμάντα από την πορτοκαλί έξοδο ως την πίστα" },
            { "Three diggers", "Each needs 3 kW: add solar panels, and a battery for the night", "Τρεις εκσκαφείς", "Ο καθένας θέλει 3 kW: βάλε κι άλλα ηλιακά, και μια μπαταρία για τη νύχτα" },
            { "Sell 30 loads of red or black sand", "Dig deeper: red pays 2.5 times, black near the floor 6 times", "Πούλα 30 φορτία κόκκινη ή μαύρη άμμο", "Σκάψε πιο βαθιά: η κόκκινη πληρώνει 2,5 φορές, η μαύρη κοντά στον πάτο 6 φορές" },
            { "Buy the spade", "Tab. One scoop fills half a small backpack", "Αγόρασε το φτυάρι", "Με Tab. Μια φτυαριά κάνει για τρεις με το μυστρί" },
            { "Earn $5,000 in all", "The Trader licence opens cars, silos and more trade pads", "Βγάλε συνολικά $5.000", "Η άδεια Εμπόρου ανοίγει οχήματα, σιλό και κι άλλες πίστες" },
            { "Be ready for the storm", "It comes from the south-west: a tree or a blower before your machines", "Ετοιμάσου για τη θύελλα", "Έρχεται από νοτιοδυτικά: δέντρο ή φυσητήρας μπροστά στις μηχανές" },
            { "Take something out of a cave", "Dig its mouth free, step in and take what shines", "Πάρε κάτι από μια σπηλιά", "Ξέθαψε την είσοδο, μπες μέσα και πάρε ό,τι λάμπει" },
            { "Buy the sand vacuum", "Tab. With a hose on it (H) your backpack stays empty", "Αγόρασε τον ρουφηχτήρα άμμου", "Με Tab. Με λάστιχο (H) το σακίδιο δεν γεμίζει ποτέ" },
            { "Earn $40,000 in all", "More diggers, a second trade pad, red and black sand", "Βγάλε συνολικά $40.000", "Κι άλλοι εκσκαφείς, δεύτερη πίστα, κόκκινη και μαύρη άμμος" },
            { "Get a vehicle", "B, at the very end: a buggy, a truck or a bulldozer", "Πάρε ένα όχημα", "B, στο τέλος της λίστας: μπάγκι, φορτηγό ή μπουλντόζα" },
            { "Dig out a house of the old city", "When the sand round it is gone, somebody moves in", "Ξέθαψε ένα σπίτι της παλιάς πόλης", "Όταν φύγει η άμμος γύρω του, έρχεται κάποιος να μείνει" },
            { "Hire your first worker", "Tab, last box. He digs and repairs by himself", "Πάρε τον πρώτο σου εργάτη", "Tab, τελευταίο κουτί. Σκάβει και επισκευάζει μόνος του" } };
        float stepT; int stepN, stepPay; public void Stepped(int n, int pay) { stepT = 4.2f; stepN = n; stepPay = pay; if (!G.IsHost) w.step = Mathf.Max(w.step, n + 1); }
        /// <summary>The card at the top. False when there is no goal left to show.</summary>
        int stepShown = -1; float stepNew;
        /// <summary>After a while the goal is only one line.</summary>
        void SmallStep(int s, long have, long need) { goalH = 32; string t = (s + 1) + "/" + World.Steps + "   " + L.T(steps[s, 0], steps[s, 2]) + (need > 1 ? "   " + N(have) + " / " + N(need) : ""); float q = Measure(t, 18) + 34; Box(new Rect(W / 2 - q / 2, 22, q, 32), Soft); Txt(new Rect(W / 2 - q / 2, 22, q, 32), t, 18, Cream, true, TextAnchor.MiddleCenter); }
        bool StepCard(Player me)
        {
            stepT -= Time.deltaTime * (Event.current.type == EventType.Repaint ? 1 : 0); const float ww = 640; float x = W / 2 - ww / 2; if (stepT > 0 && stepN < World.Steps) { goalH = 84; Box(new Rect(x, 22, ww, 84), new Color(.13f, .20f, .10f, .92f)); Txt(new Rect(x + 22, 28, ww - 44, 34), L.T("Done: ", "Έγινε: ") + L.T(steps[stepN, 0], steps[stepN, 2]), 26, Green, true, TextAnchor.UpperCenter); Txt(new Rect(x + 22, 64, ww - 44, 30), "+$" + N(stepPay), 25, Amber, true, TextAnchor.UpperCenter); return true; }
            if (w.step >= World.Steps || w.tier > 0 || w.ending > 0) return false; int s = w.step; w.StepNow(out long have, out long need); if (s != stepShown) { stepShown = s; stepNew = Time.time; } if (Time.time - stepNew > 25 && s > 2) { SmallStep(s, have, need); goto where; } float hh = need > 1 ? 104 : 86; goalH = hh; Box(new Rect(x, 22, ww, hh), new Color(Ink.r, Ink.g, Ink.b, .74f)); Txt(new Rect(x + 22, 28, 130, 26), L.T("Goal ", "Στόχος ") + (s + 1) + " / " + World.Steps, 18, Amber, true); Txt(new Rect(x + ww - 132, 28, 110, 26), "+$" + N(World.StepPay[s]), 19, Green, true, TextAnchor.UpperRight); Txt(new Rect(x + 140, 26, ww - 280, 34), L.T(steps[s, 0], steps[s, 2]), 26, Cream, true, TextAnchor.UpperCenter); Txt(new Rect(x + 22, 62, ww - 44, 30), Pad.Name(L.T(steps[s, 1], steps[s, 3])), 20, Dim, false, TextAnchor.UpperCenter); if (need > 1) { Bar(new Rect(x + 22, 96, ww - 160, 13), have / (float)need, Amber); Txt(new Rect(x + ww - 132, 89, 110, 26), N(have) + " / " + N(need), 18, Cream, true, TextAnchor.UpperRight); }
            // where to go
            where: GUI.matrix = goalM;
            if (page != Page.None || me.veh != 0) return true; if (s == 1 || s == 0 && me.sand >= w.PackOf(me)) { foreach (var b in w.list) if (b.kind == BKind.TradePad) { Point(new Vector3(b.CX, b.y + 1.6f, b.CZ), L.T("Trade pad", "Πίστα εμπορίου"), Amber, 5); break; } }
            else if (s == 12) { Cave c = null; float bd = 1e9f; foreach (var q in w.caves) if (!q.tomb && !q.hull) { float d = new Vector2(q.x - me.x, q.z - me.z).magnitude; if (d < bd) { bd = d; c = q; } } if (c != null) Point(new Vector3(c.x, w.f.Height(c.x, c.z) + 1.5f, c.z), L.T("Cave", "Σπηλιά"), new Color(.80f, .55f, 1), 5); }
            else if (s == 16) { int bi = -1; float bd = 1e9f; for (int i = 0; i < w.props.Count && i < 64; i++) if (w.props[i].kind < 3 && !w.Lives(i)) { var q = w.props[i]; float d = new Vector2(q.x - me.x, q.z - me.z).magnitude + w.Round(q) * 14; if (d < bd) { bd = d; bi = i; } } if (bi >= 0) { var q = w.props[bi]; Point(new Vector3(q.x, Mathf.Max(q.y + q.h, w.f.Height(q.x, q.z)) + 1.5f, q.z), L.T("Old house: ", "Παλιό σπίτι: ") + P1(w.Round(q)) + L.T(" m of sand round it", " μ. άμμος γύρω"), Amber, 6); } } return true;
        }

        // ---------------- hose and sweeping
        public static string HoseWhy(World w) => w.Tool < 3 ? L.T("A hose needs the sand vacuum: Tab", "Το λάστιχο θέλει τον ρουφηχτήρα άμμου: Tab") : w.up[(int)Up.Hose] < 1 ? L.T("Buy a vacuum hose first: Tab", "Αγόρασε πρώτα λάστιχο για τον ρουφηχτήρα: Tab") : L.T("Too far: stand next to it", "Πολύ μακριά: στάσου δίπλα του");
        float sweptT; long sweptV; public void Swept(int v) { if (Time.time - sweptT > 2.5f) sweptV = 0; sweptV += v; sweptT = Time.time; }
        void Sweeping(Player me)
        {
            float y = H - 172; if (Time.time - sweptT < 2.5f && sweptV > 0) { float a = Mathf.Clamp01((2.5f - Time.time + sweptT) * 2); string s = "+$" + N(sweptV); Shade(new Rect(W / 2 - 200, y - 6, 400, 34), s, 28, new Color(Green.r, Green.g, Green.b, a), true, TextAnchor.MiddleCenter); y -= 38; } if (me.hose != 0 && w.HoseEnd(me, out float hx, out _, out float hz)) { float d = new Vector2(hx - me.x, hz - me.z).magnitude; string s = L.T("Hose ", "Λάστιχο ") + d.ToString("0") + " / " + w.HoseReach.ToString("0") + L.T(" m     H take it off", " μ.     H βγάλ' το"); float ww = Measure(s, 19) + 34; Box(new Rect(W / 2 - ww / 2, y - 6, ww, 32), Ink); Txt(new Rect(W / 2 - ww / 2, y - 6, ww, 32), s, 19, d > w.HoseReach - 3 ? Red : Cream, true, TextAnchor.MiddleCenter); }
        }
        bool ThinHere(Player me) => w.Thin(me.x, me.z) && w.f.Height(me.x, me.z) - w.f.Rock(me.x, me.z) > .04f;

        // ---------------- workers: the last box of the upgrades
        void CrewBox(Rect r)
        {
            int n = w.Workers, free = w.Folk - n; Box(r, new Color(.20f, .155f, .10f, .97f)); Txt(new Rect(r.x + 18, r.y + 6, 330, 32), L.T("Workers from the city", "Εργάτες από την πόλη"), 25, Cream, true); Txt(new Rect(r.x + 18, r.y + 38, 340, 28), n > 0 ? n + L.T(" at work, $", " δουλεύουν, $") + N(n * World.Wage) + L.T(" a minute", " το λεπτό") : L.T("They dig, repair and sweep for $", "Σκάβουν, επισκευάζουν, καθαρίζουν με $") + World.Wage + L.T(" a minute", " το λεπτό"), 19, w.Broke ? Red : Amber); Txt(new Rect(r.x + 18, r.y + 68, 340, 26), w.Broke ? L.T("No money for wages: they have stopped", "Δεν έχεις για μισθούς: σταμάτησαν") : w.Folk == 0 ? L.T("First dig out a house of the buried city", "Ξέθαψε πρώτα ένα σπίτι της θαμμένης πόλης") : free > 0 ? L.T("Free in the city: ", "Ελεύθεροι στην πόλη: ") + free : L.T("Dig out more houses for more people", "Ξέθαψε κι άλλα σπίτια για περισσότερους"), 17, Dim);
            var b = new Rect(r.x + 366, r.y + 22, 164, 58); if (w.LicenceLevel < 3) { Txt(b, L.T("Later", "Αργότερα"), 20, Dim, false, TextAnchor.MiddleCenter); return; } if (n > 0) { if (Btn(new Rect(b.x, b.y, 48, 58), "-", true, false, 28)) G.AskHire(false); b.x += 54; b.width -= 54; } if (Btn(b, n >= World.WorkMax ? L.T("Full", "Πλήρες") : "$" + N(w.HireCost), w.CanHire() == 0, true, 22)) G.AskHire(true);
        }

        // ---------------- the log of the lost ship
        static readonly string[,] log = {
            { "Log of the steamer Nausica, day 12", "The sea goes back further every morning. Yesterday we still had water under the keel. Today the anchor lies on wet sand.", "Ημερολόγιο του ατμόπλοιου Ναυσικά, ημέρα 12", "Η θάλασσα τραβιέται κάθε πρωί και πιο μακριά. Χθες είχαμε ακόμα νερό κάτω από την καρίνα. Σήμερα η άγκυρα κάθεται σε βρεγμένη άμμο." },
            { "Day 31", "No water as far as the glass can see. The boiler is cold. The men dig every day to keep the hatch free, and every night the wind brings it back.", "Ημέρα 31", "Πουθενά νερό, όσο φτάνει το κιάλι. Ο λέβητας είναι κρύος. Οι άντρες σκάβουν κάθε μέρα για να μείνει ανοιχτό το καπάκι, και κάθε νύχτα ο άνεμος το ξαναγεμίζει." },
            { "Day 58, the last page", "We walk to the city in the north-west. I leave the chest behind, it is too heavy. Whoever takes away all this sand may keep it. He will have earned it.", "Ημέρα 58, η τελευταία σελίδα", "Φεύγουμε με τα πόδια για την πόλη στα βορειοδυτικά. Το σεντούκι το αφήνω, είναι βαρύ. Όποιος διώξει όλη αυτή την άμμο, ας το κρατήσει. Θα το έχει κερδίσει." } };
        int logN = -1; float logT; public void TestClose() { logN = -1; } public void Log(int n) { logN = Mathf.Clamp(n, 0, 2); logT = 16; } void LogBox() { if (logN < 0) return; if (Event.current.type == EventType.Repaint) logT -= Time.deltaTime; if (logT < 0) { logN = -1; return; } float a = Mathf.Clamp01(logT * 1.5f) * Mathf.Clamp01((16 - logT) * 3), x = W / 2 - 390, y = H - 330; Box(new Rect(x, y, 780, 196), new Color(.88f, .80f, .64f, .96f * a)); Txt(new Rect(x + 34, y + 20, 712, 36), L.T(log[logN, 0], log[logN, 2]), 25, new Color(.32f, .17f, .07f, a), true); Txt(new Rect(x + 34, y + 62, 712, 120), L.T(log[logN, 1], log[logN, 3]), 22, new Color(.16f, .10f, .06f, a), false, TextAnchor.UpperLeft, true); }

        // ---------------- open games
        Vector2 gamesAt; /// <summary>For the self-test.</summary>
        public void Games() { menu = 6; } void Games(float x, float y)
        {
            if (Event.current.type == EventType.Repaint) OpenGames.Tick(); Txt(new Rect(x, y - 6, 700, 44), L.T("List of servers", "Λίστα με servers"), 34, Cream, true); var l = OpenGames.All; Box(new Rect(x, y + 46, 900, 470), new Color(Ink.r, Ink.g, Ink.b, .86f)); if (l.Count == 0) Txt(new Rect(x + 40, y + 70, 820, 90), (OpenGames.Failed ? L.T("The list server does not answer. Looking on your network only", "Ο server της λίστας δεν απαντάει. Ψάχνω μόνο στο δίκτυό σου") : !OpenGames.Reached ? L.T("Asking the list server...", "Ρωτάω τον server της λίστας...") : L.T("Looking everywhere and on your network...", "Ψάχνω παντού και στο δίκτυό σου...")) + "\n" + L.T("Nobody has an open server right now", "Αυτή τη στιγμή δεν βρίσκω ανοιχτό server"), 22, Dim, false, TextAnchor.UpperLeft, true);
            var view = new Rect(0, 0, 868, Mathf.Max(450, l.Count * 74)); gamesAt = GUI.BeginScrollView(new Rect(x + 12, y + 56, 884, 450), gamesAt, view, false, false, GUIStyle.none, GUIStyle.none); OpenGame go = null; for (int i = 0; i < l.Count; i++) { var g = l[i]; var r = new Rect(0, i * 74, 868, 66); Box(r, new Color(.17f, .13f, .09f, .95f)); Txt(new Rect(18, r.y + 6, 420, 32), g.name, 25, Cream, true); Txt(new Rect(18, r.y + 37, 520, 26), L.T(Rules.LicenceEn[Mathf.Clamp(g.licence, 0, 5)], Rules.LicenceEl[Mathf.Clamp(g.licence, 0, 5)]) + L.T("     sand left ", "     άμμος ") + g.left + "%" + (g.tier > 0 ? L.T("     desert ", "     έρημος ") + (g.tier + 1) : ""), 18, Amber); Txt(new Rect(450, r.y, 120, 66), g.players + " / " + Rules.MaxPlayers, 24, Cream, true, TextAnchor.MiddleCenter); Txt(new Rect(570, r.y, 130, 66), g.lan ? L.T("network", "δίκτυο") : "internet", 19, g.lan ? Green : Dim, false, TextAnchor.MiddleCenter); if (Btn(new Rect(710, r.y + 8, 146, 50), L.T("Join", "Μπες"), g.players < Rules.MaxPlayers, true, 23)) go = g; } GUI.EndScrollView(); if (Btn(new Rect(x, y + 534, 200, 56), L.T("Back", "Πίσω"))) { OpenGames.Stop(); menu = 2; } if (go != null) { menu = 0; G.status = L.T("Connecting...", "Σύνδεση..."); go.join(); }
        }
        // ---------------- the door and the guests, for the host
        void Guests(float x, float y)
        {
            if (G.net == null || !G.IsHost) return; Box(new Rect(x, y, 470, 150 + 58 * Mathf.Max(0, w.players.Count - 1)), new Color(Ink.r, Ink.g, Ink.b, .95f)); Txt(new Rect(x + 20, y + 10, 430, 30), L.T("Who can join", "Ποιος μπαίνει"), 21, Amber, true); var o = new[] { L.T("Everybody", "Όλοι"), L.T("By code", "Με κωδικό"), L.T("Nobody", "Κανείς") }; for (int i = 0; i < 3; i++) if (Btn(new Rect(x + 20 + i * 146, y + 44, 138, 42), o[i], true, OpenGames.Door == i, 18) && OpenGames.Door != i) G.SetDoor(i);
            Txt(new Rect(x + 20, y + 98, 250, 40), L.T("Guests may tear down", "Οι άλλοι γκρεμίζουν"), 20, Cream, false, TextAnchor.MiddleLeft); if (Btn(new Rect(x + 280, y + 98, 82, 40), L.T("Yes", "Ναι"), true, Game.Guests == 0, 19)) Game.Guests = 0; if (Btn(new Rect(x + 370, y + 98, 82, 40), L.T("No", "Όχι"), true, Game.Guests == 1, 19)) Game.Guests = 1; int k = 0, out_ = -1; foreach (var p in w.players.Values) { if (p.id == G.myId) continue; float q = y + 148 + k++ * 58; Txt(new Rect(x + 20, q, 250, 48), p.name, 22, Cream, true, TextAnchor.MiddleLeft); if (Btn(new Rect(x + 280, q + 2, 172, 44), ask == 100 + p.id ? L.T("Really?", "Σίγουρα;") : L.T("Send away", "Διώξ' τον"), true, false, 19)) { if (ask == 100 + p.id) out_ = p.id; else ask = 100 + p.id; } } if (out_ >= 0) { ask = -1; G.Kick(out_); }
        }
    }
}
