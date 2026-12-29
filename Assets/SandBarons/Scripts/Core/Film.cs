using System; using System.Collections.Generic; using System.IO;
namespace SandBarons
{
    /// <summary>The film of the desert: every now and then a small picture of how much sand is left where, and where machines stand. When there are too many, every second one goes and the time between them doubles.</summary>
    public class Film
    {
        public const int N = 80, Max = 140; public const float Cell = 4;
        public class Shot { public float time, left; public byte[] sand = new byte[N * N]; public byte[] built = new byte[N * N / 8]; }
        public readonly List<Shot> shots = new List<Shot>(); public float every = 20, next;
        /// <summary>Which corner of the fine grid stands for a cell.</summary>
        static int Fine(int c) => (c % N * 8 + 4) + (c / N * 8 + 4) * Field.N;
        public void Take(World w)
        {
            var s = new Shot { time = w.time, left = w.LeftShown }; var f = w.f; for (int c = 0; c < N * N; c++) { int i = Fine(c); float now = 0, was = 0; for (int a = -2; a <= 2; a += 2) for (int b = -2; b <= 2; b += 2) { int q = i + a + b * Field.N; now += f.h[q] - f.rock[q]; was += Math.Max(.05f, f.first[q] - f.rock[q]); } s.sand[c] = (byte)Math.Max(0, Math.Min(255, now / was * 128 + .5f)); }
            foreach (var b in w.list) { int x = (int)((b.CX + 160) / Cell), z = (int)((b.CZ + 160) / Cell); if (x < 0 || z < 0 || x >= N || z >= N) continue; int c = z * N + x; s.built[c >> 3] |= (byte)(1 << (c & 7)); } shots.Add(s); if (shots.Count <= Max) return; for (int i = shots.Count - 2; i > 0; i -= 2) shots.RemoveAt(i); every *= 2;
        }
        public void Run(World w) { if (w.time < next) return; next = w.time + every; Take(w); }
        /// <summary>Only what changed from one picture to the next, so that it packs small.</summary>
        public void Write(BinaryWriter o) { o.Write(every); o.Write(next); o.Write((ushort)shots.Count); byte[] p = null; foreach (var s in shots) { o.Write(s.time); o.Write(s.left); var d = new byte[N * N]; for (int i = 0; i < d.Length; i++) d[i] = (byte)(s.sand[i] - (p == null ? 0 : p[i])); o.Write(d); o.Write(s.built); p = s.sand; } }
        public void Read(BinaryReader r) { every = r.ReadSingle(); next = r.ReadSingle(); int n = r.ReadUInt16(); shots.Clear(); byte[] p = null; for (int k = 0; k < n; k++) { var s = new Shot { time = r.ReadSingle(), left = r.ReadSingle() }; s.sand = r.ReadBytes(N * N); if (p != null) for (int i = 0; i < p.Length; i++) s.sand[i] += p[i]; s.built = r.ReadBytes(N * N / 8); p = s.sand; shots.Add(s); } }
    }
    public partial class World
    {
        public Film film = new Film();
        // ---------------- age and dust of machines, only to look at
        /// <summary>How dusty a machine looks, 0 to 1: twenty minutes in the desert are enough.</summary>
        public float Dirt(Building b) => Math.Max(b.silt, Math.Min(1, Math.Max(0, time - b.wash) / 1500));
        /// <summary>How worn it is, 0 to 1. Repair or a new level makes it as new.</summary>
        public float Wear(Building b) => Math.Min(1, Math.Max(0, time - b.made) / 9000);
    }
}
