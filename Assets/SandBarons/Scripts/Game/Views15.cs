using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>0.20: the buried pyramid outside and inside, the camp of the bandits, the garage, and the moving parts of trucks, pumps and the airship.</summary>
    public partial class Views
    {
        // ---------------- the pyramid
        void Monument() { if (!w.pyr) return; foreach (var g in new List<GameObject>(scenery)) { if (!g || g.name == "city") continue; var p = g.transform.position; if (w.ByPyr(p.x, p.z, 3)) { scenery.Remove(g); Destroy(g); } } var m = Model.Make("pyramid", transform); m.transform.position = new Vector3(w.pyrX, w.pyrY, w.pyrZ); m.name = "city"; pyrGo = m.gameObject; }
        GameObject pyrGo; Model kingDoor; float slabY; Material dayM;
        void PyrHall(Cave c)
        {
            caveGo = new GameObject("pyramid"); caveGo.transform.SetParent(transform, false); traps.Clear(); torches.Clear(); shrooms.Clear(); var go = caveGo.transform; float y0 = Cave.Depth; Vector3 P(float s, float l, float y) { c.At(s, l, out float x, out float z); return new Vector3(x, y0 + y, z); } var fw = (P(1, 0, 0) - P(0, 0, 0)).normalized; var sd = (P(0, 1, 0) - P(0, 0, 0)).normalized; var rot = Quaternion.LookRotation(fw); var rn = new System.Random(c.id * 7 + w.f.Seed); float R(float a, float b) => a + (b - a) * (float)rn.NextDouble();
            Bits wall = new Bits { vary = .30f }, floor = new Bits { vary = .24f }, gold = new Bits(), blue = new Bits(); Model Put(string n, float s, float l, float yaw, float y = 0, float k = 1) { var m = Model.Make(n, go); m.transform.SetPositionAndRotation(P(s, l, y), rot * Quaternion.Euler(0, yaw, 0)); m.transform.localScale = Vector3.one * k; return m; }
            bool Post(int i, int j) => Cave.High(i, j) <= 0 && Cave.High(i - 1, j) > 0 && Cave.High(i + 1, j) > 0 && Cave.High(i, j - 1) > 0 && Cave.High(i, j + 1) > 0; float Hi(int i, int j) { float h = Cave.High(i, j); return h > 0 || !Post(i, j) ? h : Cave.High(i - 1, j); }
            for (int i = 0; i < Cave.PA; i++) for (int j = 0; j < Cave.PB; j++)
            {
                float h = Hi(i, j), s = Cave.PS + i, l = Cave.PL + j; if (h <= 0) continue; floor.Bar(P(s + .012f, l + .5f, -R(0, .012f)), P(s + .988f, l + .5f, -R(0, .012f)), sd, .976f, .3f); floor.Bar(P(s, l + .5f, -.05f), P(s + 1, l + .5f, -.05f), sd, 1, .2f); wall.Bar(P(s, l + .5f, h + .5f), P(s + 1, l + .5f, h + .5f), sd, 1, .5f); if (i % 3 == 0) wall.Bar(P(s + .25f, l + .5f, h), P(s + .75f, l + .5f, h), sd, 1, .26f); if (Post(i, j)) { var col = Put("lotus", s + .5f, l + .5f, 0); col.transform.localScale = new Vector3(1, h / 8.5f, 1); }
                // where a high hall meets a low one
                foreach (int k in new[] { -1, 1 }) { float q = Hi(i + k, j), e = k < 0 ? s : s + 1; if (q > 0 && q < h - .01f) { wall.Bar(P(e + k * .3f, l, h), P(e + k * .3f, l + 1, h), fw, .6f, h - q); gold.Bar(P(e, l, q + .16f), P(e, l + 1, q + .16f), fw, .10f, .13f); } q = Hi(i, j + k); e = k < 0 ? l : l + 1; if (q > 0 && q < h - .01f) { wall.Bar(P(s, e + k * .3f, h), P(s + 1, e + k * .3f, h), sd, .6f, h - q); gold.Bar(P(s, e, q + .16f), P(s + 1, e, q + .16f), sd, .10f, .13f); } }
            }
            // walls in one piece from corner to corner: courses of blocks, a painted frieze between two bands of gold
            int nr = 0; void Run(System.Func<float, float, float, Vector3> at, Vector3 n, float a, float b, float h, bool plain)
            {
                int rows = Mathf.CeilToInt(h / .85f); float rh = h / rows; for (int r = 0; r < rows; r++) for (float s = a - r % 2 * .7f; s < b; s += 1.4f) { float s0 = Mathf.Max(a, s), s1 = Mathf.Min(b, s + 1.4f); if (s1 - s0 < .05f) continue; float o = .3f - R(0, .02f); wall.Bar(at(s0 + .012f, o, (r + 1) * rh - .012f), at(s1 - .012f, o, (r + 1) * rh - .012f), n, .6f, rh - .024f); }
                float len = b - a; gold.Bar(at(a, -.012f, 1.55f), at(b, -.012f, 1.55f), n, .05f, .06f); blue.Bar(at(a, -.008f, 1.47f), at(b, -.008f, 1.47f), n, .04f, .16f); gold.Bar(at(a, -.012f, 1.28f), at(b, -.012f, 1.28f), n, .05f, .06f); if (len > 2.4f && !plain) Fresco(at(a + .3f, -.022f, 1.58f), at(b - .3f, -.022f, 1.58f), Mathf.Min(h > 6 ? 1.7f : 1.15f, h - 1.95f), n, go, nr); if (h > 6) { gold.Bar(at(a, -.012f, 4.6f), at(b, -.012f, 4.6f), n, .06f, .10f); blue.Bar(at(a, -.008f, 5.0f), at(b, -.008f, 5.0f), n, .04f, .34f); gold.Bar(at(a, -.012f, 5.2f), at(b, -.012f, 5.2f), n, .06f, .10f); }
                nr++; if (plain || len < 2.9f || len < 4.5f && nr % 2 == 0) return; int k = Mathf.Max(1, Mathf.RoundToInt(len / 6.5f)); for (int i = 0; i < k; i++) { var m = Model.Make("torch", go); var p = at(a + len * (i + .5f) / k, -.02f, h > 6 ? 2.3f : 1.9f); m.transform.SetPositionAndRotation(p, Quaternion.LookRotation(n)); torches.Add(p + n * .3f + Vector3.up * .8f); }
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int j = 0; j < Cave.PB; j++) for (int i = 0; i < Cave.PA;) { float h = Hi(i, j); if (h <= 0 || Hi(i, j + side) > 0) { i++; continue; } int e = i; while (e < Cave.PA && Mathf.Abs(Hi(e, j) - h) < .01f && Hi(e, j + side) <= 0) e++; float l = Cave.PL + j + (side > 0 ? 1 : 0); int sg = side; Run((s, o, y) => P(s, l + sg * o, y), -sd * side, Cave.PS + i, Cave.PS + e, h, false); i = e; }
                for (int i = 0; i < Cave.PA; i++) for (int j = 0; j < Cave.PB;) { float h = Hi(i, j); if (h <= 0 || Hi(i + side, j) > 0) { j++; continue; } int e = j; while (e < Cave.PB && Mathf.Abs(Hi(i, e) - h) < .01f && Hi(i + side, e) <= 0) e++; float s = Cave.PS + i + (side > 0 ? 1 : 0); int sg = side; Run((l, o, y) => P(s + sg * o, l, y), -fw * side, Cave.PL + j, Cave.PL + e, h, sg < 0 && s < -24.5f && Cave.PL + j < 3); j = e; }
            }
            foreach (var (bt, mt) in new[] { (wall, "tomb"), (floor, "tombfloor"), (gold, "gold"), (blue, "blue") }) bt.Put(mt, go, P(0, 0, 0));
            // rock behind it all, so that no light comes in through the cracks
            { var back = new Bits(); foreach (var q in Cave.Rooms) { float a = q.s0 - .7f, b = q.s1 + .7f, m = (q.l0 + q.l1) * .5f, wd = q.l1 - q.l0; back.Bar(P(a, m, -.26f), P(b, m, -.26f), sd, wd + 1.4f, .3f); back.Bar(P(q.s0 + .12f, m, q.h + .9f), P(q.s1 - .12f, m, q.h + .9f), sd, wd - .24f, .45f); } for (int i = 0; i < Cave.PA; i++) for (int j = 0; j < Cave.PB; j++) { float h = Hi(i, j), s = Cave.PS + i, l = Cave.PL + j; if (h <= 0) continue; foreach (int k in new[] { -1, 1 }) { if (Hi(i + k, j) <= 0) { float e = (k < 0 ? s : s + 1) + k * .48f; back.Bar(P(e, l - (Hi(i + k, j - 1) <= 0 ? .7f : -.12f), h + .6f), P(e, l + (Hi(i + k, j + 1) <= 0 ? 1.7f : .88f), h + .6f), fw, .16f, h + 1); } if (Hi(i, j + k) <= 0) { float e = (k < 0 ? l : l + 1) + k * .48f; back.Bar(P(s - (Hi(i - 1, j + k) <= 0 ? .7f : -.12f), e, h + .6f), P(s + (Hi(i + 1, j + k) <= 0 ? 1.7f : .88f), e, h + .6f), sd, .16f, h + 1); } } } back.Put("hole", go, P(0, 0, 0)); }
            // the way out: steps up to the daylight of the gate
            var st = new Bits { vary = .2f }; for (int k = 0; k < 6; k++) st.Bar(P(-23.35f - k * .28f, -1.3f, .22f * (k + 1)), P(-23.35f - k * .28f, 1.3f, .22f * (k + 1)), fw, .30f, .22f * (k + 1) + .1f); foreach (int e in new[] { -1, 1 }) { st.Bar(P(-24.96f, e * 1.25f, 3.7f), P(-24.55f, e * 1.25f, 3.7f), sd, .5f, 3.8f); } st.Bar(P(-24.96f, 0, 4.1f), P(-24.5f, 0, 4.1f), sd, 3.2f, .5f); st.Put("tomb", go, P(-24, 0, 0));
            if (!dayM) dayM = new Material(Mats.Get("lamp")); var q0 = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q0.GetComponent<Collider>()); q0.name = "daylight"; q0.transform.SetParent(go, false); q0.transform.SetPositionAndRotation(P(-24.93f, 0, 2.45f), Quaternion.LookRotation(-fw)); q0.transform.localScale = new Vector3(2.0f, 2.3f, 1); q0.GetComponent<MeshRenderer>().sharedMaterial = dayM;
            // the king and what is his
            kingDoor = Put("kingdoor", Cave.KingS, 0, 0); slabY = c.shut ? 0 : -3.36f; Put("pharaoh", 25.4f, 0, 180, 0, 1.25f); foreach (int e in new[] { -1, 1 }) { torches.Add(P(23.4f, e * 3.4f, 2.6f)); Put("goldheap", 20.0f, e * 5.5f, 30 * e, 0, 1.1f); Put("goldheap", 25.6f, e * 5.4f, 100 * e, 0, 1.35f); Put("goldheap", 26.1f, e * 2.5f, 10, 0, .7f); Put("statue", 11.9f, e * 3.1f, 180, 0, .92f); Put("statue", -7.9f, e * 3.1f, 0, 0, .92f); } Put("sarcophagus", -15.8f, 16.4f, 90); Put("sarcophagus", -20.6f, 16.4f, 90); Put("goldheap", 6.6f, 16.6f, 0, 0, .6f); Put("goldheap", -3.9f, -17.2f, 60, 0, .6f);
            Dress(c); foreach (var t in c.traps) { if (t.kind == 1) { var m = Put("blade", t.s, t.l, 0, 3.1f); traps.Add((t, m.transform)); continue; } int n = Mathf.Max(1, Mathf.RoundToInt(t.w * 2 / 3.7f)); float wd = t.w * 2 / n; for (int k = 0; k < n; k++) { var m = Put("spikes", t.s, t.l - t.w + wd * (k + .5f), 0); m.transform.localScale = new Vector3(wd / 3.7f, 1, 1); traps.Add((t, m.P("body"))); } }
        }
        /// <summary>Drifts along the walls, jars in the corners, sand that trickles in.</summary>
        void PyrDress(Cave c, List<(Vector3, float, float, float, float)> l, System.Action<string, Vector3, float, float> put, System.Func<float, float, float, Vector3> P, System.Random r)
        {
            float R(float a, float b) => a + (b - a) * (float)r.NextDouble(); for (int i = 0; i < Cave.PA; i++) for (int j = 0; j < Cave.PB; j++) { if (Cave.High(i, j) <= 0) continue; float s = Cave.PS + i + .5f, a = Cave.PL + j + .5f; int ds = Cave.High(i + 1, j) <= 0 ? 1 : Cave.High(i - 1, j) <= 0 ? -1 : 0, da = Cave.High(i, j + 1) <= 0 ? 1 : Cave.High(i, j - 1) <= 0 ? -1 : 0; if (ds == 0 && da == 0 || s < -22) continue; bool corner = ds != 0 && da != 0; if (r.NextDouble() < (corner ? .8 : .20)) { float k = corner ? R(.9f, 1.5f) : R(.4f, .9f); l.Add((P(s + ds * .42f, a + da * .42f, 0), k, k * R(.28f, .46f), 1.2f, R(0, 6))); } else if (r.NextDouble() < (corner ? .9 : .07)) { bool lies = r.Next(3) == 0; put("jar", P(s + ds * .1f, a + da * .1f, lies ? .10f : 0), R(.8f, 1.6f), lies ? 82 : 0); } }
            foreach (var (s, a, h) in new[] { (-19.0f, -2.0f, 4.3f), (3.2f, 2.6f, 8.3f), (-5.4f, -2.7f, 8.3f), (22.5f, -4.6f, 6.8f), (2.4f, 15.5f, 4.5f), (-3.6f, -11.8f, 4.5f) }) { leaks.Add((P(s, a, h), Cave.Depth)); l.Add((P(s, a, 0), 1.35f, .66f, 1, 0)); }
        }
        void PyrTick(float dt)
        {
            if (!kingDoor) return; int have = w.SealsFound; for (int k = 0; k < 3; k++) { var t = kingDoor.P("seal" + k); if (t.parent != kingDoor.P("slab")) t.SetParent(kingDoor.P("slab"), true); t.gameObject.SetActive(k < have); } float to = cave.shut ? 0 : -3.36f; if (slabY > to + .001f) { slabY = Mathf.MoveTowards(slabY, to, dt * .55f); if (Random.value < dt * 14) dust.Puff(kingDoor.transform.position + kingDoor.transform.right * Random.Range(-1.9f, 1.9f) + Vector3.up * .15f, .7f, 1, .4f); } kingDoor.P("slab").localPosition = new Vector3(0, slabY, 0);
            dayM.SetColor("_Emit", Color.Lerp(new Color(.10f, .14f, .26f, .4f), new Color(1, .84f, .60f, .55f), Env.DayK));
        }

        // ---------------- the camp
        readonly List<GameObject> campG = new List<GameObject>(); Vector2 campKey = new Vector2(1e9f, 0); Transform campLid, campFlag; Vector3 campFire; Light campL; bool campOpen; float campSmoke; public Vector3 CampFireAt => campFire; public int CampThings => campG.Count;
        public void CampOpened() => campOpen = true;
        void CampClear() { foreach (var g in campG) if (g) { scenery.Remove(g); Destroy(g); } campG.Clear(); campLid = campFlag = null; if (campL) campL.enabled = false; campKey = new Vector2(1e9f, 0); campOpen = false; }
        void Camps(Vector3 cam, float dt)
        {
            var key = new Vector2(w.campX, w.campZ); if (w.camp && key != campKey)
            {
                CampClear(); campKey = key; float turn = (w.campX * 7 + w.campZ * 3) % 360; Model Put(string n, float a, float r, float yaw, float k = 1) { float q = (a + turn) * Mathf.Deg2Rad, x = key.x + Mathf.Sin(q) * r, z = key.y + Mathf.Cos(q) * r; var m = Model.Make(n, transform); m.transform.SetPositionAndRotation(new Vector3(x, w.f.Height(x, z) - .02f, z), Quaternion.Euler(0, a + turn + yaw, 0)); m.transform.localScale = Vector3.one * k; scenery.Add(m.gameObject); campG.Add(m.gameObject); return m; }
                foreach (var (a, r, k) in new[] { (0f, 6.6f, 1.15f), (78f, 7.0f, 1.0f), (212f, 6.8f, 1.05f) }) Put("campt", a, r, 180, k); var ma = Put("campmast", 290, 8.4f, 180); campFlag = ma.P("flag"); campLid = Put("camploot", 0, 0, 0).P("lid"); var po = Put("potfire", 140, 3.6f, 0); campFire = po.transform.position; Put("fire", 140, 3.6f, 0, .8f); Put("barrel", 40, 5.4f, 10); Put("barrel", 48, 5.9f, 60); Put("find_crate", 262, 5.6f, 20, .9f); Put("sack", 100, 4.2f, 0);
                if (!campL) { campL = new GameObject("camp light").AddComponent<Light>(); campL.transform.SetParent(transform, false); campL.type = LightType.Point; campL.range = 13; campL.color = new Color(1, .56f, .24f); campL.shadows = LightShadows.None; campL.renderMode = LightRenderMode.ForcePixel; }
            }
            if (campG.Count == 0) return; float d2 = (new Vector3(campKey.x, cam.y, campKey.y) - cam).sqrMagnitude; if (!w.camp && (d2 > 105 * 105 || World.Below(cam.y))) { CampClear(); return; }
            campL.enabled = d2 < 90 * 90 && !World.Below(cam.y); campL.transform.position = campFire + Vector3.up * .9f; campL.intensity = 1.9f * (1 - .8f * Env.DayK) * (.86f + .28f * Mathf.PerlinNoise(Time.time * 7, 3)); if (campFlag) campFlag.localRotation = Quaternion.Euler(0, 40 + Mathf.Sin(Time.time * 2.1f) * (8 + 14 * Env.Wind), 0); if (campOpen && campLid) campLid.localRotation = Quaternion.RotateTowards(campLid.localRotation, Quaternion.Euler(-104, 0, 0), dt * 120);
            if (d2 > 210 * 210 || World.Below(cam.y)) return; campSmoke += dt * (d2 < 1600 ? 26 : 5); while (campSmoke > 1) { campSmoke--; var q = Random.insideUnitCircle * .15f; if (d2 < 1600) dust.Flame(campFire + new Vector3(q.x, .12f + Random.value * .1f, q.y)); if (d2 >= 1600 || Random.value < .18f) dust.Smoke(campFire + Vector3.up * Random.Range(1f, 5f)); }
        }

        // ---------------- the garage
        void Wash(BView v, float dt)
        {
            var m = v.m; var g = m.P("gantry"); if (!v.set) { v.set = true; foreach (var n in new[] { "brL", "brR", "brT" }) m.P(n).SetParent(g, true); v.aim.x = -2.6f; } bool on = v.b.on; if (on) v.fly += dt * .55f; float to = on ? 2.6f * -Mathf.Cos(v.fly * 2) : -2.6f; v.aim.x = Mathf.MoveTowards(v.aim.x, to, dt * 2.4f); g.localPosition = new Vector3(0, 0, v.aim.x); v.shot = Mathf.MoveTowards(v.shot, on ? 1 : 0, dt * 1.5f); float r = dt * 480 * v.shot; m.P("brL").Rotate(0, r, 0, Space.Self); m.P("brR").Rotate(0, -r, 0, Space.Self); m.P("brT").Rotate(r, 0, 0, Space.Self);
            if (!on || (m.transform.position - Game.I.cam.transform.position).sqrMagnitude > 2500) return; if (Random.value < dt * 26) { int s = Random.value < .5f ? -1 : 1; var p = g.TransformPoint(new Vector3(s * 1.5f, Random.Range(.4f, 2.8f), Random.Range(-.3f, .3f))); dust.Puff(p, .45f, 1, .1f); dust.Grains(p, 5, 1.2f, Vector3.down + g.right * -s * .4f, .2f); }
        }

        // ---------------- vehicles and machines
        /// <summary>The three axles go up and down with their wheels.</summary>
        static void Under(CarView v, Rig rig, float dt) { for (int i = 0; i < 3; i++) { var t = v.m.P("ax" + i); if (!t) return; float l = v.axle[i * 2], r = v.axle[i * 2 + 1]; var p = t.localPosition; p.y = (l + r) * .5f; t.localPosition = p; t.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(r - l, 1.96f) * Mathf.Rad2Deg); } }
        /// <summary>The box of the truck goes up when it unloads, and the sand runs out under the gate.</summary>
        void Tip(Vehicle c, CarView v, float dt, bool near)
        {
            var bed = v.m.P("bed"); var gate = v.m.P("gate"); if (!bed || !gate) return; if (gate.parent != bed) { v.bedAt = bed.localPosition; gate.SetParent(bed, true); v.m.P("fill").SetParent(bed, true); } bool up = c.busy == 2 && World.Loaded(c) > 0 && Mathf.Abs(c.speed) < .6f; v.tip = Mathf.MoveTowards(v.tip, up ? 34 : 0, dt * (up ? 13 : 20)); bed.localRotation = Quaternion.Euler(-v.tip, 0, 0); gate.localRotation = Quaternion.Euler(Mathf.Min(v.tip * 1.5f, 48), 0, 0);
            if (up && near && v.tip > 14) { var p = bed.TransformPoint(new Vector3(Random.Range(-.9f, .9f), .25f, -.1f)); dust.Grains(p, 8, 1.6f, Vector3.down - v.m.transform.forward * .5f, .2f); if (Random.value < dt * 14) dust.Puff(p + Vector3.down * .6f, .8f, 1, .4f); }
        }
        /// <summary>Dust and scratches of a vehicle that has not seen the garage for long.</summary>
        void Worn(Vehicle c, CarView v) { int k = 1 + Mathf.RoundToInt((1 - c.care) * 12); if (k == v.worn) return; v.worn = k; if (agePb == null) agePb = new MaterialPropertyBlock(); Old(v.m, .04f + .80f * (1 - c.care), .55f * (1 - c.care), c.id); }
        void Strokes(BView v, float dt)
        {
            if ((v.m.transform.position - Game.I.cam.transform.position).sqrMagnitude > 3600) return; float a = v.spin * 260; v.m.P("pulL").localRotation = Quaternion.Euler(a % 360, 0, 0); v.m.P("pulR").localRotation = Quaternion.Euler((a + 90) % 360, 0, 0); for (int i = 0; i < 2; i++) { var t = v.m.P(i == 0 ? "rodL" : "rodR"); if (v.baseY == 0) v.baseY = t.localPosition.y; var p = t.localPosition; p.y = v.baseY + .15f * Mathf.Sin((a + i * 180) * Mathf.Deg2Rad); t.localPosition = p; }
        }
        static void Helm(AirView v, Vehicle c, float turn, float dt) { v.helm = Mathf.Lerp(v.helm, Mathf.Clamp(turn * 4, -130, 130), 1 - Mathf.Exp(-dt * 3)); v.m.P("helm").localRotation = Quaternion.Euler(0, 0, -v.helm); float k = Mathf.Clamp(c.speed / Rules.VSpeed[(int)VKind.Airship], -1, 1) * 30; v.m.P("levL").localRotation = Quaternion.Euler(k + v.helm * .05f, 0, 0); v.m.P("levR").localRotation = Quaternion.Euler(k - v.helm * .05f, 0, 0); }
        void Tick15(Vector3 cam, float dt) { Camps(cam, dt); if (pyrGo) pyrGo.SetActive(!World.Below(cam.y)); }
        void End15() { campG.Clear(); campKey = new Vector2(1e9f, 0); campLid = campFlag = null; campOpen = false; if (campL) campL.enabled = false; if (pyrGo) Destroy(pyrGo); pyrGo = null; kingDoor = null; }
    }
}
