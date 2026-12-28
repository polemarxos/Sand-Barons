using UnityEngine;
namespace SandBarons
{
    /// <summary>Screens and marks of 0.8: the giant storm's clock, jobs from the city, the tent, treasure maps, the way to the next desert.</summary>
    public partial class Hud
    {
        /// <summary>A find the giant storm has blown free, or -1.</summary>
        public int free = -1;
        public static string JobText(World w, int j) => j == World.JClear ? L.T("Job: dig out the house of my friends", "Δουλειά: ξέθαψε το σπίτι των φίλων μου") : j == World.JLamp ? L.T("Job: put a flood light by this house", "Δουλειά: βάλε προβολέα δίπλα σε αυτό το σπίτι") : j == World.JTrees ? L.T("Job: plant 3 desert trees by this house", "Δουλειά: φύτεψε 3 δέντρα δίπλα σε αυτό το σπίτι") : j == World.JWell ? L.T("Job: build a water pump near this house", "Δουλειά: χτίσε αντλία νερού κοντά σε αυτό το σπίτι") : L.T("Job: dig out the old monument", "Δουλειά: ξέθαψε το παλιό μνημείο");
        /// <summary>A mark over something in the world, or at the edge of the screen when it is not in sight.</summary>
        void Point(Vector3 p, string t, Color c, float from = 0)
        {
            float far = Vector3.Distance(p, G.cam.transform.position); if (far < from) return; float s = Screen.height / 1080f; var v = G.cam.WorldToScreenPoint(p); float x = v.x / s, y = H - v.y / s; if (v.z < 0) { x = W - x; y = H - 170; } bool off = v.z < 0 || x < 70 || x > W - 70 || y < 90 || y > H - 170; x = Mathf.Clamp(x, 70, W - 70); y = Mathf.Clamp(y, off ? 290 : 90, H - 170); string d = t + "  " + Mathf.RoundToInt(far) + L.T(" m", " μ."); float ww = Measure(d, 18) + 22; float bx = Mathf.Clamp(x - ww / 2, 10, W - ww - 10); Box(new Rect(bx, y - 44, ww, 28), new Color(Ink.r, Ink.g, Ink.b, .72f)); Txt(new Rect(bx, y - 44, ww, 28), d, 18, c, true, TextAnchor.MiddleCenter); GUI.color = c; var m = GUI.matrix; Spin(m, 45, new Vector2(x, y)); GUI.DrawTexture(new Rect(x - 6, y - 6, 12, 12), white); GUI.matrix = m; GUI.color = Color.white;
        }
        static void Spin(Matrix4x4 m, float a, Vector2 p) { GUI.matrix = m * Matrix4x4.TRS(p, Quaternion.Euler(0, 0, a), Vector3.one) * Matrix4x4.Translate(-p); }
        void Extras(Player me)
        {
            if (World.Below(me.y) || G.tutor != null) return; float right = (w.powerMade > 0 || w.powerUsed > 0 ? 94 : 26) + (w.Store > 0 ? 92 : 44) + 10;
            if (w.GiantNext && w.stormIn < 120 && w.storm <= 0 && w.ending == 0) { int t = Mathf.CeilToInt(w.stormIn); string g = L.T("Giant storm in ", "Γιγαντοθύελλα σε ") + t / 60 + ":" + (t % 60).ToString("00"); bool blink = t < 20 && Time.time % .6f < .3f; float ww = Measure(g, 30) + 50; Box(new Rect(W / 2 - ww / 2, 76, ww, 52), blink ? new Color(.5f, .10f, .04f, .9f) : new Color(.30f, .08f, .03f, .88f)); Txt(new Rect(W / 2 - ww / 2, 76, ww, 52), g, 30, new Color(1, .78f, .5f), true, TextAnchor.MiddleCenter); }
            if (w.pieces % World.PerMap > 0 && w.pieces < World.Tombs * World.PerMap) { Box(new Rect(W - 268, right, 240, 40), Ink); Txt(new Rect(W - 250, right + 7, 204, 26), L.T("Treasure map", "Χάρτης θησαυρού"), 18, Dim); Txt(new Rect(W - 250, right + 5, 204, 28), w.pieces % World.PerMap + " / " + World.PerMap, 21, Cream, true, TextAnchor.UpperRight); right += 48; }
            if (w.chest > 0) { Box(new Rect(W - 268, right, 240, 40), Ink); Txt(new Rect(W - 250, right + 7, 204, 26), L.T("Chest", "Σεντούκι"), 18, Dim); Txt(new Rect(W - 250, right + 5, 204, 28), N(w.chest), 21, Cream, true, TextAnchor.UpperRight); right += 48; }
            if (w.job != 0 && w.jobTo >= 0 && w.jobTo < w.props.Count) { var q = w.props[w.jobTo]; string t = JobText(w, w.job); Box(new Rect(W - 388, right, 360, 88), Ink); Txt(new Rect(W - 370, right + 6, 326, 52), t, 18, Cream, false, TextAnchor.UpperLeft, true); Txt(new Rect(W - 370, right + 56, 200, 26), "$" + N(w.jobPay), 20, Amber, true); if (w.Goal > 1) Txt(new Rect(W - 170, right + 56, 126, 26), w.jobN + " / " + w.Goal, 20, Green, true, TextAnchor.UpperRight); Point(new Vector3(q.x, Mathf.Max(q.y + q.h, w.f.Height(q.x, q.z)) + 1.2f, q.z), L.T("Job", "Δουλειά"), Amber, 6); }
            else if (w.jobBy >= 0 && w.jobBy < w.props.Count) { var p = G.views.DwellerAt(w.jobBy, out _, out _) + Vector3.up * 2.4f; if (Vector3.Distance(p, G.cam.transform.position) < 120) Point(p, L.T("Has a job for you", "Έχει δουλειά για σένα"), Amber); }
            if (free >= 0) { if (free >= w.finds.Count || w.finds[free].taken) free = -1; else { var q = w.finds[free]; Point(new Vector3(q.x, q.y + .8f, q.z), L.T("Something shines", "Κάτι λάμπει"), new Color(.45f, 1, .85f), 4); } }
            right = Calls(me, right); if (me.sleep) { int all = 0, on = 0; foreach (var p in w.players.Values) { all++; if (p.sleep) on++; } Box(new Rect(0, 0, W, H), new Color(.01f, .01f, .03f, .86f), false); Txt(new Rect(W / 2 - 500, H / 2 - 90, 1000, 80), L.T("Sleeping...", "Κοιμάσαι..."), 60, Cream, true, TextAnchor.MiddleCenter); int mi = (int)(w.Day * 1440); Txt(new Rect(W / 2 - 500, H / 2, 1000, 40), (mi / 60).ToString("00") + ":" + (mi % 60).ToString("00"), 34, Amber, true, TextAnchor.MiddleCenter); if (all > 1 && !w.Skipping) Txt(new Rect(W / 2 - 500, H / 2 + 50, 1000, 40), L.T("The night goes by when everybody sleeps. Move to get up", "Η νύχτα περνάει όταν κοιμηθούν όλοι. Κουνήσου για να σηκωθείς"), 22, Dim, false, TextAnchor.MiddleCenter); }
        }
        bool LookCamp(PlayerCtl c, out string a, out string b)
        {
            a = b = null; if (c.lookBed) { a = L.T("Bed", "Κρεβάτι"); b = w.Sun > 0 ? L.T("You can sleep at night", "Τη νύχτα μπορείς να κοιμηθείς") : L.T("E  sleep until sunrise", "E  κοιμήσου ως την ανατολή"); } else if (c.lookChest) { a = L.T("Chest  ", "Σεντούκι  ") + N(w.chest) + " / " + N(World.ChestMax); b = G.Me.sand > 0 ? L.T("E  put your sand in: it sells 25% dearer at sunrise", "E  βάλε την άμμο σου: πουλιέται 25% ακριβότερα με την ανατολή") : L.T("Sells what is in it at sunrise, 25% dearer", "Πουλάει ό,τι έχει μέσα με την ανατολή, 25% ακριβότερα"); } else if (c.lookFolk) { a = L.T("He has a job for you", "Έχει μια δουλειά για σένα"); b = L.T("E  talk", "E  μίλα του"); } return a != null;
        }
        /// <summary>What the map of the desert shows since 0.8: tombs, jobs, the giant digger.</summary>
        void MapExtras(System.Func<float, float, Vector2> P, System.Func<Vector2, float, bool> In)
        {
            void Cross(Vector2 p, float r, Color c) { var m = GUI.matrix; foreach (int a in new[] { 45, -45 }) { Spin(m, a, p); GUI.color = new Color(0, 0, 0, .7f); GUI.DrawTexture(new Rect(p.x - r - 2, p.y - 6, r * 2 + 4, 12), white); GUI.color = c; GUI.DrawTexture(new Rect(p.x - r, p.y - 4, r * 2, 8), white); GUI.matrix = m; } GUI.color = Color.white; }
            foreach (var c in w.caves) { if (!c.tomb || !w.Known(c)) continue; var p = P(c.x, c.z); if (!In(p, 16)) continue; var g = w.finds.Find(q => q.kind == FindKind.Gold && c.In(q.x, q.z)); bool done = g != null && g.taken; Cross(p, 15, done ? new Color(.6f, .6f, .6f) : Red); Shade(new Rect(p.x - 150, p.y + 16, 300, 24), done ? L.T("Empty tomb", "Άδειος τάφος") : L.T("Tomb", "Τάφος"), 18, Cream, true, TextAnchor.MiddleCenter); }
            if (free >= 0 && free < w.finds.Count) { var p = P(w.finds[free].x, w.finds[free].z); if (In(p, 10)) Cross(p, 9, new Color(.45f, 1, .85f)); } int j = w.job != 0 ? w.jobTo : w.jobBy; if (j >= 0 && j < w.props.Count) { var p = P(w.props[j].x, w.props[j].z); if (In(p, 14)) { Box(new Rect(p.x - 14, p.y - 14, 28, 28), Amber); Txt(new Rect(p.x - 14, p.y - 15, 28, 28), "!", 24, new Color(.12f, .07f, .02f), true, TextAnchor.MiddleCenter); } }
            MapLife(P, In); if (w.Folk > 0) { var p = P(-95, 112); if (In(p, 30)) Shade(new Rect(p.x - 170, p.y - 6, 340, 24), L.T("people: ", "κάτοικοι: ") + w.Folk, 18, Cream, false, TextAnchor.MiddleCenter); }
        }
        static readonly string[,] gifts = { { "Golden name", "Everything sells 15% higher, in every desert from now on", "Χρυσό όνομα", "Όλα πουλιούνται 15% ακριβότερα, σε κάθε έρημο από εδώ και πέρα" }, { "Good hands", "You start with the next tool, backpack and boots", "Καλά χέρια", "Ξεκινάς με το επόμενο εργαλείο, σακίδιο και μπότες" }, { "Old machines", "You start with $5,000 and better diggers, power and seals", "Παλιές μηχανές", "Ξεκινάς με $5.000 και καλύτερους εκσκαφείς, ρεύμα και στεγανά" } };
        /// <summary>At the very end: a new desert, and one gift that goes along.</summary>
        void NextDesert(float a)
        {
            if (!G.IsHost) { Txt(new Rect(W / 2 - 600, 800, 1200, 34), L.T("The host can take the crew on to a new desert", "Ο οικοδεσπότης μπορεί να πάει την παρέα σε νέα έρημο"), 22, Amber, true, TextAnchor.UpperCenter); return; }
            Txt(new Rect(W / 2 - 600, 742, 1200, 36), L.T("Go on to desert ", "Πήγαινε στην έρημο ") + (w.tier + 2) + L.T(" with one gift that stays with you for good. Its storms are stronger", " με ένα δώρο που κρατάς για πάντα. Εκεί οι θύελλες είναι πιο δυνατές"), 23, Amber, true, TextAnchor.UpperCenter);
            for (int i = 0; i < 3; i++) { var r = new Rect(W / 2 - 597 + i * 402, 788, 390, 112); bool over = r.Contains(Event.current.mousePosition); Box(r, over ? new Color(.42f, .30f, .17f, .97f) : new Color(.22f, .165f, .11f, .95f)); Txt(new Rect(r.x + 18, r.y + 10, 354, 34), L.T(gifts[i, 0], gifts[i, 2]), 26, Amber, true); Txt(new Rect(r.x + 18, r.y + 44, 354, 62), L.T(gifts[i, 1], gifts[i, 3]), 19, Cream, false, TextAnchor.UpperLeft, true); if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { G.sfx.Play("up", .9f); G.NextDesert(i); } }
        }
    }
}
