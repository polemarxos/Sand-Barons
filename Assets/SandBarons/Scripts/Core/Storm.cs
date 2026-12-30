using System; using System.Collections.Generic;
namespace SandBarons
{
    /// <summary>The sandstorm: it carries sand from where there is much to where you have cleared, and fills the machines. Walls, trees and blowers stop it.</summary>
    public partial class World
    {
        /// <summary>How hard it blows: the less sand is left, the weaker.</summary>
        public float Gale => Math.Max(.3f, Math.Min(1, .25f + LeftShown * 1.1f));
        bool WallAt(float x, float z) { var b = At((int)Math.Floor(x), (int)Math.Floor(z)); return b != null && b.kind == BKind.Wall && !b.broken && f.Height(x - Rules.WindX * 1.6f, z - Rules.WindZ * 1.6f) < b.y + Rules.WallTop; }
        bool TreeAt(float x, float z) { int X = (int)Math.Floor(x), Z = (int)Math.Floor(z); for (int i = 0; i < 5; i++) { var b = At(X + (i == 1 ? 1 : i == 2 ? -1 : 0), Z + (i == 3 ? 1 : i == 4 ? -1 : 0)); if (b != null && b.kind == BKind.Tree && b.fed >= 50) return true; } return false; }   // its crown is wider than its trunk
        public bool Blown(float x, float z) { foreach (var b in blowers) if (b.on && Dist(b.CX, b.CZ, x, z) < Rules.BlowReach) return true; return false; }
        readonly List<Building> blowers = new List<Building>(); int blowAt = -1; void Blowers() { if (blowAt == layout) return; blowAt = layout; blowers.Clear(); foreach (var b in list) if (b.kind == BKind.Blower) blowers.Add(b); }
        /// <summary>Is this spot safe from the storm? A wall or trees against the wind, a blower, the tent.</summary>
        public bool Shelter(float x, float z)
        {
            Blowers(); if (Blown(x, z) || Tent && Dist(x, z, TentX, TentZ) < 3.2f) return true; for (float d = .8f; d < Rules.WallReach; d += .8f) { float X = x - Rules.WindX * d, Z = z - Rules.WindZ * d; if (WallAt(X, Z) || d < Rules.TreeReach && TreeAt(X, Z)) return true; } return false;
        }
        /// <summary>How well a machine still works: storm sand in it slows it down to a fifth.</summary>
        public static float Clear(Building b) => 1 - .8f * b.silt;
        public static bool Fills(BKind k) => k != BKind.Belt && !Split(k) && k != BKind.Wall && k != BKind.Tree && k != BKind.Blower && k != BKind.TradePad && k != BKind.Outpost && k != BKind.Lamp && k != BKind.Battery && k != BKind.Turbine && k != BKind.Silo && k != BKind.Hopper && k != BKind.Station && k != BKind.Outlet && k != BKind.Charge;
        bool Dusty(Building b) { foreach (var o in list) if (o.silt > .02f && Dist(o.CX, o.CZ, b.CX, b.CZ) < Rules.BlowReach + 1) return true; return false; }
        public bool Clean(int id) { if (!byId.TryGetValue(id, out var b) || b.silt < .02f && Dirt(b) < .4f) return false; b.silt = 0; b.wash = time; b.sent = -1; E(EvKind.Cleaned, b.CX, b.y, b.CZ, id); if (By != null && By.role == Mechanic) foreach (var o in list) if (o != b && o.kind != BKind.Belt && Dist(o.CX, o.CZ, b.CX, b.CZ) < 7 && (o.silt >= .02f || Dirt(o) >= .4f)) { o.silt = 0; o.wash = time; o.sent = -1; E(EvKind.Cleaned, o.CX, o.y, o.CZ, o.id); } return true; }
        float dustT; void SettleDust(float dt)
        {
            dustT += dt; if (dustT < 1) return; dustT = 0; Blowers(); bool blow = storm > 0 && Gale > 0; Bury(); float add = .0095f * Force / (1 + .45f * up[(int)Up.Seal]);
            foreach (var b in list) { if (!Fills(b.kind)) continue; if (Blown(b.CX, b.CZ) && b.wash < time - 200) b.wash += 60; if (b.silt > 0 && Blown(b.CX, b.CZ)) b.silt = Math.Max(0, b.silt - .06f); else if (blow && b.silt < 1 && !Shelter(b.CX, b.CZ)) b.silt = Math.Min(1, b.silt + add); }
            if (time > 60 && ending == 0 && landLeftReady) for (int k = 0; k < 5; k++) if ((done >> k & 1) == 0 && f.LandPart(k) < Rules.LandDone) { done |= (byte)(1 << k); long v = Rules.LandPay[k]; money += v; Earn(v); E(EvKind.Land, 0, 0, 0, k, (int)v); }
            landLeftReady = true;
        }
        bool landLeftReady; /// <summary>One bit for each land that has been emptied.</summary>
        public byte done; public int LandsDone { get { int n = 0; for (int k = 0; k < 5; k++) n += done >> k & 1; return n; } }

        void Sky(float dt)
        {
            if (ending > 0) { if (storm > 0) { storm = 0; E(EvKind.StormEnd); } return; }
            if (storm > 0)
            {
                storm -= dt; if (storm <= 0) { storm = 0; stormIn = (560 + (float)rng.NextDouble() * 420) / (1 + .15f * tier); E(EvKind.StormEnd, 0, 0, 0, 0, giant ? 1 : 0); if (giant) Uncover(); giant = false; return; }
                Blowers(); for (int k = 0; k < (giant ? 20 : 9); k++) Gust(); return;
            }
            float b = stormIn, wa = WarnTime; stormIn -= dt; if (b > wa && stormIn <= wa) E(EvKind.StormWarn, 0, 0, 0, 0, GiantNext ? 1 : 0); if (stormIn <= 0) { giant = GiantNext; stormNo++; storm = giant ? 100 : Rules.StormTime; E(EvKind.StormStart, 0, 0, 0, 0, giant ? 1 : 0); }
        }
        /// <summary>One gust: takes sand off a dune and drops it further on, best of all on cleared ground or at the first thing that stops it. It never makes any.</summary>
        void Gust()
        {
            float x = (float)rng.NextDouble() * 304 - 152, z = (float)rng.NextDouble() * 304 - 152; if (f.Height(x, z) - f.Rock(x, z) < .5f || Locked(Field.CellX(x), Field.CellX(z)) || Green(x, z) > .3f) return;
            float far = 8 + (float)rng.NextDouble() * 34, tx = x, tz = z; bool stop = false; for (float d = 1.5f; d < far; d += 1)
            {
                float X = x + Rules.WindX * d, Z = z + Rules.WindZ * d; if (Math.Abs(X) > 156 || Math.Abs(Z) > 156) return;   // nothing leaves the desert
                if (WallAt(X, Z)) { stop = true; break; } if (TreeAt(X, Z) || Green(X, Z) > .3f) { stop = true; break; } if (Blown(X, Z) || ByTent(X, Z)) { far += 1; if (far > 90) return; tx = X; tz = Z; continue; } tx = X; tz = Z; if (d > 8 && f.Height(X, Z) - f.Rock(X, Z) < .25f && rng.Next(5) == 0) break;
            }
            if (stop) { tx -= Rules.WindX * 1.2f; tz -= Rules.WindZ * 1.2f; } if (Blown(tx, tz) || ByTent(tx, tz)) return; float v = f.Dig(x, z, 1.8f, .9f * Force, Locked); if (v > 0) f.Spread(tx, tz, stop ? 1.3f : 2f, v, f.Got);
        }
        public void ForceStorm() { stormIn = .01f; }
    }
}
