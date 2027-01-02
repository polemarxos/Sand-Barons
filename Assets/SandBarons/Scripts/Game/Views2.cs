using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>What a player can choose for the suit. Packed in one number: suit colour, trim colour, hat.</summary>
    public static class Looks
    {
        public static readonly Color[] Trim = { H(0xB97A35), H(0x9C3A30), H(0x3F6C98), H(0x557A4C), H(0x6F4E86), H(0xC3A44C), H(0x2B2E33), H(0xB9748C), H(0x4E938A), H(0xDAD5C8), H(0xB89842), H(0x574A96) }, Suit = { H(0xD2C5AC), H(0xDCD6CA), H(0x4A4F57), H(0x6E7F5A), H(0x9C5B3C), H(0x3F5C7A), H(0x1E2024), H(0xB8912F), H(0x7A2E2A), H(0x2F6F62) };
        public static readonly string[] HatEn = { "None", "Crown", "Cowboy", "Antenna", "Top hat", "Miner", "Pharaoh", "Propeller", "Little worm", "Halo", "Teeth crown" }, HatEl = { "Τίποτα", "Κορώνα", "Καουμπόικο", "Κεραία", "Ημίψηλο", "Κράνος ορυχείου", "Φαραώ", "Έλικας", "Σκουληκάκι", "Φωτοστέφανο", "Στέμμα δοντιών" };
        static Color H(int h) => new Color((h >> 16) / 255f, (h >> 8 & 255) / 255f, (h & 255) / 255f);
        public static int Pack(int trim, int suit, int hat) => trim | suit << 4 | hat << 8; public static int T(int l) => (l & 15) % Trim.Length; public static int S(int l) => (l >> 4 & 15) % Suit.Length; public static int Hat(int l) => (l >> 8 & 15) % HatEn.Length;
        /// <summary>Dyed cloth after a summer in the sun.</summary>
        static Color Worn(Color c) { float g = c.r * .3f + c.g * .59f + c.b * .11f; return new Color(Mathf.Lerp(g * 1.04f, c.r, .70f) * .80f, Mathf.Lerp(g, c.g, .70f) * .80f, Mathf.Lerp(g * .94f, c.b, .70f) * .80f); }
        public static void Wear(Model suit, int l, int layer = 0)
        {
            suit.Dye("wrap", Worn(Trim[T(l)])); suit.Dye("cloth", Worn(Suit[S(l)])); var head = suit.P("head"); for (int i = head.childCount - 1; i >= 0; i--) if (head.GetChild(i).name.StartsWith("hat")) Object.DestroyImmediate(head.GetChild(i).gameObject);
            int h = Hat(l); if (h > 0) { var m = Model.Make("hat" + h, head, null, true, layer); m.transform.localPosition = new Vector3(0, h == 2 ? .285f : h == 5 ? .305f : h == 6 ? .29f : h == 7 ? .30f : h == 9 ? .34f : h == 10 ? .30f : .335f, -.01f); m.transform.localRotation = Quaternion.Euler(-4, 0, h == 1 ? 6 : 0); m.transform.localScale = Vector3.one * (h == 2 ? 1.08f : 1); } head.localScale = Vector3.one * .9f; Drape.On(suit);
        }
    }

    public partial class Views
    {
        class CarView { public bool clear; public readonly float[] axle = { .56f, .56f, .56f, .56f, .56f, .56f }; public float tip; public Vector3 bedAt; public int worn; public Model m; public float roll, steer, lastYaw; public Vector3 pos; public Light lamp; public Quaternion rot; public readonly GameObject[] seat = new GameObject[2]; public readonly int[] look = { -1, -1 }; public readonly float[] spin = new float[6]; public float broom; public Transform[] turn; }
        readonly Dictionary<int, CarView> cars = new Dictionary<int, CarView>(); readonly List<Light> lights = new List<Light>(); readonly List<BView> lampAt = new List<BView>(); float lampT;
        public static Quaternion Lie(Field f, float x, float z, float yaw, float len, float wid)
        {
            float s = Mathf.Sin(yaw * Mathf.Deg2Rad), c = Mathf.Cos(yaw * Mathf.Deg2Rad); float fr = f.Height(x + s * len, z + c * len), ba = f.Height(x - s * len, z - c * len), ri = f.Height(x + c * wid, z - s * wid), le = f.Height(x - c * wid, z + s * wid);
            return Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-Mathf.Atan2(fr - ba, 2 * len) * Mathf.Rad2Deg, 0, Mathf.Atan2(ri - le, 2 * wid) * Mathf.Rad2Deg);
        }
        /// <summary>What holds a wheel of the buggy: the mudguard goes with it, the arm swings, the spring gets shorter and longer.</summary>
        static void Leg(Model m, int i, Vector3 wheel, float steer)
        {
            const float R = .46f; var g = m.P("m" + i); if (g) { g.localPosition = wheel; g.localRotation = Quaternion.Euler(0, steer, 0); } var a = m.P("a" + i); var s = m.P("s" + i); if (!a || !s) return; float sd = i % 2 == 0 ? -1 : 1, up = Mathf.Atan2(wheel.y - R, .50f) * Mathf.Rad2Deg * sd;
            a.localRotation = Quaternion.Euler(0, 0, up); var foot = a.localPosition + a.localRotation * new Vector3(sd * .34f, -.06f, 0); var d = foot - s.localPosition; s.localRotation = Quaternion.FromToRotation(Vector3.down, d); s.localScale = new Vector3(1, d.magnitude / .614f, 1);
        }
        /// <summary>The two levers of the bulldozer: each goes with its own track.</summary>
        public static Vector3 LeverFoot(int i) => new Vector3(i == 0 ? -.24f : .24f, 1.22f, -.02f);
        public static float LeverTilt(Rig r, int i) => r == null ? 0 : Mathf.Clamp((i == 0 ? r.trackL : r.trackR) / Rules.VSpeed[1], -1, 1) * 15;
        public static void Legs(Model m) { for (int i = 0; i < 4; i++) { var w = m.P("w" + i); if (w && m.P("s" + i)) Leg(m, i, w.localPosition, 0); } }
        void Cars(float dt, int me)
        {
            gone.Clear(); foreach (var k in cars.Keys) if (!w.cars.Exists(c => c.id == k)) gone.Add(k); foreach (int k in gone) { Destroy(cars[k].m.gameObject); cars.Remove(k); }
            foreach (var c in w.cars)
            {
                if (c.kind == VKind.Titan || c.kind == VKind.Airship) continue; bool truck = c.kind == VKind.Truck || c.kind == VKind.Sweeper; if (!cars.TryGetValue(c.id, out var v)) { v = new CarView { m = Model.Make(CarModel(c.kind), transform), pos = new Vector3(c.x, w.f.Height(c.x, c.z), c.z), lastYaw = c.yaw, rot = Quaternion.Euler(0, c.yaw, 0) }; v.lamp = Spot(v.m.transform, truck ? new Vector3(0, 1.3f, 3.1f) : new Vector3(0, c.kind == VKind.Buggy ? 1.2f : 2.4f, c.kind == VKind.Buggy ? 1.9f : .4f), 8, 38, 72, 2.6f); cars[c.id] = v; }
                bool buggy = c.kind != VKind.Dozer; float rad = truck ? .56f : .46f; var rig = Game.I.garage.Of(c.id); var old = v.pos; if (rig != null) { v.pos = Garage.U(rig.Ahead); v.rot = Quaternion.Euler(rig.Pitch, rig.Yaw, rig.Roll); }
                else { var to = new Vector3(c.x, c.phys || c.auto ? c.y : w.f.Height(c.x, c.z), c.z); bool far = (to - v.pos).sqrMagnitude > 60; v.pos = far ? to : Vector3.Lerp(v.pos + v.rot * Vector3.forward * c.speed * dt, to, dt * 9); v.rot = Quaternion.Slerp(v.rot, c.auto ? Lie(w.f, c.x, c.z, c.yaw, 1.9f, 1) : Quaternion.Euler(c.pitch, c.yaw, c.roll), far ? 1 : dt * 11); }
                v.m.transform.SetPositionAndRotation(v.pos, v.rot); float yaw = v.rot.eulerAngles.y, turn = Mathf.DeltaAngle(v.lastYaw, yaw) / Mathf.Max(dt, 1e-3f); v.lastYaw = yaw; float sp = Vector3.Dot(v.pos - old, v.rot * Vector3.forward) / Mathf.Max(dt, 1e-3f); if (Mathf.Abs(sp) > 40) sp = 0; v.lamp.enabled = c.driver != 0 && Env.Dark; bool near = (v.pos - Game.I.cam.transform.position).sqrMagnitude < 3600; var side = v.rot * Vector3.right; var mt = v.m.transform;
                if (buggy)
                {
                    v.steer = Mathf.Lerp(v.steer, c.steer, dt * 14); v.roll += sp * dt / rad * Mathf.Rad2Deg; for (int i = 0; i < (truck ? 6 : 4); i++)
                    {
                        var wl = v.m.P("w" + i); var lp = wl.localPosition; float slip = 0, side2 = 0; bool on; if (rig != null) { var f = rig.feet[i]; lp.y = Mathf.Clamp(rig.Axle(i), rad - .26f, rad + .24f); on = f.ground; slip = f.slip; side2 = Mathf.Abs(f.side); v.spin[i] = f.spin * Mathf.Rad2Deg; }
                        else { var a = mt.TransformPoint(new Vector3(lp.x, rad, lp.z)); float gap = a.y - rad - w.f.Height(a.x, a.z); lp.y = Mathf.Lerp(lp.y, rad - Mathf.Clamp(gap, -.2f, .24f), dt * 18); on = gap < .22f; v.spin[i] = v.roll; }
                        wl.localPosition = lp; v.axle[i] = lp.y; wl.localRotation = Quaternion.Euler(0, i < 2 ? v.steer : 0, 0) * Quaternion.Euler(v.spin[i] % 360, 0, 0); if (!near) continue; if (!truck) Leg(v.m, i, lp, i < 2 ? v.steer : 0); var foot = mt.TransformPoint(new Vector3(lp.x, lp.y - rad + .02f, lp.z)); Mark(c.id * 8 + i, foot, side, .34f, on && w.f.Height(foot.x, foot.z) > w.f.Rock(foot.x, foot.z) + .05f, false);
                        if (!on) continue; if (slip > 1.5f && Random.value < dt * 24) dust.Grains(foot + Vector3.up * .05f, 9, 1.2f + slip * .45f, (v.rot * Vector3.back * Mathf.Sign(sp + .1f) + Vector3.up * .8f).normalized, .12f); float du = i > 1 ? Mathf.Abs(sp) * 1.1f + slip * 2 : side2 * 2; if (du > 4 && Random.value < dt * du * .8f) dust.Puff(foot + Vector3.up * .15f, .8f + slip * .05f, 1, .7f);
                    }
                    if (truck) Under(v, rig, dt); if (c.kind == VKind.Sweeper) Brooms(c, v, sp, dt, near); else if (truck) { Tip(c, v, dt, near); int load = World.Loaded(c); float k = load / (float)World.TruckCap; var fl = v.m.P("fill"); fl.gameObject.SetActive(load > 0); fl.localPosition = new Vector3(0, Mathf.Lerp(.28f, 1.02f, k), -1.45f) - v.bedAt; if (near && c.busy > 0 && Random.value < dt * 16) dust.Puff(mt.TransformPoint(new Vector3(Random.Range(-.8f, .8f), 2, Random.Range(-2.6f, -.4f))), .7f, 1, .3f); if (c.driver != 0 && Random.value < dt * 5) dust.Smoke(mt.TransformPoint(new Vector3(1.05f, 2.8f, .25f))); }
                }
                else
                {
                    for (int i = 0; i < 2; i++) { var lv = v.m.P("l" + i); if (lv) lv.localRotation = Quaternion.Euler(LeverTilt(rig, i), 0, 0); } var b = v.m.P("blade"); b.localRotation = Quaternion.RotateTowards(b.localRotation, Quaternion.Euler(c.blade ? 5 : -9, 0, 0), dt * 40); float l = sp, r = sp; if (rig != null) { l = rig.feet[0].spin; r = rig.feet[4].spin; v.spin[0] = l; v.spin[1] = r; } else { float tw = turn * Mathf.Deg2Rad * 1.08f; v.spin[0] += (sp + tw) * dt; v.spin[1] += (sp - tw) * dt; }
                    if (near) { Links(mt, -1, v.spin[0]); Links(mt, 1, v.spin[1]); for (int i = 0; i < 2; i++) { var foot = mt.TransformPoint(new Vector3(i == 0 ? -1.08f : 1.08f, 0, sp >= 0 ? -1.5f : 1.4f)); Mark(c.id * 8 + i, foot, side, .56f, foot.y - w.f.Height(foot.x, foot.z) < .15f && w.f.Height(foot.x, foot.z) > w.f.Rock(foot.x, foot.z) + .05f, true); } }
                    if (c.blade && Mathf.Abs(sp) > .4f) { if (Random.value < dt * 12) dust.Puff(v.pos + v.rot * new Vector3(Random.Range(-1.6f, 1.6f), .3f, 3), .7f, 1, .6f); if (Random.value < dt * 30) dust.Grains(v.pos + v.rot * new Vector3(Random.Range(-1.7f, 1.7f), 1.0f, 2.7f), 8, .9f, (v.rot * Vector3.forward + Vector3.down * .4f).normalized, .15f); } if (c.driver != 0 && Random.value < dt * 4) dust.Smoke(v.pos + v.rot * new Vector3(.35f, 2.5f, 1));
                }
                Worn(c, v); { bool clear = Game.I.ctl.Inside && Game.I.Me != null && Game.I.Me.veh == c.id; if (clear != v.clear) { v.clear = clear; foreach (var r in v.m.GetComponentsInChildren<MeshRenderer>(true)) if (r.name == "glass") r.enabled = !clear; } var sw = v.m.P("sw"); if (sw) { float t = WheelLean(c.kind); sw.localRotation = Quaternion.AngleAxis(WheelTurn(c.steer), new Vector3(0, Mathf.Cos(t), -Mathf.Sin(t))); } }
                for (int n = 0; n < 2; n++)
                {
                    int who = n == 0 ? c.driver : c.mate; Player d = null; if (who != 0) w.players.TryGetValue(who, out d); if (d == null) { if (v.seat[n]) Destroy(v.seat[n]); v.seat[n] = null; continue; }
                    if (!v.seat[n] || v.look[n] != d.look) { if (v.seat[n]) Destroy(v.seat[n]); v.look[n] = d.look; var s = Model.Make("suit", v.m.transform); Looks.Wear(s, d.look); foreach (var a in new[] { ("foot", "shin"), ("fore", "arm"), ("shin", "leg") }) foreach (var q in new[] { "L", "R" }) s.P(a.Item1 + q).SetParent(s.P(a.Item2 + q), true); s.transform.localPosition = truck ? new Vector3(n == 0 ? -.42f : .42f, .46f, .66f) : buggy ? new Vector3(n == 0 ? -.3f : .3f, -.06f, -.32f) : new Vector3(0, .62f, -.55f); foreach (var q in new[] { "L", "R" }) { s.P("leg" + q).localRotation = Quaternion.Euler(-82, 0, 0); s.P("shin" + q).localRotation = Quaternion.Euler(62, 0, 0); s.P("arm" + q).localRotation = Quaternion.Euler(n == 0 ? -52 : -38, 0, 0); s.P("fore" + q).localRotation = Quaternion.Euler(n == 0 ? -28 : -34, q == "L" && n == 1 ? 14 : 0, 0); } v.seat[n] = s.gameObject; }
                    v.seat[n].SetActive(!(who == me && Game.I.ctl.Inside) && !Climbs(who)); var hd = v.seat[n].GetComponent<Model>().P("head"); if (hd && who != me) hd.localRotation = Quaternion.Euler(Mathf.Clamp(d.pitch * .6f, -25, 25), Mathf.Clamp(Mathf.DeltaAngle(yaw, d.yaw), -70, 70), 0);
                }
            }
        }
        /// <summary>How flat the steering wheel lies on its column, and how far it is turned.</summary>
        public static float WheelLean(VKind k) => k == VKind.Buggy ? 1.0f : .92f; public static float WheelTurn(float steer) => Mathf.Clamp(steer, -40, 40) * 2.1f;
        public static string CarModel(VKind k) => k == VKind.Buggy ? "buggy" : k == VKind.Dozer ? "dozer" : k == VKind.Truck ? "truck" : k == VKind.Airship ? "airship" : k == VKind.Sweeper ? "sweeper" : "titan";
        public Transform CarAt(int id) => cars.TryGetValue(id, out var v) ? v.m.transform : null;
        public static Light Spot(Transform p, Vector3 at, float down, float range, float angle, float power) { var l = new GameObject("lamp").AddComponent<Light>(); l.transform.SetParent(p, false); l.transform.localPosition = at; l.transform.localRotation = Quaternion.Euler(down, 0, 0); l.type = LightType.Spot; l.range = range; l.spotAngle = angle; l.innerSpotAngle = angle * .4f; l.intensity = power; l.color = new Color(1, .93f, .80f); l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel; Haze.On(l, 1); return l; }

        /// <summary>Only the nearest few flood lights are real lights.</summary>
        void Lamps(Vector3 cam, float dt)
        {
            lampT -= dt; if (lampT > 0) return; lampT = .5f; lampAt.Clear(); foreach (var v in b.Values) if (v.b.on && (v.b.kind == BKind.Lamp || v.b.kind == BKind.Fire) || v.b.kind == BKind.Garage && !v.b.broken) lampAt.Add(v); lampAt.Sort((x, y) => (x.m.transform.position - cam).sqrMagnitude.CompareTo((y.m.transform.position - cam).sqrMagnitude));
            int max = PostFx.quality == 0 ? 3 : 7; while (lights.Count < max) { var l = new GameObject("flood").AddComponent<Light>(); l.transform.SetParent(transform, false); l.type = LightType.Point; l.shadows = LightShadows.None; l.renderMode = LightRenderMode.ForcePixel; Haze.On(l, 1); lights.Add(l); }
            for (int i = 0; i < lights.Count; i++) { bool on = i < max && i < lampAt.Count; lights[i].enabled = on; if (!on) continue; bool la = lampAt[i].b.kind == BKind.Lamp; if (lampAt[i].b.kind == BKind.Garage) { lights[i].transform.position = lampAt[i].m.transform.TransformPoint(new Vector3(0, 3.5f, .4f)); lights[i].range = 10; lights[i].intensity = 1.25f - .35f * Env.DayK; lights[i].GetComponent<Haze>().Much = 0; lights[i].color = new Color(1, .90f, .74f); continue; } lights[i].transform.position = lampAt[i].m.transform.TransformPoint(la ? new Vector3(0, 4.7f, 1.1f) : new Vector3(0, .85f, 0)); lights[i].range = la ? 19 : 12; lights[i].intensity = la ? 1.45f : 1.05f * (1 - .85f * Env.DayK) * (.93f + .07f * Mathf.Sin(i * 3)); lights[i].GetComponent<Haze>().Much = la ? 1 : .25f; lights[i].color = la ? new Color(1, .93f, .8f) : new Color(1, .58f, .28f); }
        }

        void More(BView v, float dt)
        {
            var o = v.b; var m = v.m; if (o.broken) { if (Random.value < dt * 7) dust.Smoke(m.transform.position + Vector3.up * 1.2f + Random.insideUnitSphere * .6f); m.transform.rotation = Quaternion.Euler(5, o.rot * 90, -7); return; }
            switch (o.kind)
            {
                case BKind.Battery: m.P("gauge").localScale = new Vector3(1, Mathf.Max(.02f, w.Store > 0 ? w.charge / w.Store : 0), 1); break;
                case BKind.Lamp: if (v.lampOn != (o.on ? 1 : 0)) { v.lampOn = o.on ? 1 : 0; foreach (var r in m.GetComponentsInChildren<MeshRenderer>()) if (r.name == "floodlamp") r.enabled = o.on; } break;
                case BKind.Fire: Burn(v, dt); break;
            }
        }

        // what stands or lies on the sand goes down with it
        readonly Dictionary<GameObject, float> sit = new Dictionary<GameObject, float>(); int sinkAt;
        void Sink()
        {
            for (int k = 0; k < 24 && scenery.Count > 0; k++) { var g = scenery[sinkAt = (sinkAt + 1) % scenery.Count]; if (!g || g.name == "city") continue; var p = g.transform.position; float h = w.f.Height(p.x, p.z); if (!sit.TryGetValue(g, out float d)) { sit[g] = p.y - h; continue; } float y = Mathf.Max(h + d, w.f.Rock(p.x, p.z) + Mathf.Min(d, 0)); if (y < p.y - .02f) { p.y = y; g.transform.position = p; } }
            for (int i = 0; i < finds.Length; i++) if (finds[i] && !World.Below(w.finds[i].y)) { var q = w.finds[i]; float d = q.kind == FindKind.Crystal ? .42f : q.kind == FindKind.Crate ? .47f : q.kind == FindKind.Piece ? .10f : .52f, y = w.f.Height(q.x, q.z) + d - .04f; if (y < q.y) { q.y = y; var p = finds[i].transform.position; p.y = y - d; finds[i].transform.position = p; } }
        }
        Quaternion OnRock(float x, float z, float yaw, float l) { float s = Mathf.Sin(yaw * Mathf.Deg2Rad), c = Mathf.Cos(yaw * Mathf.Deg2Rad), q = l * .5f; return Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-Mathf.Atan2(w.f.Rock(x + s * l, z + c * l) - w.f.Rock(x - s * l, z - c * l), 2 * l) * Mathf.Rad2Deg, 0, Mathf.Atan2(w.f.Rock(x + c * q, z - s * q) - w.f.Rock(x - c * q, z + s * q), 2 * q) * Mathf.Rad2Deg * .6f); }
        void Lands(System.Random r)
        {
            int house = 0; roomLamp.Clear(); foreach (var p in w.props) { if (p.kind == World.PBlock) continue; var m = Model.Make(p.kind == 0 && (house++ & 1) == 1 ? "city_house2" : new[] { "city_house", "city_tower", "city_dome", "whale", "fountain", "statue", "columns", "basalt", "", "ruin_arch", "ruin_hull" }[p.kind], transform); m.transform.SetPositionAndRotation(new Vector3(p.x, p.y, p.z), p.kind >= World.PArch ? Quaternion.Euler(p.yaw % 7 - 3, p.yaw, p.yaw % 9 - 4) : p.kind < 3 ? Quaternion.Euler(0, p.yaw, 0) : OnRock(p.x, p.z, p.yaw, p.kind == World.PWhale ? 4f : 2f)); if (p.kind == 0 || p.kind == 2) foreach (var q in m.GetComponentsInChildren<MeshRenderer>()) if (q.name == "lamp") roomLamp[w.props.IndexOf(p)] = q; scenery.Add(m.gameObject); m.gameObject.name = "city"; m.Dye("stone", new Color(.95f, .80f, .60f)); }
            if (w.relicsBelow && w.f.Gen > 1) for (int i = 0; i < 26; i++) { float a = (float)r.NextDouble() * 6.283f, d = 10 + 56 * (float)r.NextDouble(), x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d; if (new Vector2(x, z - 8).magnitude < 8 || new Vector2(x - World.TentX, z - World.TentZ).magnitude < 7) continue; var m = Model.Make("ammonite", transform); m.transform.SetPositionAndRotation(new Vector3(x, w.f.Rock(x, z) - .01f, z), OnRock(x, z, r.Next(360), .5f)); m.transform.localScale = Vector3.one * (.5f + 1.3f * (float)(r.NextDouble() * r.NextDouble())); m.gameObject.name = "city"; scenery.Add(m.gameObject); }
            if (w.f.Gen < 2) return; for (int i = 0, n = 0; i < 900 && n < 120; i++)
            {
                float x = (float)r.NextDouble() * 300 - 150, z = (float)r.NextDouble() * 300 - 150; bool c = Field.Land(x, z, 0) > .55f, g = Field.Land(x, z, 3) > .6f; if (!c && !g) continue; n++; var m = Model.Make(c ? "spire" : "fulgurite", transform); float k = c ? 1.0f + 1.5f * (float)(r.NextDouble() * r.NextDouble()) : 1f + 1.6f * (float)r.NextDouble(); m.transform.SetPositionAndRotation(new Vector3(x, (c ? Mathf.Max(w.f.Rock(x, z), w.f.Height(x, z) - .5f * k) : w.f.Height(x, z) - .15f), z), Quaternion.Euler(r.Next(-12, 12), r.Next(360), r.Next(-12, 12))); m.transform.localScale = Vector3.one * k; if (c) m.Dye("crystal", new Color(.20f, .47f, .66f)); scenery.Add(m.gameObject);
            }
        }
    }
}
