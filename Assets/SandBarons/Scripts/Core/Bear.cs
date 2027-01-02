using System; using System.Collections.Generic;
namespace SandBarons
{
    /// <summary>What lies buried carries what was built over it: when the sand goes, machines and belts stay on the roofs, on legs. Everything here follows from the map and the layout alone, so it is the same on every computer.</summary>
    public partial class World
    {
        public const float NoHold = -99, HoldFall = .8f; int holdAt = -1;
        /// <summary>The top of the buried thing at this place, or NoHold. "more" makes everything that much wider.</summary>
        public float Bear(float x, float z, float more = 0)
        {
            float best = NoHold; int house = 0; foreach (var q in props)
            {
                bool dome = q.kind == 0 && (house++ & 1) == 1; if (q.kind == PBlock) continue; float dx = x - q.x, dz = z - q.z; if (Math.Abs(dx) > 9 + more || Math.Abs(dz) > 9 + more) continue; double a = q.yaw * Math.PI / 180; float s = (float)Math.Sin(a), c = (float)Math.Cos(a), lx = Math.Abs(dx * c - dz * s) - more, lz = Math.Abs(dx * s + dz * c) - more, r = (float)Math.Sqrt(dx * dx + dz * dz) - more, top = NoHold;
                switch (q.kind)
                {
                    case 0: if (lx < 2.5f && lz < 2.5f) top = dome && r < 1.9f ? 4.3f : 3.55f; break; case 1: if (lx < 2.45f && lz < 2.45f) top = 7.5f; break; case 2: if (lx < 3.1f && lz < 3.1f) top = r < .5f ? 5.3f : r < 3 ? 4.55f : 2.6f; break;
                    case PWhale: if (lx < 2.6f && lz < 7.8f) top = 2.3f; break; case PFountain: if (r < 3.3f) top = 2.75f; break; case PStatue: if (r < 1.4f) top = 4.5f; break; case PColumns: if (lx < 2.3f && lz < 5.4f) top = 5f; break; case PBasalt: if (r < 2.4f) top = 2.7f; break; case PArch: if (lx < 3.3f && lz < .9f) top = 6.6f; break; case PHull: if (lx < 3.6f && lz < 6.4f) top = 2.8f; break;
                }
                if (top > 0) best = Math.Max(best, q.y + top + .05f);
            }
            return best;
        }
        /// <summary>Old arches and wrecks stand on the rock all over the desert. They come last in the list, so that saved numbers of houses stay right.</summary>
        void MakeRuins()
        {
            props.RemoveAll(q => q.kind >= PArch); if (f.Gen < 2) return; var r = new Random(f.Seed + 3); for (int i = 0; i < 9; i++)
            {
                float a = i * .7f + (float)r.NextDouble() * .4f, d = 46 + 88 * (float)r.NextDouble(), x = (float)Math.Cos(a) * d, z = (float)Math.Sin(a) * d; bool hull = i % 3 == 0; float rad = hull ? 4.6f : 3.3f; if (ByPyr(x, z, 5) || ByHull(x, z, 5) || props.Exists(q => Dist(q.x, q.z, x, z) < q.r + rad + 1) || caves.Exists(c => !c.pyr && Dist(c.x, c.z, x, z) < rad + 5)) continue;
                props.Add(new Prop { kind = hull ? PHull : PArch, x = x, z = z, r = rad, h = hull ? 2.9f : 6.2f, y = f.Rock(x, z) + (hull ? .5f : .2f), yaw = i * 97 % 360 });
            }
        }
        /// <summary>The highest of what lies under a machine.</summary>
        float BearOf(Building b) { float h = NoHold; for (float x = b.x; x <= b.x + b.W + .01f; x += .5f) for (float z = b.z; z <= b.z + b.D + .01f; z += .5f) h = Math.Max(h, Bear(x, z, .1f)); return h; }
        static bool Chain(Building b) => b != null && (b.kind == BKind.Belt || Split(b.kind));
        /// <summary>How low everything may go. A belt climbs to the roof before the house and comes down behind it.</summary>
        public void Holds(IEnumerable<Building> l, Func<int, int, Building> at)
        {
            var q = new Queue<Building>(); var mine = at == At ? null : new HashSet<Building>(l); void Up(Building b, float h) { if (b == null || mine != null && !mine.Contains(b) || h <= b.hold + .01f || h < b.root) return; b.hold = h; if (Chain(b)) q.Enqueue(b); }
            foreach (var b in l) { b.hold = NoHold; b.root = props.Count == 0 ? 99 : f.Rock(b.CX, b.CZ); } if (props.Count == 0) return;
            foreach (var b in l) { float h = Chain(b) ? Bear(b.CX, b.CZ, .62f) + .34f : BearOf(b); if (h > NoHold + 1) Up(b, h); }
            foreach (var b in l) if (!Chain(b) && b.hold > NoHold) for (int d = 0; d < 4; d++) for (int i = 0; i < ((d & 1) == 0 ? b.W : b.D); i++)
            {
                int x = d == 0 || d == 2 ? b.x + i : d == 1 ? b.x + b.W : b.x - 1, z = d == 0 ? b.z + b.D : d == 2 ? b.z - 1 : b.z + i; var n = at(x, z); if (Chain(n) && (Feeds(b, x, z, d) || Takes(b.kind) && Feeds(n, x - DX(d), z - DZ(d), (d + 2) & 3))) Up(n, b.hold - .4f);
            }
            while (q.Count > 0)
            {
                var b = q.Dequeue(); float h = b.hold - HoldFall; for (int d = 0; d < 4; d++) { var n = at(b.x + DX(d), b.z + DZ(d)); if (Chain(n) && (Feeds(b, n.x, n.z, d) || Feeds(n, b.x, b.z, (d + 2) & 3))) Up(n, h); }
            }
        }
        public void Holds() { if (holdAt == layout) return; holdAt = layout; Holds(list, At); }
        /// <summary>The edge between two belts of a line, and the ground itself everywhere else.</summary>
        void Edge(Building b, Building n, float x, float z, int dir, bool fore, out float h, out float slope)
        {
            Ground(x, z, dir, out h, out slope); float a = b.hold, c = Chain(n) && (fore ? Feeds(b, n.x, n.z, dir) : Feeds(n, b.x, b.z, dir)) ? n.hold : NoHold; if (a <= NoHold && c <= NoHold) return; float t = a <= NoHold ? c - .4f : c <= NoHold ? Chain(n) ? a - .4f : a : (a + c) * .5f;
            if (t > h) { h = t; slope = a <= NoHold || c <= NoHold ? 0 : fore ? c - a : a - c; }
        }
    }
}
