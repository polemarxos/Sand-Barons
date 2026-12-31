using System; using System.IO;
namespace SandBarons
{
    /// <summary>0.18: tracks in the sand that lead to something buried. Whoever follows them and digs finds one of ten hidden places. A storm wipes the tracks.</summary>
    public partial class World
    {
        public const int Secrets = 10, TBoots = 0, TCamels = 1, TFox = 2, TDrag = 3, TWorm = 4, TKinds = 5; public const float TrailTime = 900, TrailWipe = 40; static readonly long[] secretPay = { 200, 1200, 7000, 36000, 200000, 700000 };
        /// <summary>trOn: 0 nothing, 1 there are tracks. trFade: 0 fresh, 1 blown away. The place stays for a while when somebody has been near.</summary>
        public int trOn, trKind, trSeed, trWhat, secrets, secretN; public bool trNear; public float trX0, trZ0, trX, trZ, trY, trFade, trT, trIn = 420;
        public int SecretsFound { get { int n = 0; for (int i = 0; i < Secrets; i++) n += secrets >> i & 1; return n; } }
        public void WriteTrail(BinaryWriter o) { o.Write((ushort)secrets); o.Write((ushort)secretN); o.Write(trIn); o.Write((byte)trOn); if (trOn == 0) return; o.Write((byte)trKind); o.Write((byte)trWhat); o.Write(trNear); o.Write(trSeed); o.Write(trX0); o.Write(trZ0); o.Write(trX); o.Write(trZ); o.Write(trY); o.Write(trFade); o.Write(trT); }
        public void ReadTrail(BinaryReader r) { secrets = r.ReadUInt16(); secretN = r.ReadUInt16(); trIn = r.ReadSingle(); trOn = r.ReadByte(); if (trOn == 0) return; trKind = r.ReadByte(); trWhat = r.ReadByte(); trNear = r.ReadBoolean(); trSeed = r.ReadInt32(); trX0 = r.ReadSingle(); trZ0 = r.ReadSingle(); trX = r.ReadSingle(); trZ = r.ReadSingle(); trY = r.ReadSingle(); trFade = r.ReadSingle(); trT = r.ReadSingle(); }
        /// <summary>A point of the tracks, t from 0 to 1. The same for everybody.</summary>
        public void TrailAt(float t, out float x, out float z)
        {
            float dx = trX - trX0, dz = trZ - trZ0, l = (float)Math.Sqrt(dx * dx + dz * dz) + .001f, e = (float)Math.Sin(t * Math.PI), a = trSeed % 100 / 100f * 6.283f, k = trSeed / 100 % 10 * .1f; float side = e * ((float)Math.Sin(t * 6.283f * (1.1f + k) + a) * .13f * l + (float)Math.Sin(t * 6.283f * (2.7f + k) + a * 2) * .035f * l); x = trX0 + dx * t - dz / l * side; z = trZ0 + dz * t + dx / l * side;
        }
        void RunTrail(float dt)
        {
            if (trOn == 0) { if (LicenceLevel < 1 || storm > 0 || players.Count == 0) return; trIn -= dt; if (trIn <= 0) { trIn = 25; LayTrail(rng9.Next(TKinds)); } return; }
            trT += dt; if (storm > 0) trFade = Math.Min(1, trFade + dt / TrailWipe); if (!trNear) foreach (var p in players.Values) if (p.y > -30 && Dist(p.x, p.z, trX, trZ) < 13) trNear = true;
            if (!trNear && (trFade >= 1 || trT > TrailTime) || trT > TrailTime * 2.5f) { E(EvKind.TrailGone, trX, trY, trZ, trFade >= 1 ? 1 : 0); trOn = 0; trIn = 200 + (float)rng9.NextDouble() * 200; }
        }
        /// <summary>Tracks begin near one of the players and wind away to where something lies.</summary>
        public bool LayTrail(int kind)
        {
            Player who = null; int n = rng9.Next(Math.Max(1, players.Count)); foreach (var p in players.Values) { if (p.y < -30) continue; if (n-- <= 0) { who = p; break; } who = who ?? p; } float px = who?.x ?? 0, pz = who?.z ?? 0;
            for (int k = 0; k < 260; k++)
            {
                bool strict = k < 220; double a = rng9.NextDouble() * 6.283, b = a + (rng9.NextDouble() - .5) * 1.5, d = 16 + rng9.NextDouble() * 16, l = 60 + rng9.NextDouble() * 45; float sx = px + (float)(Math.Cos(a) * d), sz = pz + (float)(Math.Sin(a) * d), x = sx + (float)(Math.Cos(b) * l), z = sz + (float)(Math.Sin(b) * l);
                if (Math.Abs(x) > 140 || Math.Abs(z) > 140 || Math.Abs(sx) > 145 || Math.Abs(sz) > 145 || Dist(x, z, 0, 0) < 34 || Sand(x, z) < 1.7f || Sand(sx, sz) < .2f || Roomy != null && strict && !Roomy(x, z, 5)) continue; float lo = 99, hi = -99; for (int i = 0; i < 8; i++) { float h = f.Height(x + (float)Math.Cos(i * .785) * 3, z + (float)Math.Sin(i * .785) * 3); lo = Math.Min(lo, h); hi = Math.Max(hi, h); } if (hi - lo > (strict ? 1.3f : 2.4f)) continue;
                bool ok = true; foreach (var q in list) if (Dist(q.CX, q.CZ, x, z) < 12) { ok = false; break; } foreach (var p in props) if (Dist(p.x, p.z, x, z) < p.r + 7) ok = false; foreach (var c in caves) if (Dist(c.x, c.z, x, z) < 11) ok = false; foreach (var p in pools) if (Dist(p.x, p.z, x, z) < p.r + 7) ok = false; if (misOn != 0 && Dist(misX, misZ, x, z) < 14) ok = false; if (!ok) continue;
                int left = Secrets - SecretsFound, pick = rng9.Next(left > 0 ? left : Secrets); trWhat = pick; if (left > 0) for (int i = 0; i < Secrets; i++) if ((secrets >> i & 1) == 0 && pick-- == 0) { trWhat = i; break; }
                trOn = 1; trKind = kind; trSeed = rng9.Next(100000); trNear = false; trFade = 0; trT = 0; trX0 = sx; trZ0 = sz; trX = x; trZ = z; trY = Math.Max(f.Rock(x, z) + .03f, f.Height(x, z) - 1.45f); E(EvKind.TrailNew, sx, f.Height(sx, sz), sz, kind); return true;
            }
            return false;
        }
        /// <summary>How far down it still is, on average, to where one can open it.</summary>
        public float SecretCover { get { float s = f.Height(trX, trZ); for (int i = 0; i < 4; i++) s += f.Height(trX + (i == 0 ? 1.1f : i == 1 ? -1.1f : 0), trZ + (i == 2 ? 1.1f : i == 3 ? -1.1f : 0)); return s / 5 - trY - .55f; } }
        public bool SecretFree => trOn == 1 && SecretCover <= 0;
        public long SecretPay(bool first) => (long)(secretPay[LicenceLevel] * (first ? 1 : .4) * Deal);
        public bool OpenSecret(Player p)
        {
            if (!SecretFree || Dist(p.x, p.z, trX, trZ) > 5) return false; bool first = (secrets >> trWhat & 1) == 0; long pay = SecretPay(first); money += pay; Earn(pay); secrets |= 1 << trWhat; secretN = Math.Min(60000, secretN + 1); E(EvKind.Secret, trX, trY, trZ, trWhat, (int)Math.Min(int.MaxValue, pay)); trOn = 0; trIn = 420 + (float)rng9.NextDouble() * 300;
            if (first && SecretsFound == Secrets) { money += pay * 5; Earn(pay * 5); E(EvKind.AllSecrets, p.x, p.y, p.z, 0, (int)Math.Min(int.MaxValue, pay * 5)); } return true;
        }
    }
}
