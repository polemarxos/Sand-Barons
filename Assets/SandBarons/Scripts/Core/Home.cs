using System; using System.IO; using System.Collections.Generic;
namespace SandBarons
{
    /// <summary>The ground of the tent. No sand stays in it or before its door, whatever brings it there, so nobody is ever shut in. When the sand round it goes, the tent sinks with it.</summary>
    public partial class World
    {
        static readonly float TentS = (float)Math.Sin(TentYaw * Math.PI / 180), TentC = (float)Math.Cos(TentYaw * Math.PI / 180);
        /// <summary>From the middle of the tent: a to its side, b to the front.</summary>
        public static void TentLocal(float x, float z, out float a, out float b) { float dx = x - TentX, dz = z - TentZ; a = dx * TentC - dz * TentS; b = dx * TentS + dz * TentC; }
        /// <summary>Inside the tent, close round it, or on the way out of its door.</summary>
        public static bool TentGround(float x, float z) { TentLocal(x, z, out float a, out float b); a = Math.Abs(a); return a < TX + .6f && b > -TZ - .6f && b < TZ + .6f || a < 1.9f && b > 0 && b < TZ + 2.4f; }
        // ---------------- it grows with the licences: half its width and depth, without walls
        public static readonly float[] TentWide = { 3.4f, 4.2f, 5.0f }, TentDeep = { 2.8f, 3.4f, 4.0f }; static int tentLv; public static int TentLv { get => tentLv; set => tentLv = Math.Max(0, Math.Min(2, value)); } public static float TX => TentWide[tentLv]; public static float TZ => TentDeep[tentLv];
        /// <summary>The size of this desert's tent. The shapes above are those of the world that runs now.</summary>
        public int tentSize; int homeFor = -1; float homeAge; public bool curtain; bool stormWas;
        bool Room(int lv) { foreach (var b in list) if (Dist(b.CX, b.CZ, TentX, TentZ) < 13 && OnTent(b.x, b.z, b.W, b.D, lv)) return false; foreach (var c in cars) { TentLocal(c.x, c.z, out float a, out float b); if (c.kind != VKind.Airship && Math.Abs(a) < TentWide[lv] + 3.2f && Math.Abs(b) < TentDeep[lv] + 3.2f) return false; } return true; }
        /// <summary>Somebody draws the curtain of the door or opens it. A storm draws it by itself.</summary>
        public bool Curtain(Player p, bool on) { if (!NearDoor(p.x, p.z)) return false; curtain = on; return true; }
        public static bool NearDoor(float x, float z) { TentLocal(x, z, out float a, out float b); return Math.Abs(a) < 4.5f && Math.Abs(b - TZ) < 4.5f; }
        public void WriteHome(BinaryWriter o) { o.Write((byte)(tentSize | (curtain ? 4 : 0))); int n = 0; foreach (var p in players.Values) if (p.sleep) n++; o.Write((byte)n); foreach (var p in players.Values) if (p.sleep) o.Write((byte)p.id); } public void ReadHome(BinaryReader r, int me) { int k = r.ReadByte(); tentSize = k & 3; TentLv = tentSize; curtain = (k & 4) != 0; var on = new HashSet<int>(); for (int n = r.ReadByte(); n > 0; n--) on.Add(r.ReadByte()); foreach (var p in players.Values) if (p.id != me) p.sleep = on.Contains(p.id); }
        void GrowHome()
        {
            homeAge += .15f; bool st = storm > 0; if (st != stormWas) { stormWas = st; curtain = st; } int want = LicenceLevel / 2; if (homeOn && tentSize < Math.Min(2, want) && Room(tentSize + 1)) { tentSize++; if (homeAge > 3) E(EvKind.TentGrew, TentX, f.Height(TentX, TentZ), TentZ, tentSize); } TentLv = tentSize; if (homeFor == tentSize) return;
            if (home != null) foreach (int i in home) f.pin[i] = false; bool grew = homeFor >= 0; homeFor = tentSize; home = null; homeAt = -1; FindHome(); if (grew) { f.Flat(home); tentY = float.NaN; }
        }
        List<int> home; float homeT, homeMin; int homeAt = -1; bool homeOn; public float tentY = float.NaN;
        /// <summary>The storm blows past the tent, it lays nothing down there.</summary>
        bool ByTent(float x, float z) => Tent && Dist(x, z, TentX, TentZ) < 4.6f + TX;
        void RunHome(float dt)
        {
            if (!Tent) return; if (TentLv != tentSize) TentLv = tentSize; homeT += dt; if (homeT < .15f && home != null) return; float t = homeT; homeT = 0;
            GrowHome();
            if (homeAt != layout) { homeAt = layout; homeOn = true; foreach (var b in list) if (b.kind != BKind.Belt && Math.Abs(b.CX - TentX) < TX + .2f + b.W * .5f && Math.Abs(b.CZ - TentZ) < TX + .2f + b.D * .5f) { TentLocal(b.CX, b.CZ, out float p, out float q); if (Math.Abs(p) < TX + b.W * .4f && Math.Abs(q) < TZ + b.D * .4f) homeOn = false; } foreach (int i in home) f.pin[i] = homeOn && !Under(i); }
            if (!homeOn) return; float ring = 0; for (int k = 0; k < 24; k++) ring += f.Height(TentX + (float)Math.Cos(k * .2618) * (3.4f + TX), TentZ + (float)Math.Sin(k * .2618) * (3.4f + TX)); ring /= 24;
            if (float.IsNaN(tentY)) { float s = 0; foreach (int i in home) s += f.h[i]; tentY = Math.Min(ring, s / home.Count); } else if (tentY > ring + .12f) tentY = Math.Max(ring, tentY - .3f * Math.Min(t, .3f)); tentY = Math.Max(tentY, homeMin);
            float got = f.Shave(home, tentY); if (got <= 0) return; float g = f.Got, bx = 0, bz = 0, low = 1e9f; for (int k = 0; k < 14; k++) { double a = rng9.NextDouble() * 6.283, d = 11 + rng9.NextDouble() * 7; float x = TentX + (float)(Math.Cos(a) * d), z = TentZ + (float)(Math.Sin(a) * d); if (Dist(x, z, 0, 8) < 9 && k < 12) continue; bool on = false; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (At((int)Math.Floor(x + i * 2), (int)Math.Floor(z + j * 2)) != null) on = true; float h = f.Height(x, z) + (on ? 50 : 0); if (h < low) { low = h; bx = x; bz = z; } } f.Spread(bx, bz, 2.4f, got, g);
        }
        void FindHome() { home = new List<int>(); homeMin = -99; int c = 16, X = Field.CellX(TentX), Z = Field.CellX(TentZ); for (int j = -c; j <= c; j++) for (int i = -c; i <= c; i++) if (TentGround((X + i) * Field.Size - Field.Half, (Z + j) * Field.Size - Field.Half)) { int n = (Z + j) * Field.N + X + i; home.Add(n); homeMin = Math.Max(homeMin, f.rock[n]); } }
        bool Under(int i) { float x = i % Field.N * Field.Size - Field.Half, z = i / Field.N * Field.Size - Field.Half; for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) { var q = At((int)Math.Floor(x - a * .01f), (int)Math.Floor(z - b * .01f)); if (q != null && q.kind != BKind.Belt) return true; } return false; }
    }
}
