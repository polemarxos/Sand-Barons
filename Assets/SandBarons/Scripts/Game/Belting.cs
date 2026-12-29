using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>Belts as they lie: bent round corners and over dunes, open where a line joins, with a mouth where they enter a machine.</summary>
    public partial class Views
    {
        static readonly int Bend = Shader.PropertyToID("_Bend"), Slope = Shader.PropertyToID("_Slope"); static MaterialPropertyBlock mpb; int beltTurn, seenLayout = -1;
        /// <summary>How far a machine's body stands back from the edge of its ground, by kind.</summary>
        static float Reach(BKind k) => k == BKind.Hopper || k == BKind.Silo ? .8f : k == BKind.WormDock ? .95f : k == BKind.Station ? .3f : .6f;
        public static void Lay(Transform t, Building o, BeltShape q, bool run) { t.SetPositionAndRotation(new Vector3(o.x + .5f, q.y, o.z + .5f), Quaternion.Euler(0, o.rot * 90, 0)); if (mpb == null) mpb = new MaterialPropertyBlock(); mpb.SetVector(Bend, new Vector4(q.h0, q.h1, q.turn, run ? 1 : 0)); mpb.SetVector(Slope, new Vector4(q.m0, q.m1, q.lift, 1)); }
        public static void Dress(Model m, BeltShape q, MeshRenderer[] all) { foreach (var r in all) r.SetPropertyBlock(mpb); Set(m, "railL", !q.left); Set(m, "gapL", q.left); Set(m, "railR", !q.right); Set(m, "gapR", q.right); Set(m, "start", !q.fed); Set(m, "stop", q.ends); }
        static void Set(Model m, string p, bool on) { var g = m.P(p).gameObject; if (g.activeSelf != on) g.SetActive(on); }
        void PoseBelt(BView v)
        {
            var o = v.b; var q = v.shape = w.Shape(o); bool run = o.moved != 0; if (!run) { run = true; foreach (var s in o.slot) if (s != Item.None) run = false; } if (v.all == null) v.all = v.m.GetComponentsInChildren<MeshRenderer>(true); Lay(v.m.transform, o, q, run); Dress(v.m, q, v.all);
            bool mouth = q.into != null && !World.Split(q.into.kind); if (mouth != (v.extra != null)) { if (mouth) v.extra = Model.Make("inlet", transform); else { Destroy(v.extra.gameObject); v.extra = null; } }
            if (mouth) { v.extra.transform.SetPositionAndRotation(new Vector3(o.x + .5f + World.DX(o.rot) * .5f, q.into.y, o.z + .5f + World.DZ(o.rot) * .5f), Quaternion.Euler(0, o.rot * 90, 0)); v.extra.transform.localScale = new Vector3(1, 1, Reach(q.into.kind)); }
        }
        void Belt(BView v, Vector3 cam)
        {
            var o = v.b; if ((v.m.transform.position - cam).sqrMagnitude > 8100) return; var L = v.m.transform.localToWorldMatrix; var q = v.shape;
            for (int k = 0; k < 4; k++)
            {
                int it = (int)o.slot[k]; if (it == 0) continue; float s = (k + .5f) / 4; bool mv = (o.moved & 1 << k) != 0; int side = k == 1 && mv ? (o.moved & 16) != 0 ? -1 : (o.moved & 32) != 0 ? 1 : 0 : 0; float x, z, dx, dz, y;
                if (side != 0) { float t = beltFrac; x = Mathf.Lerp(side * .62f, 0, t); z = Mathf.Lerp(0, s - .5f, t * t); dx = -side * (1 - t); dz = .15f + t; y = q.H(Mathf.Lerp(.5f, s, t)); }
                else { if (mv) s -= .25f * (1 - beltFrac); q.At(s, out x, out z, out dx, out dz); y = q.H(s); }
                float up = (q.H(s + .05f) - q.H(s - .05f)) * 10 / (q.turn != 0 ? .785f : 1); inst[it].Add(L * Matrix4x4.TRS(new Vector3(x, y + .357f, z), Quaternion.LookRotation(new Vector3(dx, up, dz)) * Quaternion.Euler(0, (o.id * 37 + k * 90) % 360, 0), it == 3 ? Vector3.one * .4f : Vector3.one * .95f));
            }
        }
        /// <summary>Machines with an even width have their exit half a metre off the middle: the chute goes where the loads really come out.</summary>
        public static Vector3 Exit(Building o) { if (!o.Def.output) return Vector3.zero; World.OutCell(o, out int x, out int z); return Quaternion.Euler(0, -o.rot * 90, 0) * new Vector3(x + .5f - o.CX, 0, z + .5f - o.CZ); }
        public static void FixExit(Model m, Building o) { var p = m.P("out"); if (p) p.localPosition = new Vector3(Exit(o).x, 0, 0); }
    }

    /// <summary>See-through machines and belts: where something will stand, or where the lesson wants it.</summary>
    public class Holo
    {
        readonly List<Model> all = new List<Model>(); long key = -1; static Mesh arrow; static Material blue; public static Material Blue { get { if (!blue) { blue = new Material(Resources.Load<Shader>("Shaders/Ghost")); blue.SetColor("_Color", new Color(.35f, .75f, 1f, .42f)); } return blue; } }
        public void Clear() { foreach (var m in all) if (m) Object.Destroy(m.gameObject); all.Clear(); key = -1; Last = null; } public List<PlanCell> Last; public int LastRot; public bool Any => all.Count > 0; public Vector3 Middle { get { if (all.Count == 0) return Vector3.zero; var t = all[all.Count == 1 ? 0 : 0].transform.position; return t + Vector3.up * (all.Count == 1 ? top : .7f); } } float top = 2;
        static GameObject Arrow(Transform p, Vector3 at, float yaw, Material m, float size = 1)
        {
            if (!arrow) { arrow = new Mesh { vertices = new[] { new Vector3(-.12f, 0, -.3f), new Vector3(.12f, 0, -.3f), new Vector3(.12f, 0, .05f), new Vector3(-.12f, 0, .05f), new Vector3(-.3f, 0, .05f), new Vector3(.3f, 0, .05f), new Vector3(0, 0, .42f) }, triangles = new[] { 0, 3, 1, 1, 3, 2, 4, 6, 5, 0, 1, 3, 1, 2, 3, 4, 5, 6 } }; var n = new Vector3[7]; for (int i = 0; i < 7; i++) n[i] = Vector3.up; arrow.normals = n; arrow.RecalculateBounds(); }
            var g = new GameObject("arrow"); g.transform.SetParent(p, false); g.transform.localPosition = at; g.transform.localRotation = Quaternion.Euler(0, yaw, 0); g.transform.localScale = Vector3.one * size; g.AddComponent<MeshFilter>().sharedMesh = arrow; g.AddComponent<MeshRenderer>().sharedMaterial = m; return g;
        }
        /// <summary>Green or red belts for a planned line; blue for a lesson.</summary>
        public void Line(World w, List<PlanCell> l, bool lesson)
        {
            long k = w.layout * 31L + l.Count; foreach (var c in l) k = unchecked(k * 1000003 + c.x * 7919 + c.z * 104729 + c.rot * 13 + c.err * 5); if (k == key) return; Clear(); key = k; Last = l; var plan = new Dictionary<(int, int), Building>(); foreach (var c in l) plan[(c.x, c.z)] = new Building { kind = c.split ? BKind.Splitter : BKind.Belt, x = c.x, z = c.z, rot = c.rot }; System.Func<int, int, Building> at = (x, z) => plan.TryGetValue((x, z), out var b) ? b : w.At(x, z);
            foreach (var c in l) { if (lesson && c.old) continue; var b = plan[(c.x, c.z)]; if (c.split) { var sp = Model.Make("splitter", null, Mats.Ghost(c.err == 0)); b.y = w.f.Height(b.CX, b.CZ); Views.Pose(w, b, sp.transform); sp.transform.position += Vector3.up * .05f; all.Add(sp); continue; } var q = w.Shape(b, at); if (c.old) q.y += .03f; var m = Model.Make("belt", null, lesson ? Holo.Blue : Mats.Ghost(c.err == 0)); Views.Lay(m.transform, b, q, false); Views.Dress(m, q, m.GetComponentsInChildren<MeshRenderer>(true)); q.At(.5f, out float ax, out float az, out float dx, out float dz); Arrow(m.transform, new Vector3(ax, q.H(.5f) + .46f, az), Mathf.Atan2(dx, dz) * Mathf.Rad2Deg, lesson ? Blue : Mats.Ghost(c.err == 0)); all.Add(m); }
        }
        /// <summary>A machine with an arrow where loads come out and small ones where they may go in.</summary>
        public void Machine(World w, Building t, int state)
        {
            long k = ((long)t.kind * 8 + t.rot) * 8 + state; if (k != key)
            {
                Clear(); key = k; LastRot = t.rot; top = Mathf.Min(3.4f, Views.Solid[(int)t.kind] + .3f); var mat = state == 2 ? Blue : Mats.Ghost(state == 0); var m = Model.Make(t.kind.ToString().ToLower(), null, mat); all.Add(m); Views.FixExit(m, t);
                if (t.Def.output) { if (World.Split(t.kind)) for (int i = -1; i < 2; i++) Arrow(m.transform, Quaternion.Euler(0, i * 90, 0) * new Vector3(0, .62f, .95f), i * 90, mat); else Arrow(m.transform, Views.Exit(t) + Vector3.up * .62f, 0, mat, 1.5f); }
                if (World.Takes(t.kind)) for (int i = World.Split(t.kind) ? 2 : 1; i < (World.Split(t.kind) ? 3 : 4); i++) { float d = ((i & 1) == 0 ? t.Def.d : t.Def.w) * .5f + .45f; Arrow(m.transform, Quaternion.Euler(0, i * 90, 0) * new Vector3(0, .62f, d), i * 90 + 180, Blue, .8f); }
            }
            Views.Pose(w, t, all[0].transform);
        }
    }
}
