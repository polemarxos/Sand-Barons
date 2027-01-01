using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>Railways with their trains, and the caves under the rock.</summary>
    public partial class Views
    {
        // ---------------- trains
        class TrackView { public Track t; public GameObject rails; public Mesh[] mesh; public float da, db, s, roll; public Model loco; public readonly Model[] wag = new Model[2]; public Light lamp; public int kind = -1; public readonly Vector3[] at = new Vector3[3]; public readonly Quaternion[] rot = new Quaternion[3]; }
        readonly Dictionary<int, TrackView> trains = new Dictionary<int, TrackView>();
        static readonly Color[] LoadCol = { Color.white, new Color(.81f, .58f, .31f), new Color(.56f, .17f, .08f), new Color(.14f, .13f, .15f) };
        void KillTrack(TrackView v) { foreach (var m in v.mesh) Destroy(m); Destroy(v.rails); if (v.loco) Destroy(v.loco.gameObject); foreach (var m in v.wag) if (m) Destroy(m.gameObject); }
        class Bits { public float vary; readonly List<byte> sh = new List<byte>(); byte now = 255; public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public readonly List<int> t = new List<int>();
            /// <summary>A bar between two points, w wide and h high, its top at the points.</summary>
            public void Bar(Vector3 a, Vector3 b, Vector3 side, float w, float h)
            {
                now = (byte)(255 * (1 - vary * Random.value)); var up = Vector3.Cross(b - a, side).normalized; if (up.y < 0) up = -up; if (up.sqrMagnitude < .1f) up = Vector3.forward; var s = side * (w * .5f); var c = new[] { a - s, a + s, a + s - up * h, a - s - up * h, b - s, b + s, b + s - up * h, b - s - up * h }; void Q(int i, int j, int k, int l) { int o = v.Count; var nn = Vector3.Cross(c[j] - c[i], c[k] - c[i]).normalized; v.Add(c[i]); v.Add(c[j]); v.Add(c[k]); v.Add(c[l]); for (int q = 0; q < 4; q++) { n.Add(nn); sh.Add(now); } t.Add(o); t.Add(o + 1); t.Add(o + 2); t.Add(o); t.Add(o + 2); t.Add(o + 3); }
                bool flip = Vector3.Dot(Vector3.Cross(c[1] - c[0], c[5] - c[0]), up) > 0; if (flip) { Q(0, 1, 5, 4); Q(3, 7, 6, 2); Q(1, 2, 6, 5); Q(0, 4, 7, 3); Q(0, 3, 2, 1); Q(4, 5, 6, 7); } else { Q(0, 4, 5, 1); Q(3, 2, 6, 7); Q(1, 5, 6, 2); Q(0, 3, 7, 4); Q(0, 1, 2, 3); Q(4, 7, 6, 5); }
            }
            /// <summary>As an object of its own near its place: the patterns of the shader need small numbers.</summary>
            public GameObject Put(string mat, Transform on, Vector3 at) { for (int i = 0; i < v.Count; i++) v[i] -= at; var g = new GameObject(mat); g.transform.SetParent(on, false); g.transform.position = at; g.AddComponent<MeshFilter>().sharedMesh = Make(); g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get(mat); return g; }
            public Mesh Make() { var m = new Mesh { indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); var c = new Color32[v.Count]; for (int i = 0; i < c.Length; i++) c[i] = new Color32(i < sh.Count ? sh[i] : (byte)255, 0, 0, 255); m.colors32 = c; m.RecalculateBounds(); return m; }
        }
        /// <summary>Rails, sleepers and the posts that carry them over the hollows.</summary>
        void Lay(TrackView v)
        {
            var t = v.t; if (v.mesh != null) foreach (var m in v.mesh) Destroy(m); if (!v.rails) { v.rails = new GameObject("rails"); v.rails.transform.SetParent(transform, false); foreach (var n in new[] { "rail", "wood", "dark" }) { var g = new GameObject(n); g.transform.SetParent(v.rails.transform, false); g.AddComponent<MeshFilter>(); g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Get(n); } }
            v.da = t.da; v.db = t.db; Bits rail = new Bits(), wood = new Bits(), post = new Bits(); int N = t.x.Length; Vector3 P(int i) => new Vector3(t.x[i], t.Y(i), t.z[i]); Vector3 S(int i) { var d = P(Mathf.Min(N - 1, i + 1)) - P(Mathf.Max(0, i - 1)); return new Vector3(d.z, 0, -d.x).normalized; }
            for (int i = 0; i < N - 1; i++) { Vector3 a = P(i), b = P(i + 1), sa = S(i), sb = S(i + 1); foreach (float o in new[] { -.55f, .55f }) { rail.Bar(a + sa * o, b + sb * o, (sa + sb).normalized, .07f, .10f); rail.Bar(a + sa * o - Vector3.up * .09f, b + sb * o - Vector3.up * .09f, (sa + sb).normalized, .16f, .03f); } }
            for (int i = 0; i < N; i++)
            {
                Vector3 c = P(i) - Vector3.up * .115f, s = S(i), f = new Vector3(-s.z, 0, s.x); wood.Bar(c - f * .11f, c + f * .11f, s, 1.75f, .13f); if (i * t.Step < 8.5f || t.len - i * t.Step < 8.5f || i % 4 != 0) continue;
                float low = w.f.Rock(c.x, c.z) - .3f; if (c.y - low < .5f) continue; float top = c.y - .13f; wood.Bar(c - Vector3.up * .13f - f * .12f, c - Vector3.up * .13f + f * .12f, s, 2.1f, .2f);
                foreach (float o in new[] { -.75f, .75f }) post.Bar(new Vector3(c.x + s.x * o, top, c.z + s.z * o), new Vector3(c.x + s.x * o * 1.25f, low, c.z + s.z * o * 1.25f), f, .16f, .16f); for (float y = top - .3f; y - 1.6f > low; y -= 1.9f) { post.Bar(new Vector3(c.x - s.x * .8f, y, c.z - s.z * .8f), new Vector3(c.x + s.x * .85f, y - 1.5f, c.z + s.z * .85f), f, .07f, .07f); post.Bar(new Vector3(c.x + s.x * .8f, y, c.z + s.z * .8f) + f * .08f, new Vector3(c.x - s.x * .85f, y - 1.5f, c.z - s.z * .85f) + f * .08f, f, .07f, .07f); }
            }
            v.mesh = new[] { rail.Make(), wood.Make(), post.Make() }; for (int i = 0; i < 3; i++) v.rails.transform.GetChild(i).GetComponent<MeshFilter>().sharedMesh = v.mesh[i];
        }
        void Trains(float dt)
        {
            gone.Clear(); foreach (var k in trains.Keys) if (!w.tracks.Exists(t => t.id == k)) gone.Add(k); foreach (int k in gone) { KillTrack(trains[k]); trains.Remove(k); }
            foreach (var t in w.tracks)
            {
                if (!Game.I.IsHost) w.Sag(t); if (!trains.TryGetValue(t.id, out var v)) { trains[t.id] = v = new TrackView { t = t, s = t.s, loco = Model.Make("loco", transform) }; for (int i = 0; i < 2; i++) { v.wag[i] = Model.Make("wagon", transform); foreach (var q in new[] { "w0", "w1" }) v.wag[i].P(q).SetParent(v.wag[i].transform, true); } v.lamp = Spot(v.loco.transform, new Vector3(0, 1.7f, 2f), 7, 45, 66, 2.8f); Lay(v); }
                v.t = t; if (Mathf.Abs(v.da - t.da) > .03f || Mathf.Abs(v.db - t.db) > .03f) Lay(v);
                float old = v.s; v.s += t.v * t.dir * dt * (t.at < 0 ? 1 : 0); v.s = Mathf.Abs(t.s - v.s) > 12 ? t.s : Mathf.Lerp(v.s, t.s, 1 - Mathf.Exp(-dt * 6)); float mv = v.s - old; v.roll += mv / .30f * Mathf.Rad2Deg; float sp = Mathf.Abs(mv) / Mathf.Max(dt, 1e-3f);
                for (int i = 0; i < 3; i++) { float c = v.s + Track.Cars[i], h = i == 0 ? 1.15f : .7f; t.At(c - h, out float x0, out float y0, out float z0); t.At(c + h, out float x1, out float y1, out float z1); Vector3 a = new Vector3(x0, y0, z0), b = new Vector3(x1, y1, z1); var m = i == 0 ? v.loco : v.wag[i - 1]; v.at[i] = (a + b) / 2; v.rot[i] = Quaternion.LookRotation(b - a); float sw = Mathf.Clamp01(sp / 8); m.transform.SetPositionAndRotation(v.at[i], v.rot[i] * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 5 + i * 2) * .5f * sw)); for (int q = 0; q < (i == 0 ? 3 : 2); q++) m.P("w" + q).localRotation = Quaternion.Euler(v.roll, 0, 0); }
                int load = t.Load, kind = t.Kind; if (kind != v.kind && load > 0) { v.kind = kind; foreach (var m in v.wag) m.Dye("sand", LoadCol[kind]); } for (int i = 0; i < 2; i++) { float k = Mathf.Clamp01(load / (Track.Cap * .5f) - i); var fl = v.wag[i].P("fill"); fl.gameObject.SetActive(k > .02f); fl.localPosition = new Vector3(0, .75f - (1 - k) * .55f, 0); fl.localScale = new Vector3(.72f + k * .28f, 1, .84f + k * .16f); }
                v.lamp.enabled = Env.Dark && t.at < 0; if (sp > .3f && Random.value < dt * 9) dust.Smoke(v.loco.transform.TransformPoint(new Vector3(0, 2.5f, 1.15f))); if (sp > 5 && Random.value < dt * 10) dust.Puff(v.at[Random.Range(0, 3)] - Vector3.up * .1f, .8f, 1, .4f);
                foreach (int e in new[] { t.a, t.b }) if (this.b.TryGetValue(e, out var st)) { bool here = t.at == (e == t.a ? 0 : 1); int have = 0; foreach (int q in st.b.stock) have += q; int box = t.shown >= 0 ? e == t.a ? t.boxA : t.boxB : t.Total(t.box[e == t.a ? 0 : 1]); var fl = st.m.P("fill"); float k = Mathf.Clamp01((have + box) / 160f); fl.gameObject.SetActive(k > .01f); fl.localScale = new Vector3(1, .35f + k * .8f, 1); if (here && Random.value < dt * 8 && (t.off ? load > 0 : have > 0)) dust.Puff(v.at[Random.Range(1, 3)] + Vector3.up * 1.6f, .5f, 1, .3f); }
            }
        }
        public Transform TrainAt(int id) => trains.TryGetValue(id, out var v) ? v.loco.transform : null;
        /// <summary>Riders sit on the sand in the wagons.</summary>
        Vector3? TrainSeat(Player p) { if (!trains.TryGetValue(-p.veh, out var v)) return null; int n = 0; foreach (var q in w.players.Values) if (q.veh == p.veh && q.id < p.id) n++; return v.wag[n % 2].transform.TransformPoint(new Vector3(0, 1.78f, n < 2 ? .3f : -.7f)); }
        /// <summary>Is a train standing or passing within reach? 0 or its id. "push" moves someone on the rails aside.</summary>
        public int TrainNear(ref Vector3 p, bool push)
        {
            int best = 0; float bd = 4.2f; foreach (var v in trains.Values) for (int i = 0; i < 3; i++)
            {
                var l = Quaternion.Inverse(v.rot[i]) * (p - v.at[i]); float hz = i == 0 ? 2.1f : 1.35f; if (push && Mathf.Abs(l.x) < 1.2f && Mathf.Abs(l.z) < hz + .3f && l.y > -1.6f && l.y < 1.9f) { l.x = (l.x < 0 ? -1 : 1) * 1.22f; var q = v.at[i] + v.rot[i] * l; p.x = q.x; p.z = q.z; }
                float d = new Vector2(Mathf.Max(0, Mathf.Abs(l.x) - .9f), Mathf.Max(0, Mathf.Abs(l.z) - hz)).magnitude; if (d < bd && Mathf.Abs(l.y) < 5) { bd = d; best = v.t.id; }
            }
            return best;
        }

        // ---------------- caves
        Cave cave; GameObject caveGo; readonly List<Light> caveL = new List<Light>(); readonly List<(Vector3 p, Color c, float r, float i)> glow = new List<(Vector3, Color, float, float)>(); float caveT; Mesh caveM; readonly System.Random crng = new System.Random(3);
        public Vector3 Ladder => new Vector3(cave.SX, cave.Floor(cave.SX, cave.SZ), cave.SZ);
        void Cavern(Vector3 cam, float dt)
        {
            var c = World.Below(cam.y) ? w.CaveAt(cam.x, cam.z) : null; if (c != cave) { cave = c; if (caveGo) { Destroy(caveGo); Destroy(caveM); caveGo = null; } foreach (var l in caveL) l.enabled = false; if (c != null) { if (c.tomb) { caveM = null; TombHall(c); } else if (c.hull) { caveM = null; HullHall(c); } else if (c.pyr) { caveM = null; PyrHall(c); } else Hollow(c); } } if (c == null) return;
            // only the nearest things that glow are real lights
            caveT -= dt; if (caveT < 0) { caveT = .25f; glow.Clear(); glow.Add((Ladder + new Vector3(.9f, 1.7f, 0), new Color(1, .86f, .62f), 11, 2.0f)); for (int i = 0; i < w.finds.Count; i++) { var q = w.finds[i]; if (q.taken || !World.Below(q.y) || !c.In(q.x, q.z)) continue; if (q.kind == FindKind.Pearl) glow.Add((new Vector3(q.x, q.y + .9f, q.z), new Color(1, .80f, .86f), 9, 1.6f)); else if (q.kind == FindKind.Gem) glow.Add((new Vector3(q.x, q.y + .7f, q.z), new Color(.72f, .50f, 1), 5f, .62f)); else if (q.kind == FindKind.Egg) glow.Add((new Vector3(q.x, q.y + 1.3f, q.z), new Color(1, .70f, .38f), 7, 1.1f)); else if (q.kind == FindKind.Seal || q.kind == FindKind.Crown) glow.Add((new Vector3(q.x, q.y + 1.1f, q.z), new Color(1, .78f, .36f), q.kind == FindKind.Crown ? 9 : 5, q.kind == FindKind.Crown ? 1.8f : 1.0f)); else if (q.kind == FindKind.Gold) glow.Add((new Vector3(q.x, q.y + 1.4f, q.z), new Color(1, .78f, .36f), 8, 1.6f)); else glow.Add((new Vector3(q.x, q.y + .8f, q.z), new Color(.45f, 1, .85f), 6, 1.0f)); } if (c.tomb || c.hull || c.pyr) foreach (var s in torches) glow.Add((s, new Color(1, c.hull ? .80f : .58f, c.hull ? .55f : .24f), c.hull ? 8 : c.pyr ? 14 : 11, c.hull ? 1.3f : c.pyr ? 1.9f : 1.7f)); if (c.lake && boat) glow.Add((boat.transform.TransformPoint(new Vector3(0, 1.0f, 1.80f)), new Color(1, .80f, .50f), 12, 1.7f)); if (c.lake && boat) glow.Add((boat.transform.TransformPoint(new Vector3(.5f, 2.1f, -.9f)), new Color(.75f, .80f, .85f), 6, .8f)); foreach (var s in shrooms) glow.Add((s + Vector3.up * .8f, new Color(.40f, .95f, .85f), 5, .6f)); glow.Sort((a, b) => (a.p - cam).sqrMagnitude.CompareTo((b.p - cam).sqrMagnitude)); }
            int max = PostFx.quality == 0 ? c.pyr ? 4 : 2 : c.pyr ? 11 : 6; while (caveL.Count < max) { var l = new GameObject("glow").AddComponent<Light>(); l.transform.SetParent(transform, false); l.type = LightType.Point; l.shadows = LightShadows.None; l.shadowStrength = .85f; l.shadowBias = .06f; l.shadowNormalBias = .5f; l.shadowNearPlane = .15f; l.shadowResolution = LightShadowResolution.Medium; l.renderMode = LightRenderMode.ForcePixel; caveL.Add(l); }
            for (int i = 0; i < caveL.Count; i++) { bool on = i < max && i < glow.Count; caveL[i].enabled = on; if (!on) continue; var g = glow[i]; caveL[i].transform.position = g.p; caveL[i].range = g.r; caveL[i].color = g.c; bool fire = (c.tomb || c.pyr) && g.r > 10.5f; float fl = fire ? .80f + .28f * Mathf.PerlinNoise(Time.time * 7.3f, g.p.x * 3.1f + g.p.z) + .12f * Mathf.PerlinNoise(Time.time * 19, g.p.z * 5) : .92f + .08f * Mathf.Sin(Time.time * 1.7f + i); caveL[i].intensity = g.i * fl; if (fire) caveL[i].transform.position += new Vector3(Mathf.PerlinNoise(Time.time * 6, i) - .5f, Mathf.PerlinNoise(Time.time * 7, i + 9) - .5f, 0) * .05f; caveL[i].shadows = i < (PostFx.quality > 2 ? 3 : PostFx.quality > 1 ? 1 : 0) ? LightShadows.Soft : LightShadows.None; } Air2(cam, dt, c);
        }
        readonly List<Vector3> shrooms = new List<Vector3>();
        /// <summary>Floor, walls and roof as one skin, with what stands in there.</summary>
        void Hollow(Cave c)
        {
            caveGo = new GameObject("cave"); caveGo.transform.SetParent(transform, false); const float st = .25f; int n = (int)(Cave.Half * 2 / st) + 1; var v = new List<Vector3>(); var col = new List<Color32>(); var t = new List<int>(); var id = new int[n * n]; float X(int i) => c.ox - Cave.Half + i * st; float Z(int j) => c.z - Cave.Half + j * st; int s0 = w.f.Seed + 77; var wall = new float[n * n]; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) wall[j * n + i] = c.Wall(X(i), Z(j));
            for (int side = 0; side < 2; side++)
            {
                for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
                {
                    int k = j * n + i; id[k] = -1; if (side == 1 && new Vector2(X(i) - c.SX, Z(j) - c.SZ).sqrMagnitude < 1.5f * 1.5f) continue; bool near = false; for (int a = -1; a <= 1 && !near; a++) for (int b = -1; b <= 1; b++) { int I = Mathf.Clamp(i + a, 0, n - 1), J = Mathf.Clamp(j + b, 0, n - 1); if (wall[J * n + I] > -.55f) { near = true; break; } } if (!near) continue;
                    float x = X(i), z = Z(j), d = wall[k], rough = (Field.Noise(x * 1.9f, z * 1.9f, s0 + side) - .5f) * .30f + (Field.Noise(x * 4.3f, z * 4.3f, s0 + side + 2) - .5f) * .13f, y = side == 0 ? c.Floor(x, z) + rough * Mathf.Clamp01(.45f - d) * 1.2f : c.Roof(x, z) + rough * 1.6f; float ao = side == 0 ? Mathf.Clamp(.45f + d * .4f, .35f, 1) : Mathf.Clamp(.40f + d * .28f, .35f, .92f);
                    id[k] = v.Count; v.Add(new Vector3(x + (Field.Noise(x * 2.1f, z * 2.1f, s0 + 5) - .5f) * .28f * Mathf.Clamp01(1.2f - d), y, z + (Field.Noise(x * 2.1f, z * 2.1f, s0 + 6) - .5f) * .28f * Mathf.Clamp01(1.2f - d))); col.Add(new Color32((byte)(255 * ao), 0, 0, 255));
                }
                for (int j = 0; j < n - 1; j++) for (int i = 0; i < n - 1; i++) { int a = id[j * n + i], b = id[j * n + i + 1], e = id[j * n + n + i], f = id[j * n + n + i + 1]; if (a < 0 || b < 0 || e < 0 || f < 0) continue; if (side == 0) { t.Add(a); t.Add(e); t.Add(b); t.Add(b); t.Add(e); t.Add(f); } else { t.Add(a); t.Add(b); t.Add(e); t.Add(b); t.Add(f); t.Add(e); } }
            }
            Mats.Get("cave").SetVector("_Org", new Vector4(c.ox, Cave.Depth, c.z, 0)); caveM = new Mesh { indexFormat = IndexFormat.UInt32 }; caveM.SetVertices(v); caveM.SetColors(col); caveM.SetTriangles(t, 0); caveM.RecalculateNormals(); caveM.RecalculateBounds(); caveGo.AddComponent<MeshFilter>().sharedMesh = caveM; var re = caveGo.AddComponent<MeshRenderer>(); re.sharedMaterial = Mats.Get("cave"); re.shadowCastingMode = PostFx.quality > 1 ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            float top0 = c.Roof(c.SX, c.SZ) - Ladder.y; Rope(caveGo.transform, Quaternion.Euler(0, c.yaw, 0), top0 + 1.8f); { var sk = Model.Make("cavesky", caveGo.transform); sk.transform.SetPositionAndRotation(Ladder + Vector3.up * top0, Quaternion.Euler(0, c.yaw, 0)); SkyHole(); } var r = new System.Random(c.id * 31 + w.f.Seed); shrooms.Clear();
            for (int k = 0, a = 0; a < 1600 && k < (c.lake ? 130 : 70); a++)
            {
                float x = c.ox + ((float)r.NextDouble() * 2 - 1) * Cave.Half, z = c.z + ((float)r.NextDouble() * 2 - 1) * Cave.Half, d = c.Wall(x, z); int kind = r.Next(10); if (d < .15f || new Vector2(x - c.SX, z - c.SZ).magnitude < 1.8f) continue; float fl = c.Floor(x, z), ro = c.Roof(x, z); if (ro - fl < 1.2f || c.lake && kind >= 5 && fl < Cave.Water + .02f) continue; k++; Model m; float sz;
                if (kind < 5) { m = Model.Make("cavespike", caveGo.transform, Mats.Get("cave")); sz = .35f + (float)r.NextDouble() * .8f; if (ro - fl - 1.5f * sz < 2.0f && d > .8f) sz = Mathf.Max(.25f, (ro - fl - 2.0f) / 1.5f); m.transform.SetPositionAndRotation(new Vector3(x, ro + .12f, z), Quaternion.Euler(180, r.Next(360), 0)); }
                else if (kind < 8) { if (d > .8f) continue; m = Model.Make("cavespike", caveGo.transform, Mats.Get("cave")); sz = .3f + (float)r.NextDouble() * .5f; m.transform.SetPositionAndRotation(new Vector3(x, fl - .05f, z), Quaternion.Euler(0, r.Next(360), 0)); }
                else { if (d > 1.6f) continue; m = Model.Make("caveshroom", caveGo.transform); sz = .7f + (float)r.NextDouble() * .9f; m.transform.SetPositionAndRotation(new Vector3(x, fl - .03f, z), Quaternion.Euler(0, r.Next(360), 0)); if (shrooms.Count < (c.lake ? 22 : 12)) shrooms.Add(m.transform.position); }
                m.transform.localScale = Vector3.one * sz * (c.lake && kind < 5 ? 1.5f : 1);
            }
            if (c.lake) Flood(c); Dress(c);
        }
        /// <summary>Stones and dust from the roof while the cave shakes.</summary>
        public void Crumble(Vector3 near) { if (cave == null) return; var q = Random.insideUnitCircle * 5; float x = near.x + q.x, z = near.z + q.y; if (!cave.Free(x, z)) return; var p = new Vector3(x, cave.Roof(x, z) - .1f, z); dust.Puff(p, .7f, 1, -.6f); dust.Grains(p, 10, .6f, Vector3.down, .25f); }

        /// <summary>What travels on belts, as a picture for the menus.</summary>
        public GameObject ItemPic(int i, int layer) { var g = new GameObject("item") { layer = layer }; g.AddComponent<MeshFilter>().sharedMesh = im[i]; var m = mm[i]; g.AddComponent<MeshRenderer>().sharedMaterial = m; return g; }
        public bool HasItems => im != null;
    }
}
