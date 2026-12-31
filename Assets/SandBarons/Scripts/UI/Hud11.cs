using System; using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>0.20: what the screens say about the garage, the camp and the pyramid.</summary>
    public partial class Hud
    {
        /// <summary>How well a vehicle is kept, once it matters.</summary>
        static string Cond(Vehicle c) => c.kind == VKind.Titan || c.kind == VKind.Airship || c.care > .97f ? "" : L.T("   condition ", "   κατάσταση ") + Mathf.RoundToInt(c.care * 100) + "%";
        string GarageText(Building o)
        {
            foreach (var c in w.cars) if (w.GarageOf(c) == o) return L.T(Rules.VEn[(int)c.kind], Rules.VEl[(int)c.kind]) + (c.care >= 1 ? L.T(": like new, pulls 15% better", ": σαν καινούργιο, τραβάει 15% καλύτερα") : L.T(": cleaning and repairing, ", ": καθαρίζεται και φτιάχνεται, ") + Mathf.RoundToInt(c.care * 100) + "%");
            var far = w.Strayed(o); string s = L.T("Drive a vehicle in: it gets clean and pulls better", "Βάλε μέσα ένα όχημα: καθαρίζει και τραβάει καλύτερα"); if (far != null) s += L.T("     E  bring home: ", "     E  φέρε πίσω: ") + L.T(Rules.VEn[(int)far.kind], Rules.VEl[(int)far.kind]) + "  $" + World.FetchCost; return s;
        }
        string PyrText() { int n = w.SealsFound; return w.crowned ? L.T("The king keeps his peace. Take what still shines", "Ο βασιλιάς ησύχασε. Πάρε ό,τι λάμπει ακόμα") : n < World.Seals ? L.T("Three golden seals open the door to the king: ", "Τρεις χρυσές σφραγίδες ανοίγουν την πόρτα του βασιλιά: ") + n + " / " + World.Seals : L.T("The door at the end of the great hall is open", "Η πόρτα στο βάθος της μεγάλης αίθουσας άνοιξε"); }
        void Marks15(Func<float, float, Vector2> P, Func<Vector2, float, bool> In)
        {
            if (w.pyr && w.pyrSeen) { var p = P(w.pyrX, w.pyrZ); if (In(p, 16)) { var was = GUI.matrix; for (int i = 0; i < 9; i++) Box(new Rect(p.x - 2 - i * 2, p.y - 14 + i * 3, 4 + i * 4, 3), w.crowned ? new Color(.65f, .62f, .55f) : new Color(1, .80f, .30f)); GUI.matrix = was; Shade(new Rect(p.x - 150, p.y + 16, 300, 24), L.T("Pyramid", "Πυραμίδα") + (w.crowned ? "" : "  " + Mathf.RoundToInt(w.PyrFree * 100) + L.T("% free", "% ξεθαμμένη")), 18, Cream, true, TextAnchor.MiddleCenter); } }
            if (w.camp && w.campSeen) { var p = P(w.campX, w.campZ); if (In(p, 16)) { Txt(new Rect(p.x - 20, p.y - 21, 40, 40), "X", 32, Red, true, TextAnchor.MiddleCenter); Shade(new Rect(p.x - 150, p.y + 13, 300, 24), L.T("Bandit camp", "Λημέρι ληστών"), 18, Cream, true, TextAnchor.MiddleCenter); } }
        }
    }
}
