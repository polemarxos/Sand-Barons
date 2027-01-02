using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>First person: walking, digging, building, using things.</summary>
    public partial class PlayerCtl : MonoBehaviour
    {
        public Camera cam; public Vector3 pos; public float yaw, pitch; float vy, bob, coolT, swing, footT; bool grounded; public Vector3 vel;
        public Light Lamp => lamp; public int lookTrain; public Cave lookCave; public bool lookOut; public float quake; int quakeEgg = -1; public float fade; float fadeTo; System.Action atDark; bool Down => World.Below(pos.y); public BKind? ghost; public VKind? car; public int rot, lookCar, lookWorm; public bool lampOn = true; Light lamp; float cYaw; public bool Inside, TestBrake; Vector3 camAt; bool camSet; Model carGhost; public bool removing; float removeHold; Vector2Int? dragFrom;
        Model tool; int toolN = -1; public Building look; public int lookFind = -1; public Vector3 digAt; public bool canDig; public int err; GameObject ring; public static float Sens = 1.8f; public float RemoveHold => removeHold; public float TestSwing; public GameObject ToolView => tool ? tool.gameObject : null;
        Game G => Game.I; World W => G.world;
        public void Spawn(int id) { Behind = PlayerPrefs.GetInt("behind", 0) == 1 && !AutoTest.Running; Inside = PlayerPrefs.GetInt("cab", 0) == 1 && !AutoTest.Running; quake = 0; fade = fadeTo = 0; atDark = null; pos = new Vector3(-3 + id * 1.6f, 0, 1.5f); pos.y = Floor(pos.x, pos.z, 99); yaw = 12; pitch = 6; vel = Vector3.zero; vy = 0; sink = soft = 0; rope = null; Cancel(); }
        public int moving; public void Cancel() { moving = 0; ghost = null; car = null; if (carGhost) Destroy(carGhost.gameObject); carGhost = null; removing = false; dragFrom = null; testTo = null; byHand = false; DragCount = 0; into = null; holo.Clear(); }

        readonly Near near = new Near(); static readonly Vector2[] Ring = MakeRing(); static Vector2[] MakeRing() { var r = new Vector2[8]; for (int i = 0; i < 8; i++) r[i] = new Vector2(Mathf.Cos(i * .7854f), Mathf.Sin(i * .7854f)) * .27f; return r; }
        /// <summary>The highest thing to stand on at a spot, not above "head".</summary>
        float Floor(float x, float z, float head)
        {
            if (World.Below(head)) { var c = W.CaveAt(x, z); return c == null ? head : c.Floor(x, z); } near.At(W, x, z); float y = W.f.Height(x, z); foreach (var q in W.caves) { float ax = x - q.x, az = z - q.z, d = ax * ax + az * az; if (q.pyr) continue; if (!q.hull && !q.tomb) { if (d < 5.3f && d > 1.9f && q.y + .34f > y) y = q.y + .34f * Mathf.Clamp01((5.3f - d) * 1.2f); continue; } if (d < 4.2f && d > 1.7f && q.y + .8f > y && q.y + .8f <= head) y = q.y + .8f; }
            y = Mathf.Max(y, near.Floor(x, z, head)); for (int i = 0; i < 8; i += 2) { y = Mathf.Max(y, near.Floor(x + Ring[i].x * .7f, z + Ring[i].y * .7f, head)); } for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { var b = W.At(Mathf.FloorToInt(x + i * .25f), Mathf.FloorToInt(z + j * .25f)); if (b != null && b.kind == BKind.Belt) { float t = b.y + Views.Solid[(int)b.kind]; if (t > y && t <= head) y = t; } } return y;
        }
        bool Blocked(float x, float z, float y)
        {
            if (World.Below(y)) { var c = W.CaveAt(x, z); return c == null || !c.Free(x, z); } if (Mathf.Abs(x) > 153 || Mathf.Abs(z) > 153 || Near.Rim(W, x, z, y + .55f, true)) return true; near.At(W, x, z); foreach (var r in Ring) if (near.Hit(x + r.x, z + r.y, y + .58f, y + 1.72f)) return true; return near.Hit(x, z, y + .58f, y + 1.72f);
        }
        /// <summary>Something was put or came where he stands: the nearest way out.</summary>
        void Free(float dt) { if (Down || !Blocked(pos.x, pos.z, pos.y)) return; for (float r = .1f; r < 4; r += .15f) for (int i = 0; i < 16; i++) { float x = pos.x + Mathf.Sin(i * .3927f) * r, z = pos.z + Mathf.Cos(i * .3927f) * r; if (Blocked(x, z, Mathf.Max(pos.y, W.f.Height(x, z)))) continue; float k = Mathf.Min(1, dt * 4 / r); pos.x += (x - pos.x) * k; pos.z += (z - pos.z) * k; return; } }
        /// <summary>Cars, worms, machines' arms and other people push him aside.</summary>
        void Pushed()
        {
            if (Down) return; var p = pos; var v = G.garage.Push(ref p); bool any = G.views.Bodies(ref p) || v != null; if (!any) return; float y = Mathf.Max(pos.y, W.f.Height(p.x, p.z)); if (!Blocked(p.x, p.z, y)) { pos.x = p.x; pos.z = p.z; }
            if (v != null && v.Value.magnitude > 5 && grounded) { vel = v.Value * 1.1f; vy = 3.2f; grounded = false; G.sfx.Play("thump", .8f); }
        }

        public void Tick(float dt, bool control)
        {
            if (!enabled) { return; } Turnover(dt, control); }
        void TickNow(float dt, bool control)
        {
            var me = G.Me; if (me == null) return; Vector3 wish = Vector3.zero; if (!lamp) lamp = Views.Spot(cam.transform, new Vector3(.15f, .1f, .5f), 4, 34, 74, 1.9f); if (!lamp.cookie) { lamp.cookie = Beam(); lamp.GetComponent<Haze>().Much = .14f; } if (control && Pad.Hit(KeyCode.F)) { lampOn = !lampOn; G.sfx.Play("click", .5f); } lamp.enabled = lampOn && (Env.Dark || Down) && me.veh == 0; lamp.intensity = (Down ? 1.5f : 1.9f) * Ahead(dt); lamp.range = Down ? 24 : 34; lamp.spotAngle = Down ? 104 : 80; Dim(dt, me); if (fadeTo > 0) control = false; if (control && me.veh == 0 && me.ride == 0 && Pad.Hit(KeyCode.V)) { SetBehind(!Behind); G.hud.Pop(Behind ? L.T("Camera behind you (V)", "Κάμερα πίσω σου (V)") : L.T("Through your own eyes (V)", "Μέσα από τα μάτια σου (V)"), 0); }
            Climate(me, dt); if (me.veh == World.BoatId) { Playing(me, false); Sail(me, dt, control); return; } if (me.veh != 0 || me.ride != 0) { Playing(me, false); Unfurnish(); Mounted(me, dt, control); return; } camSet = false;
            if (control)
            {
                var ms = Pad.Look(dt); yaw += ms.x; pitch = Mathf.Clamp(pitch - ms.y, -85, 85); float x = (Key(KeyCode.D) ? 1 : 0) - (Key(KeyCode.A) ? 1 : 0), z = (Key(KeyCode.W) ? 1 : 0) - (Key(KeyCode.S) ? 1 : 0); x += Pad.Move.x; z += Pad.Move.y; wish = Quaternion.Euler(0, yaw, 0) * Vector3.ClampMagnitude(new Vector3(x, 0, z), 1) * Rules.WalkSpeed(W.up[(int)Up.Boots]) * (Key(KeyCode.LeftShift) ? 1.55f : 1) * (G.Me != null && G.Me.role == World.Explorer ? 1.15f : 1) * World.AirPace(me) * Wade(dt);
                if (grounded && Pad.Hit(KeyCode.Space)) if (soft > .05f) sink += .10f; else { vy = 5.2f; grounded = false; arm.v += Vector3.down * .35f; }
            }
            if (!control && TestWalk > 0) wish = Quaternion.Euler(0, yaw, 0) * Vector3.forward * TestWalk; wish = Mire(wish, control, dt); Vector3 dir = wish.normalized; float slope = wish.sqrMagnitude > .1f ? (Land(pos.x + dir.x * .5f, pos.z + dir.z * .5f) - Land(pos.x, pos.z)) / .5f : 0; wish *= Mathf.Clamp(1 - slope * .55f, .35f, 1.15f);
            vel = Vector3.MoveTowards(vel, wish, dt * (grounded ? 38 : 9)); var gust = Gust(dt); gust += pull; gust += Whirl(dt); if (!Down && grounded && W.Sinks(pos.x, pos.z, out float sx, out float sz) is float sk && sk > 0) { gust += new Vector3(sx, 0, sz) * (sk * 1.9f); if (Random.value < dt * 5 * sk) G.views.Puff(pos, .3f, 1, .05f); } gust += Dragged(); float nx = pos.x + (vel.x + gust.x) * dt, nz = pos.z + (vel.z + gust.z) * dt; if (!Blocked(nx, pos.z, pos.y) || Blocked(pos.x, pos.z, pos.y)) pos.x = nx; else vel.x = 0; if (!Blocked(pos.x, nz, pos.y) || Blocked(pos.x, pos.z, pos.y)) pos.z = nz; else vel.z = 0; if (!Down) { pos.x = Mathf.Clamp(pos.x, -154, 154); pos.z = Mathf.Clamp(pos.z, -154, 154); } Traps(); Trembles(dt); Pushed(); Free(dt);
            if (!Down && lookTrainPush) G.views.TrainNear(ref pos, true); foreach (var q in W.caves) if (!Down && fadeTo <= 0 && (new Vector2(q.x - pos.x, q.z - pos.z)).sqrMagnitude < 1.2f && pos.y < q.y + .75f && W.Open(q)) Enter(q);
            float fl = Floor(pos.x, pos.z, pos.y + .56f); vy -= 14 * dt; pos.y += vy * dt; if (pos.y <= fl + .02f || grounded && pos.y - fl < .45f && vy <= 0) { if (vy < -2) { eye.v += Vector3.down * Mathf.Min(1.5f, -vy * .17f); arm.v += Vector3.down * Mathf.Min(.9f, -vy * .11f); } if (vy < -5) { G.sfx.Play("step", 1); G.views.Puff(pos, .8f, 4, .5f); } pos.y = pos.y < fl ? Mathf.MoveTowards(pos.y, fl, dt * 7 + (fl - pos.y) * .3f) : Mathf.Max(fl, pos.y - dt * 7); vy = 0; grounded = true; } else grounded = false;
            float sp = new Vector2(vel.x, vel.z).magnitude; bob += sp * dt * 1.75f; footT += grounded ? sp * dt : 0; if (grounded && !Down && !OnMetal && !Outside) G.views.Foot(pos, yaw, vel); if (footT > 2.1f) { footT = 0; G.sfx.Play(OnMetal ? "metalstep" : "step", OnMetal ? .16f : !Down && G.views.OnCloth(pos.x, pos.z) ? .15f : .5f); }
            eye.To(Vector3.zero, dt, 2.4f, .72f); if (Env.Storm > .2f && !Env.Under && !World.InTent(pos.x, pos.z)) { float gu = Env.Storm * Mathf.Pow(Mathf.PerlinNoise(Time.time * 1.1f, 3.7f), 2); kick.v += new Vector3((Mathf.PerlinNoise(Time.time * 4.3f, 1.3f) - .5f) * 62, (Mathf.PerlinNoise(Time.time * 3.7f, 8.1f) - .5f) * 84, 0) * (gu * dt); arm.v += new Vector3(Mathf.PerlinNoise(Time.time * 5.1f, 2.2f) - .5f, Mathf.PerlinNoise(Time.time * 6.3f, 5.5f) - .5f, 0) * (gu * dt * 2.4f); } kick.To(Vector3.zero, dt, 3.4f, .6f); var lv = Quaternion.Euler(0, -yaw, 0) * vel; roll = Mathf.Lerp(roll, Mathf.Clamp(-lv.x * .22f, -1.6f, 1.6f), 1 - Mathf.Exp(-dt * 7)); bobK = Mathf.MoveTowards(bobK, grounded ? Mathf.Clamp01(sp / 4) : 0, dt * 5); var side = Quaternion.Euler(0, yaw, 0) * Vector3.right; cam.transform.SetPositionAndRotation(pos + Vector3.up * (1.66f - sink + Mathf.Sin(bob * 2) * .026f * bobK + Mathf.Max(-.4f, eye.x.y)) + side * (Mathf.Cos(bob) * .014f * bobK), Quaternion.Euler(Mathf.Clamp(pitch + kick.x.x, -88, 88), yaw + kick.x.y, roll + Mathf.Cos(bob) * .25f * bobK)); LookAhead(dt);
            me.x = pos.x; me.y = pos.y - sink; me.z = pos.z; me.yaw = yaw; me.pitch = pitch; me.tool = (byte)W.Tool; Aim(); AimCamp(cam.transform.position, cam.transform.forward); if (me.sleep && wish.sqrMagnitude > .1f) G.AskSleep(false); bool busy = Playing(me, control) || Furniture(control); if (busy) { G.Me.anim = 0; if (tool) tool.gameObject.SetActive(false); return; } if (tool && !tool.gameObject.activeSelf) tool.gameObject.SetActive(true); if (control) Act(dt); else if (AutoTest.Running && ghost != null) Ghost(); Hold(dt);
        }
        float hurtT; void Traps()
        {
            hurtT -= Time.deltaTime; if (!Down || hurtT > 0 || fadeTo > 0) return; var c = W.CaveAt(pos.x, pos.z); if (c == null || !c.tomb && !c.pyr || c.Hit(pos.x, pos.z, pos.y - Cave.Depth, W.time) < 0) return; hurtT = 1.5f; G.sfx.Play("clang", .8f); G.sfx.Play("thump", 1); kick.v += new Vector3(40, Random.Range(-30f, 30f), 0); bool had = G.Me.sand > 0; G.AskHurt(); G.hud.Pop(had ? L.T("A trap! The sand in your pack is gone. Start again", "Παγίδα! Χάθηκε η άμμος του σακιδίου σου. Πάλι από την αρχή") : L.T("A trap! Start again", "Παγίδα! Πάλι από την αρχή"), 2); Go(() => ToStart(c));
        }
        void ToStart(Cave c) { c.At(c.pyr ? -20.6f : -20.4f, 0, out float x, out float z); pos = new Vector3(x, Cave.Depth, z); yaw = c.Dir; pitch = 2; vel = Vector3.zero; vy = 0; }
        public bool lookBed, lookChest, lookFolk, lookTable, lookNest, lookCamp, lookMap, lookWard, lookDoor; public int lookBedN;
        /// <summary>The bed and the chest in the tent, and whoever waits in the city with a job.</summary>
        void AimCamp(Vector3 o, Vector3 d)
        {
            lookBed = lookChest = lookFolk = lookTable = lookNest = lookCamp = lookMap = lookWard = lookDoor = false; if (Down || ghost != null || car != null || removing) return; var t = G.views.tentAt; if (t && World.InTent(pos.x, pos.z)) { float best = 99; int at = 0; void Try(Vector3 p, float far, float wide, int n) { var v = t.TransformPoint(p) - o; float a = Vector3.Angle(v, d) / wide; if (v.magnitude < far && a < 1 && a < best) { best = a; at = n; } } lookBedN = G.views.BedLook(o, d); if (lookBedN >= 0) { at = 1; best = .55f; } Try(Views.ChestAt, 3.2f, 24, 2); Try(Views.TableAt, 3, 26, 3); Try(Views.NestAt, 3, 24, 4); Try(Views.MapAt, 3, 26, 5); Try(Views.WardAt, 3, 26, 6); lookBed = at == 1; lookChest = at == 2; lookTable = at == 3; lookNest = at == 4; lookMap = at == 5; lookWard = at == 6; }
            if (t && !World.Below(pos.y) && World.NearDoor(pos.x, pos.z) && !(lookBed || lookChest || lookTable || lookNest || lookMap || lookWard)) { var v = t.TransformPoint(Views.DoorAt) - o; v.y *= .35f; if (v.magnitude < 3.6f && Vector3.Angle(v, new Vector3(d.x, d.y * .35f, d.z)) < 26 && G.views.DoorFree(o, d)) lookDoor = true; }
            if (W.jobBy >= 0 && W.job == 0) { var v = G.views.DwellerAt(W.jobBy, out _, out _) + Vector3.up * 1.4f - o; if (v.magnitude < 5 && Vector3.Angle(v, d) < 30) lookFolk = true; } if (W.camp && !Down) { var v = new Vector3(W.campX, W.f.Height(W.campX, W.campZ) + .6f, W.campZ) - o; if (v.magnitude < 4.6f && Vector3.Angle(v, d) < 30) lookCamp = true; } if (lookBed || lookChest || lookFolk || lookTable || lookNest || lookMap || lookWard || lookCamp && !Fists()) { look = null; canDig = false; lookCar = lookWorm = lookTrain = 0; }
        }
        /// <summary>Is somebody to fight close by?</summary>
        bool Fists() { foreach (var q in W.beasts) if (q.kind == BeastKind.Bandit && q.st > 3 && new Vector2(q.x - pos.x, q.z - pos.z).sqrMagnitude < 14) return true; return false; }
        float spunT; /// <summary>A whirlwind draws him in, turns him round, throws him up and lets him go.</summary>
        Vector3 Whirl(float dt)
        {
            spunT -= dt; if (Down) return Vector3.zero; foreach (var t in W.twists) { var d = new Vector3(t.x - pos.x, 0, t.z - pos.z); float l = d.magnitude; if (l > 11 || l < .01f) continue; float k = World.Power(t) * (1 - l / 11); if (l < 3.4f && spunT <= 0 && k > .3f) { spunT = 7; vy = 13; grounded = false; vel = Vector3.Cross(Vector3.up, d / l) * 9 - d / l * 3; kick.v += new Vector3(-50, 30, 0); G.sfx.Play("thump", 1); if (G.Me.hose != 0) G.AskHook(0); G.hud.Pop(L.T("The whirlwind threw you up!", "Σε πέταξε ψηλά ο ανεμοστρόβιλος!"), 2); return Vector3.zero; } if (spunT > 3) continue; d /= l; return (d * 2.6f + Vector3.Cross(Vector3.up, d) * 5.5f) * k; } return Vector3.zero;
        }
        float shelterT; public bool Safe = true;
        /// <summary>The storm pushes whoever stands in the open.</summary>
        Vector3 Gust(float dt) { if (Env.Storm < .3f || Down || W.storm <= 0) { Safe = true; return Vector3.zero; } shelterT -= dt; if (shelterT < 0) { shelterT = .25f; Safe = W.Shelter(pos.x, pos.z); } if (Safe) return Vector3.zero; float k = Env.Storm * W.Gale * (1.3f + 1.1f * Mathf.PerlinNoise(Time.time * .7f, 3)); return new Vector3(Rules.WindX, 0, Rules.WindZ) * k; }
        /// <summary>A heavy blow on the ground close by.</summary>
        public void Shake(float far) { if (far > 14 || AutoTest.Running) return; float k = 1 - far / 14; kick.v += new Vector3(Random.Range(-14f, 14f), Random.Range(-7f, 7f), 0) * k; arm.v += Vector3.down * .25f * k; }
        /// <summary>Does he walk on a machine or a deck and not on sand?</summary>
        bool OnMetal { get { if (Down) return false; var b = W.At(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.z)); return b != null && pos.y > b.y + .3f && pos.y > W.f.Height(pos.x, pos.z) + .25f; } }
        float quakeF, quakeE;
        /// <summary>The ground trembles for a while.</summary>
        public void Quake(float force, float time) { quakeF = AutoTest.Running ? 0 : force; quakeE = Time.time + time; }
        void Trembles(float dt) { if (Time.time > quakeE || quakeF < .02f) return; float k = quakeF * Mathf.Clamp01(quakeE - Time.time); kick.v += new Vector3(Random.Range(-60f, 60f), Random.Range(-40f, 40f), 0) * k * dt; }
        /// <summary>Sand that slides takes him with it.</summary>
        Vector3 Dragged() { if (Down || W.slides.Count == 0) return Vector3.zero; float k = W.Drag(pos.x, pos.z, out float dx, out float dz); return new Vector3(dx, 0, dz) * (k * 3.6f); }
        // ---------------- quicksand
        public float sink, soft; Vector3 pull; Vector3? rope, tug; float tugT, ropeT, pullT, warnT; public int lookBeast, lookMis = -1, lookMate; public bool lookSecret; public bool Roping => rope != null;
        /// <summary>In quicksand only slow steps go on, and they hardly sink him. Running and jumping do.</summary>
        Vector3 Mire(Vector3 wish, bool control, float dt)
        {
            pull = Vector3.zero; soft = Down || !grounded && sink <= 0 ? 0 : W.Quick(pos.x, pos.z); tugT -= dt; if (soft <= .02f) { sink = Mathf.MoveTowards(sink, 0, dt * 1.6f); rope = null; if (sink > .05f) wish *= .5f; return wish; }
            if (warnT <= 0) { G.hud.Pop(L.T("Quicksand! Do not run: slow steps to the edge, or E on something solid for the rope", "Κινούμενη άμμος! Μην τρέχεις: αργά βήματα ως την άκρη, ή E σε κάτι στερεό για το σκοινί"), 2); G.sfx.Play("loop_sand", .5f); } warnT = 4; bool fast = control && Key(KeyCode.LeftShift) || wish.magnitude > Rules.WalkSpeed(W.up[(int)Up.Boots]) * 1.2f, walks = wish.sqrMagnitude > .1f; Vector3? to = rope; if (tugT > 0) to = tug;
            if (to != null) { var d = to.Value - pos; d.y = 0; float l = d.magnitude; if (l > .4f) pull = d / l * (tugT > 0 ? 3.2f : 1.9f); sink = Mathf.MoveTowards(sink, .25f, dt * .55f); wish *= .1f; } else { sink += dt * soft * (fast ? .60f : walks ? .045f : .10f); wish = Vector3.ClampMagnitude(wish, Mathf.Lerp(1.0f, .45f, sink / 1.4f)); }
            if (Random.value < dt * 3 && walks) { G.views.Puff(pos, .3f, 1, .05f); G.sfx.Play("dig", .25f); } if (sink < 1.62f) return wish; G.AskHurt(); G.sfx.Play("pour", 1); rope = null; Go(() => { sink = soft = 0; pos = new Vector3(World.TentX, 0, World.TentZ); pos.y = Floor(pos.x, pos.z, 99); vel = Vector3.zero; vy = 0; yaw = World.TentYaw; pitch = 4; G.hud.Pop(L.T("You wake up in your tent. The quicksand kept what you carried", "Ξυπνάς στη σκηνή σου. Η κινούμενη άμμος κράτησε ό,τι κουβαλούσες"), 2); }); return wish;
        }
        /// <summary>Hold E with something solid in sight: the rope takes hold and pulls.</summary>
        void Roped(float dt)
        {
            if (!Pad.Get(KeyCode.E)) { rope = null; return; } if (rope == null && Pad.Hit(KeyCode.E)) { rope = Anchor(); if (rope == null) G.hud.Pop(L.T("Nothing solid there. Look at a rock, a machine or a car within 18 m", "Τίποτα στερεό εκεί. Κοίτα βράχο, μηχανή ή όχημα ως 18 μ."), 2); else G.sfx.Play("clang", .5f); } if (rope != null) G.views.Rope(0, cam.transform.position + cam.transform.rotation * new Vector3(-.3f, -.55f, .8f), rope.Value);
        }
        public Vector3? Anchor()
        {
            var o = cam.transform.position; var d = cam.transform.forward; foreach (var c in W.cars) { var v = new Vector3(c.x, c.y + .9f, c.z) - o; if (v.magnitude < 18 && Vector3.Angle(v, d) < 14) return new Vector3(c.x, c.y + .9f, c.z); } var far = new Near(); float bx = 1e9f; for (float t = 1; t < 18; t += .2f) foreach (float side in new[] { 0f, -.05f, .05f }) { var p = o + (d + cam.transform.right * side) * t; if (W.At(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z)) is Building b && p.y < b.y + Views.Solid[(int)b.kind]) return p; if (Mathf.Abs(t - bx) > .01f) far.At(W, p.x, p.z); if (far.Hit(p.x, p.z, p.y - .3f, p.y + .3f, true)) return p; } return null;
        }
        public void Tug(Vector3 from) { tug = from; tugT = .45f; }
        /// <summary>A blast close by.</summary>
        public void Throw(Vector3 from, float k) { var d = pos - from; d.y = 0; vel = d.normalized * 11 * k; vy = 5.5f * k; grounded = false; kick.v += new Vector3(-60, 20, 0) * k; }
        int Danger() { foreach (var q in W.beasts) if ((q.kind == BeastKind.Bandit || q.kind == BeastKind.Scorpion) && (new Vector2(q.x - aimEnd.x, q.z - aimEnd.z)).sqrMagnitude < 25) return 1; if (W.Quick(aimEnd.x, aimEnd.z) > 0) return 1; foreach (var q in W.worms) if (q.wild && (new Vector2(q.x - aimEnd.x, q.z - aimEnd.z)).sqrMagnitude < 100) return 1; return 0; }
        void AimLife(Vector3 o, Vector3 d)
        {
            warnT -= Time.deltaTime; if (ghost != null || car != null || removing) return; float bd = 5.4f; foreach (var b in W.beasts) { if (b.kind != BeastKind.Camel && b.kind != BeastKind.Fox && b.kind != BeastKind.Pup && (b.kind != BeastKind.Lost || b.st > 0)) continue; var v = new Vector3(b.x, W.f.Height(b.x, b.z) + (b.kind == BeastKind.Fox || b.kind == BeastKind.Pup ? .35f : 1.3f), b.z) - o; if (v.magnitude < bd && Vector3.Angle(v, d) < 28) { bd = v.magnitude; lookBeast = b.id; } }
            for (int i = 0; i < 3; i++) if (W.MisFree(i)) { var v = new Vector3(W.misAx[i], W.misAy[i] + .1f, W.misAz[i]) - o; if (v.magnitude < 4.4f && Vector3.Angle(v, d) < 20) lookMis = i; } foreach (var p in W.players.Values) if (p.id != G.myId && p.veh == 0 && W.Quick(p.x, p.z) > 0) { var v = new Vector3(p.x, p.y + 1.2f, p.z) - o; if (v.magnitude < 11 && Vector3.Angle(v, d) < 16) lookMate = p.id; } if (W.SecretFree) { var v = new Vector3(W.trX, W.trY + .7f, W.trZ) - o; if (v.magnitude < 4.6f && Vector3.Angle(v, d) < 34) { lookSecret = true; lookBeast = 0; } } if (lookBeast != 0 || lookMis >= 0 || lookMate != 0 || lookSecret) { look = null; canDig = false; lookCar = lookWorm = 0; }
        }
        const bool lookTrainPush = true; float Land(float x, float z) => Down ? W.CaveAt(x, z).Floor(x, z) : W.f.Height(x, z);
        /// <summary>Black for a moment while you climb, and the shaking after an egg is taken.</summary>
        float ahead = 1, lit = 9; readonly Near litNear = new Near();
        /// <summary>Eyes get used to a thing lit close by: the lamp seems weaker on it, and strong again when it looks far.</summary>
        float Ahead(float dt)
        {
            if (lamp.enabled && Time.frameCount % 5 == 0) { lit = 9; Vector3 o = cam.transform.position, f = cam.transform.forward; litNear.At(W, o.x + f.x * 3, o.z + f.z * 3); for (float d = .5f; d < 9; d += .5f) { var p = o + f * d; bool hit = !Down && (p.y < W.f.Height(p.x, p.z) || litNear.Hit(p.x, p.z, p.y - .1f, p.y + .1f)); if (!hit) foreach (var q in W.players.Values) if (q != G.Me && new Vector2(q.x - p.x, q.z - p.z).sqrMagnitude < .2f && p.y > q.y && p.y < q.y + 1.9f) hit = true; if (hit) { lit = d; break; } } }
            return ahead = Mathf.MoveTowards(ahead, Mathf.Lerp(.26f, 1, Mathf.Sqrt(Mathf.Clamp01(lit / 9))), dt * 2.5f);
        }
        void Dim(float dt, Player me)
        {
            fade = Mathf.MoveTowards(fade, fadeTo, dt * 3.2f); if (fadeTo > 0 && fade >= 1) { var a = atDark; atDark = null; fadeTo = 0; a?.Invoke(); }
            if (quake <= 0) return; quake -= dt; if (!Down) { quake = 0; if (IsGold(quakeEgg)) { G.hud.Pop(L.T("Out, with the gold!", "Έξω, μαζί με τον χρυσό!"), 1); return; } Goals.Add("egg"); G.hud.Pop(L.T("Out! Now put the egg in a free worm dock", "Έξω! Βάλε τώρα το αυγό σε ελεύθερη αποβάθρα σκουληκιού"), 1); return; }
            if (Random.value < dt * 9) G.views.Crumble(pos); if (Random.value < dt * .5f) G.sfx.Play("rumble", .7f); if (!IsGold(quakeEgg) && Random.value < dt * .22f) G.sfx.Play("roar", .55f); if (quake > 0) return; int egg = quakeEgg; if (!IsGold(egg)) G.sfx.Play("roar", 1); Go(() => { G.AskLoseEgg(egg); var c = W.CaveAt(pos.x, pos.z); ClimbOut(c); G.hud.Pop(IsGold(egg) ? L.T("Too slow: the mask fell back into the tomb. You can try again", "Άργησες: η μάσκα έπεσε πίσω στον τάφο. Μπορείς να ξαναδοκιμάσεις") : L.T("Too slow: the mother worm took her egg back", "Άργησες: η μάνα πήρε πίσω το αυγό της"), 2); });
        }
        bool IsGold(int i) => i >= 0 && i < W.finds.Count && W.finds[i].kind == FindKind.Gold;
        static Texture2D beam; /// <summary>A soft round beam: bright in the middle, no hard edge.</summary>
        static Texture2D Beam() { if (beam) return beam; beam = new Texture2D(128, 128, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++) { float a = x / 63.5f - 1, b = y / 63.5f - 1, r = Mathf.Clamp01(Mathf.Sqrt(a * a + b * b) * 1.04f), v = Mathf.Pow(1 - r * r, 1.6f) * (.55f + .45f * Mathf.Exp(-r * r * 9)); if (x == 0 || y == 0 || x == 127 || y == 127) v = 0; beam.SetPixel(x, y, new Color(v, v, v, v)); } beam.Apply(); return beam; }
        void Go(System.Action a) { if (fadeTo > 0) return; Cancel(); fadeTo = 1; atDark = a; }
        public void Enter(Cave c) { Gesture(FpClimb); EnterNow(c); } void EnterNow(Cave c) => Go(() => { Goals.Add("cave"); float to = c.rooms.Count > 1 ? Mathf.Atan2(c.rooms[1].x - c.rooms[0].x, c.rooms[1].z - c.rooms[0].z) * Mathf.Rad2Deg : c.yaw; pos = new Vector3(c.SX, 0, c.SZ) + Quaternion.Euler(0, to, 0) * new Vector3(0, 0, 1.0f); pos.y = c.Floor(pos.x, pos.z); yaw = to; pitch = 4; vel = Vector3.zero; vy = 0; G.sfx.Play("step", 1); });
        void ClimbOut(Cave c) { float turn = c.yaw + (c.pyr ? 180 : 0); for (int i = 0; i < 12; i++) { var p = new Vector3(c.x, 0, c.z) + Quaternion.Euler(0, turn + (i + 1) / 2 * ((i & 1) == 0 ? 30 : -30), 0) * new Vector3(0, 0, 2.7f); float y = W.f.Height(p.x, p.z); if (Blocked(p.x, p.z, y) && i < 11) continue; pos = new Vector3(p.x, y + .1f, p.z); yaw = turn + (i + 1) / 2 * ((i & 1) == 0 ? 30 : -30); pitch = 0; break; } vel = Vector3.zero; vy = 0; }
        public void Leave(Cave c) { Gesture(FpClimb); Go(() => ClimbOut(c)); } public bool InPyr => Down && W.CaveAt(pos.x, pos.z)?.pyr == true; public bool InShip => Down && W.CaveAt(pos.x, pos.z)?.hull == true;
        /// <summary>An egg was taken in this cave.</summary>
        public void Shake(int egg) { if (!Down) return; quake = IsGold(egg) ? 32 : 40; quakeEgg = egg; if (IsGold(egg)) { G.sfx.Play("rumble", 1); G.sfx.Play("thunder", .6f); G.hud.Pop(L.T("The tomb is falling in! 32 seconds to the rope, and mind the traps", "Ο τάφος γκρεμίζεται! 32 δευτερόλεπτα ως το σχοινί, και πρόσεχε τις παγίδες"), 2); return; } G.sfx.Play("roar", 1); G.sfx.Play("rumble", 1); G.hud.Pop(L.T("The mother worm is coming! 40 seconds to the ladder", "Έρχεται η μάνα! 40 δευτερόλεπτα ως τη σκάλα"), 2); }
        static bool Key(KeyCode k) => Pad.Get(k);

        /// <summary>At the wheel of a car or on the back of a worm: seen from behind.</summary>
        void Mounted(Player me, float dt, bool control)
        {
            look = null; lookFind = -1; lookCar = lookWorm = 0; canDig = false; if (tool) tool.gameObject.SetActive(false); Cancel(); if (control) { var ms = Pad.Look(dt); yaw += ms.x; pitch = Mathf.Clamp(pitch - ms.y, -25, 70); } float back, up; Vector3 at; vel = Vector3.zero; vy = 0;
            if (me.veh < 0)
            {
                var t = W.tracks.Find(q => q.id == -me.veh); var tr = G.views.TrainAt(-me.veh); if (t == null || !tr) { me.veh = 0; return; } if (!camSet) { yaw = tr.eulerAngles.y + (t.dir < 0 ? 180 : 0); pitch = 24; } at = tr.position + tr.forward * -3f; back = 9.5f; up = 2.9f; pos = tr.position + tr.forward * -3f + Vector3.up; if (control && Pad.Hit(KeyCode.H)) G.sfx.Play("horn", .8f); if (control && Pad.Hit(KeyCode.E)) OffTrain();
            }
            else if (me.veh != 0)
            {
                var c = W.CarOf(me.veh); if (c == null) { me.veh = 0; return; } if (c.kind == VKind.Airship) { Fly(me, c, dt, control); return; } int k = (int)c.kind; if (!camSet) { cYaw = c.yaw; yaw = c.yaw; pitch = 14; } if (control && Pad.Hit(KeyCode.V)) { Inside = !Inside; PlayerPrefs.SetInt("cab", Inside ? 1 : 0); pitch = Inside ? 6 : 14; yaw = c.yaw; }
                if (c.driver != G.myId)
                {
                    // on the second seat: somebody else drives
                    var tr = G.views.CarAt(c.id); if (!tr) return; float ty = tr.eulerAngles.y; yaw += Mathf.DeltaAngle(cYaw, ty); cYaw = ty; if (control && Pad.Hit(KeyCode.E)) { G.AskBoard(0); GetOut(c.x, c.z, cYaw + 180, Rules.VRadius[k]); return; } at = tr.position; if (Inside) { pos = at; me.x = pos.x; me.y = pos.y; me.z = pos.z; me.yaw = yaw; me.pitch = pitch; camSet = true; camAt = at; var s2 = SeatEye(k); var te = tr.eulerAngles; Head(tr.TransformPoint(new Vector3(-s2.x, s2.y, s2.z)), Mathf.DeltaAngle(0, te.x), ty, Mathf.DeltaAngle(0, te.z), dt); return; }
                    back = k == 0 ? 5.6f : 8.4f; up = k == 0 ? 1.7f : 2.6f; pos = at; goto cam;
                }
                float gas = control ? Mathf.Clamp((Key(KeyCode.W) ? 1 : 0) - (Key(KeyCode.S) ? 1 : 0) + Pad.Gas, -1, 1) : TestGas, st = control ? Mathf.Clamp((Key(KeyCode.D) ? 1 : 0) - (Key(KeyCode.A) ? 1 : 0) + Pad.Move.x, -1, 1) : TestSteer; bool blade = control ? Pad.M(0) : TestBlade; c.blade = blade && (k == 1 || k == 5); var rig = G.garage.Drive(c, gas, st, control ? Key(KeyCode.Space) : TestBrake, dt); if (G.IsHost) W.MoveCar(me, c.x, c.y, c.z, c.yaw, c.pitch, c.roll, c.speed, c.steer, blade);
                { float ny = Inside ? rig.Yaw : Mathf.LerpAngle(cYaw, rig.Yaw, 1 - Mathf.Exp(-dt * 8)); yaw += Mathf.DeltaAngle(cYaw, ny); cYaw = ny; } if (control && Pad.Hit(KeyCode.H)) G.sfx.Play("horn", .7f); at = Garage.U(rig.Ahead); if (k == 5 && control && Pad.Hit(KeyCode.R)) { G.AskAlone(c.id); GetOut(c.x, c.z, cYaw, Rules.VRadius[k]); return; }
                if (Inside) { var q = Quaternion.Euler(rig.Pitch, rig.Yaw, rig.Roll); pos = at; me.x = pos.x; me.y = pos.y; me.z = pos.z; me.yaw = yaw; me.pitch = pitch; Head(at + q * SeatEye(k), rig.Pitch, rig.Yaw, rig.Roll, dt); camSet = true; camAt = at; if (control && Pad.Hit(KeyCode.E)) { G.AskBoard(0); GetOut(c.x, c.z, cYaw, Rules.VRadius[k]); } return; }
                back = k == 0 ? 5.6f : k == 2 || k == 5 ? 8.4f : 7.8f; up = k == 0 ? 1.7f : 2.5f; pos = at; if (control && Pad.Hit(KeyCode.E)) { G.AskBoard(0); GetOut(c.x, c.z, cYaw, Rules.VRadius[k]); }
            }
            else
            {
                var o = W.worms.Find(q => q.id == me.ride); if (o == null) { me.ride = 0; return; } if (!camSet) { pitch = 16; yaw = o.yaw * Mathf.Rad2Deg; } at = new Vector3(o.x, Mathf.Max(o.y, W.f.Height(o.x, o.z)) + 1.3f * o.Size, o.z); back = 11f * o.Size; up = 2.9f * o.Size; pos = at; me.anim = (byte)((control ? Pad.M(0) : TestBlade) ? 1 : 0); if (control && Pad.Hit(KeyCode.E)) { G.AskRide(0); GetOut(o.x, o.z, o.yaw * Mathf.Rad2Deg, 2.5f * o.Size); }
            }
            cam: me.x = pos.x; me.y = pos.y; me.z = pos.z; me.yaw = yaw; me.pitch = pitch; { float cy = camAt.y; camAt = camSet ? Vector3.Lerp(camAt, at, 1 - Mathf.Exp(-dt * 14)) : at; if (camSet && me.veh != 0) camAt.y = Mathf.Clamp(Mathf.Lerp(cy, at.y, 1 - Mathf.Exp(-dt * 6)), at.y - .7f, at.y + .7f); } camSet = true;   // bumps stay with the car, not with the eye
            var d = Quaternion.Euler(pitch, yaw, 0) * Vector3.forward; var e = camAt + Vector3.up * up; float len = back; for (float t = 1; t <= back; t += .5f) { var p = e - d * t; if (p.y < W.f.Height(p.x, p.z) + .5f || CamHit(p)) { len = Mathf.Max(1, t - .5f); break; } } var cp = e - d * len; cp.y = Mathf.Max(cp.y, W.f.Height(cp.x, cp.z) + .45f); cam.transform.SetPositionAndRotation(cp, Quaternion.Euler(pitch, yaw, 0));
        }
        float airV, airY, airTurn; public float TestLift;
        float headP, headR, headY, headT = -9;
        /// <summary>The eye in a car: a head keeps itself level. It leans little, follows the nose slowly and swallows the small bumps.</summary>
        void Head(Vector3 eye, float p, float y, float r, float dt)
        {
            if (Time.time - headT > .3f) { headP = p * .7f; headR = r * .3f; headY = eye.y; } headT = Time.time; headP = Mathf.Lerp(headP, Mathf.Clamp(p * .7f, -32, 32), 1 - Mathf.Exp(-dt * 4)); headR = Mathf.Lerp(headR, Mathf.Clamp(r * .3f, -9, 9), 1 - Mathf.Exp(-dt * 3.5f)); headY = Mathf.Clamp(Mathf.Lerp(headY, eye.y, 1 - Mathf.Exp(-dt * 14)), eye.y - .07f, eye.y + .07f); eye.y = headY;
            cam.transform.SetPositionAndRotation(eye, Quaternion.Euler(headP, y, headR) * Quaternion.Euler(pitch, Mathf.DeltaAngle(y, yaw), 0));
        }
        /// <summary>At the wheel of the airship, or beside the pilot.</summary>
        void Fly(Player me, Vehicle c, float dt, bool control)
        {
            if (!camSet) { yaw = cYaw = c.yaw; pitch = 22; airV = c.speed; airY = airTurn = 0; } if (control && Pad.Hit(KeyCode.V)) { Inside = !Inside; pitch = Inside ? 14 : 22; yaw = c.yaw; } bool mine = c.driver == G.myId; if (mine)
            {
                float gas = control ? Mathf.Clamp((Key(KeyCode.W) ? 1 : 0) - (Key(KeyCode.S) ? 1 : 0) + Pad.Gas, -1, 1) : TestGas, st = control ? Mathf.Clamp((Key(KeyCode.D) ? 1 : 0) - (Key(KeyCode.A) ? 1 : 0) + Pad.Move.x, -1, 1) : TestSteer, up = control ? (Key(KeyCode.Space) ? 1 : 0) - (Key(KeyCode.LeftShift) || Key(KeyCode.LeftControl) ? 1 : 0) : TestLift; bool suck = control ? Pad.M(0) : TestBlade; if (W.storm > 0) gas *= .5f;
                airV = Mathf.MoveTowards(airV, gas * (gas < 0 ? 4 : Rules.VSpeed[(int)VKind.Airship]), dt * 3); airTurn = Mathf.MoveTowards(airTurn, st * 30, dt * 38); airY = Mathf.MoveTowards(airY, up * 5, dt * 5); float yw = c.yaw + airTurn * dt; var f = Quaternion.Euler(0, yw, 0) * Vector3.forward; float x = Mathf.Clamp(c.x + f.x * airV * dt, -152, 152), z = Mathf.Clamp(c.z + f.z * airV * dt, -152, 152); if (Env.Storm > .3f) { x += Rules.WindX * Env.Storm * dt * 2.5f; z += Rules.WindZ * Env.Storm * dt * 2.5f; x = Mathf.Clamp(x, -152, 152); z = Mathf.Clamp(z, -152, 152); }
                float g = W.f.Height(x, z); foreach (var b in W.list) if (b.kind == BKind.Turbine || b.kind == BKind.WormDock) if (Mathf.Abs(b.CX - x) < 6 && Mathf.Abs(b.CZ - z) < 6) g = Mathf.Max(g, b.y + 5); float y = Mathf.Clamp(c.y + airY * dt, g + 7, g + 60); if (y > c.y + 6 * dt + .001f && c.y < g + 7) y = Mathf.Min(y, c.y + 6 * dt); c.x = x; c.y = y; c.z = z; c.yaw = yw; c.speed = airV; c.blade = suck; c.phys = true; if (G.IsHost) W.MoveCar(me, x, y, z, yw, 0, 0, airV, 0, suck);
            }
            yaw += Mathf.DeltaAngle(cYaw, c.yaw); cYaw = c.yaw; if (control && Pad.Hit(KeyCode.H)) G.sfx.Play("horn", .8f); var tr = G.views.AirAt(c.id); var at = tr ? tr.position : new Vector3(c.x, c.y, c.z); pos = at; me.x = c.x; me.y = c.y; me.z = c.z; me.yaw = yaw; me.pitch = pitch; camSet = true; camAt = at;
            if (control && Pad.Hit(KeyCode.E)) { G.AskBoard(0); if (tr) at = tr.TransformPoint(Views.LadderAt); GetOut(at.x, at.z, yaw, -1); return; } if (Inside && tr) { cam.transform.SetPositionAndRotation(tr.TransformPoint(mine ? Views.AirEye : new Vector3(.75f, 2.2f, 1.2f)), tr.rotation * Quaternion.Euler(pitch, Mathf.DeltaAngle(c.yaw, yaw), 0)); return; }
            var d = Quaternion.Euler(pitch, yaw, 0) * Vector3.forward; var e = at + Vector3.up * 3; float len = 25; for (float t = 2; t <= 25; t += 1) { var p = e - d * t; if (p.y < W.f.Height(p.x, p.z) + .6f) { len = t - 1; break; } } cam.transform.SetPositionAndRotation(e - d * len, Quaternion.Euler(pitch, yaw, 0));
        }
        static Vector3 SeatEye(int k) => k == 0 ? new Vector3(-.3f, 1.52f, -.30f) : k == 2 || k == 5 ? new Vector3(-.42f, 2.04f, .74f) : new Vector3(0, 2.12f, -.42f);
        public void OffTrain() { var tr = G.views.TrainAt(-G.Me.veh); G.AskBoard(0); if (tr) { var p = tr.position + tr.right * 2f; GetOut(p.x, p.z, tr.eulerAngles.y + 90, .2f); } }
        public float TestGas, TestSteer, TestWalk; public bool TestBlade;
bool CamHit(Vector3 p) { near.At(W, p.x, p.z); return near.Hit(p.x, p.z, p.y - .15f, p.y + .15f, true); }
        bool CarBlocked(float x, float z, float y) { if (Mathf.Abs(x) > 151 || Mathf.Abs(z) > 151 || !G.garage.Clear(x, z, 1.2f)) return true; for (int i = 0; i < 8; i++) { float a = x + Ring[i].x * 5.5f, b = z + Ring[i].y * 5.5f; near.At(W, a, b); if (Near.Rim(W, a, b, y + .5f) || near.Hit(a, b, y + .5f, y + 1.8f, true) || W.At(Mathf.FloorToInt(a), Mathf.FloorToInt(b)) != null) return true; } return false; }
        void GetOut(float x, float z, float y, float r) { float a = (y - 90) * Mathf.Deg2Rad; for (int i = 0; i < 8; i++) { float nx = x + Mathf.Sin(a + i * .785f) * (r + 1), nz = z + Mathf.Cos(a + i * .785f) * (r + 1); if (Blocked(nx, nz, W.f.Height(nx, nz))) continue; x = nx; z = nz; break; } pos = new Vector3(x, W.f.Height(x, z), z); camSet = false; }

        void Aim()
        {
            var o = cam.transform.position; var d = cam.transform.forward; look = null; lookFind = -1; lookCar = lookWorm = lookTrain = 0; lookCave = null; lookOut = false; canDig = false; lookBeast = lookMate = 0; lookMis = -1; lookSecret = false; float best = 1e9f; if (Down) { AimBelow(o, d); return; }
            for (float t = .3f; t < 16; t += t < 5 ? .07f : .2f)
            {
                var p = o + d * t; int cx = Mathf.FloorToInt(p.x), cz = Mathf.FloorToInt(p.z); var b = W.At(cx, cz);
                if (b != null && p.y < b.y + Mathf.Max(b.kind == BKind.Station ? 1.4f : .5f, Views.Solid[(int)b.kind]) && p.y > b.y - .3f) { look = b; best = t; break; }
                if (p.y < W.f.Height(p.x, p.z)) { best = t; digAt = p; canDig = t < 4.4f; break; }
            }
            aimEnd = o + d * Mathf.Min(best, 16); if (best > 5.5f) { if (ghost == null && !removing) look = null; }
            float bd = 5.2f; foreach (var c in W.cars) { if (c.kind == VKind.Airship) { var h = G.views.AirAt(c.id); if (!h) continue; var lp = h.TransformPoint(Views.LadderAt) - o; float hd = new Vector2(lp.x, lp.z).magnitude; if (hd < 2.6f && (hd < .7f || Vector3.Angle(new Vector3(lp.x, 0, lp.z), new Vector3(d.x, 0, d.z)) < 50)) { bd = 1; lookCar = c.id; look = null; canDig = false; } continue; } var v = new Vector3(c.x, c.y + .9f, c.z) - o; if (v.magnitude < (c.kind == VKind.Titan ? 9.5f : c.kind == VKind.Truck ? 6 : bd) && Vector3.Angle(v, d) < 32) { bd = v.magnitude; lookCar = c.id; look = null; canDig = false; } }
            if (lookCar == 0 && !removing && ghost == null) { var pp = pos; int tr = G.views.TrainNear(ref pp, false); if (tr != 0) { var tt = G.views.TrainAt(tr); if (Vector3.Angle(new Vector3(tt.position.x - o.x, 0, tt.position.z - o.z) - tt.forward * 3, new Vector3(d.x, 0, d.z)) < 60 && (look == null || look.kind == BKind.Station)) { lookTrain = tr; canDig = false; } } }
            foreach (var c in W.caves) { var v = new Vector3(c.x, c.y + .8f, c.z) - o; if (v.magnitude < 4.6f && Vector3.Angle(new Vector3(v.x, 0, v.z), new Vector3(d.x, 0, d.z)) < 40 && W.f.Height(c.x, c.z) < c.y + 1.6f) { lookCave = c; if (W.Open(c)) canDig = false; } }
            AimLife(o, d); if (lookCar == 0 && look == null) foreach (var q in W.worms) if (!q.wild && q.rider == 0 && q.st != WormState.Coming && q.st != WormState.Unloading) { float g = W.f.Height(q.x, q.z); var v = new Vector3(q.x, g + .5f, q.z) - o; if (v.magnitude < 11 && Vector3.Angle(new Vector3(v.x, 0, v.z), new Vector3(d.x, 0, d.z)) < 40) { lookWorm = q.id; break; } }
            for (int i = 0; i < W.finds.Count; i++) { var q = W.finds[i]; if (q.taken || !W.Exposed(q)) continue; var v = new Vector3(q.x, q.y + .1f, q.z) - o; if (v.magnitude < 3.8f && Vector3.Angle(v, d) < 14) { lookFind = i; break; } }
        }
        void AimBelow(Vector3 o, Vector3 d)
        {
            aimEnd = o + d * 3; float bd = 4.2f; for (int i = 0; i < W.finds.Count; i++) { var q = W.finds[i]; if (q.taken || !World.Below(q.y)) continue; var v = new Vector3(q.x, q.y + .3f, q.z) - o; if (v.magnitude < bd && Vector3.Angle(v, d) < 24) { bd = v.magnitude; lookFind = i; } }
            var c = W.CaveAt(pos.x, pos.z); if (lookFind < 0 && new Vector2(c.SX - pos.x, c.SZ - pos.z).magnitude < 2.6f) lookOut = true; AimBoat(c, o, d);
        }
        Vector3 aimEnd; public Vector3 Eyes => aimEnd;

        void Act(float dt)
        {
            coolT -= dt; G.Me.anim = 0; bool lmb = Pad.M(0); if (soft > .05f) { Roped(dt); if (rope != null) return; } if (Pad.Hit(KeyCode.J)) G.AskAnswer(); if (Pad.MHit(2)) G.AskSign(32 + Danger(), aimEnd); if (lookMate != 0 && Pad.Get(KeyCode.E)) { pullT -= dt; if (pullT < 0) { pullT = .2f; G.AskPull(lookMate); } return; }
            if (Pad.MHit(1) || Pad.Hit(KeyCode.Q)) { Cancel(); return; }
            if (Down) { if (Pad.Hit(KeyCode.E)) { if (lookFind >= 0) G.AskTake(lookFind); else if (lookCar != 0) { G.AskBoard(lookCar); G.sfx.Play("splash", .4f); } else if (lookPull) { G.AskPullBoat(); G.sfx.Play("splash", .5f); } else if (lookOut) Leave(W.CaveAt(pos.x, pos.z)); } return; }
            if (Pad.Hit(KeyCode.X)) { bool r = !removing; Cancel(); removing = r; }
            if (look != null && ghost == null && car == null)
            {
                if (Pad.Hit(KeyCode.U) || removing && Pad.Hit(KeyCode.E)) { if (World.LevelCost(look) > 0) { G.AskImprove(look.id); Gesture(FpRepair); } return; }
                if (Pad.Hit(KeyCode.C) || removing && Pad.Hit(KeyCode.R)) { PickUp(look); return; }
            }
            if (Pad.Hit(KeyCode.R)) Turn(Key(KeyCode.LeftShift) ? 3 : 1); Pad.Placing = ghost != null || car != null || removing; float wh = Input.mouseScrollDelta.y; if (ghost != null && wh != 0) Turn(wh > 0 ? 1 : 3);
            if (ghost != null) { Ghost(); return; } if (car != null) { CarGhost(); return; }
            if (removing) { removeHold = (look != null || lookCar != 0) && lmb ? removeHold + dt : 0; if (removeHold > .45f) { removeHold = 0; if (lookCar != 0) G.AskSellCar(lookCar); else G.AskRemove(look.id); } return; }
            if (Pad.Hit(KeyCode.H)) Hose(); if (Pad.Hit(KeyCode.N)) { var q = look != null && look.kind == BKind.WormDock ? W.worms.Find(v => v.dock == look.id && !v.wild) : W.worms.Find(v => v.id == lookWorm); if (q != null) G.hud.NameWorm(q); }
            if (Pad.Hit(KeyCode.E) && lookMap) { G.hud.Open("map"); G.sfx.Play("click", .5f); return; } if (Pad.Hit(KeyCode.E) && lookWard) { G.hud.Open("look"); G.hud.lookHere = true; G.sfx.Play("click", .5f); return; } if (Pad.Hit(KeyCode.E) && lookDoor && look == null && lookFind < 0 && lookCar == 0 && lookWorm == 0) { G.AskCurtain(!W.curtain); return; } if (Pad.Hit(KeyCode.E) && lookTable) { G.hud.Open("table"); G.sfx.Play("click", .5f); return; } if (Pad.Hit(KeyCode.E) && lookNest) { if (W.eggs > 0 && W.PupOf(G.Me) == null) G.AskWarm(); return; }
            if (Pad.Hit(KeyCode.E) && lookCamp) { if (W.CampFree) { G.AskCamp(); Gesture(FpPress); } else G.hud.Deny(29); return; }
            if (Pad.Hit(KeyCode.E) && (lookBed || lookChest || lookFolk)) { if (lookBed) G.AskSleep(!G.Me.sleep); else if (lookFolk) G.AskTalk(); else if (G.Me.sand > 0) G.AskStow(); return; }
            if (Pad.Hit(KeyCode.E) && look != null && look.kind == BKind.Tunnel && !look.broken && look.silt <= .05f && W.Through(look.id) is Building far) { var from = look; Go(() => { float a = far.rot * 90; pos = new Vector3(far.CX, 0, far.CZ); for (int i = 0; i < 8; i++) { var p = new Vector3(far.CX, 0, far.CZ) + Quaternion.Euler(0, a + (i + 1) / 2 * ((i & 1) == 0 ? 45 : -45), 0) * new Vector3(.95f, 0, 2.3f); float h = W.f.Height(p.x, p.z); if (Blocked(p.x, p.z, h) && i < 7) continue; pos = new Vector3(p.x, h + .1f, p.z); yaw = a + (i + 1) / 2 * ((i & 1) == 0 ? 45 : -45); break; } pitch = 0; vel = Vector3.zero; vy = 0; }); G.sfx.Play("step", 1); return; }
            if (Pad.Hit(KeyCode.E)) { Gesture(look != null && look.broken || look != null && look.silt > .05f ? FpRepair : FpPress); if (lookSecret) G.AskSecret(); else if (lookMis >= 0) G.AskMis(lookMis); else if (lookFind >= 0) G.AskTake(lookFind); else if (lookBeast != 0) G.AskBeast(lookBeast); else if (lookCar != 0) { var lc = W.CarOf(lookCar); if (lc != null && lc.kind != VKind.Titan && (lc.driver == 0 || lc.mate == 0 && lc.kind != VKind.Dozer)) G.AskBoard(lookCar); } else if (lookTrain != 0) G.AskBoard(-lookTrain); else if (look != null && look.broken) G.AskRepair(look.id); else if (look != null && (look.silt > .05f || W.Dirt(look) > .55f && !G.Works(look))) G.AskClean(look.id); else if (look == null && lookCave != null) { if (W.Open(lookCave)) Enter(lookCave); else if (!W.Known(lookCave)) G.hud.Pop(L.T("The tomb is sealed. Find the four pieces of its map", "Ο τάφος είναι σφραγισμένος. Βρες τα τέσσερα κομμάτια του χάρτη"), 2); else G.hud.Pop(L.T("Sand still covers the way in: dig it free", "Η άμμος κλείνει ακόμα την είσοδο: σκάψε την"), 2); } else if (look == null && lookWorm != 0) G.AskRide(lookWorm); else if (look != null) G.Use(look); }
            if (lmb) foreach (var q in W.worms) if (q.wild && q.st == WormState.Raid && (new Vector2(q.x - pos.x, q.z - pos.z)).magnitude < 8) { G.Me.anim = 1; if (coolT <= 0) { coolT = .45f; swing = 1; G.AskDig(pos.x, pos.z); G.sfx.Play("thump", 1); } return; }
            if (lmb) foreach (var q in W.beasts) if ((q.kind == BeastKind.Scorpion || q.kind == BeastKind.Bandit && q.st != 3) && new Vector2(q.x - pos.x, q.z - pos.z).magnitude < 3.3f) { G.Me.anim = 1; if (coolT <= 0) { coolT = .45f; swing = 1; G.AskDig(pos.x, pos.z); } return; }
            if (lmb && canDig && lookFind < 0)
            {
                G.Me.anim = 1; if (coolT <= 0) { coolT = Rules.ToolTime[W.Tool]; if (G.Me.sand >= W.PackOf(G.Me) && G.Me.hose == 0) { G.hud.Full(); coolT = .5f; } else { swing = 1; G.AskDig(digAt.x, digAt.z); if (W.Tool >= 3) { G.sfx.Vacuum(); G.views.Puff(digAt, .1f + .08f * W.Tool, 2, .5f); } else bite = true; } }
            }
        }

        /// <summary>H: the hose of the vacuum on what he looks at, or off again.</summary>
        void Hose()
        {
            int id = 0; if (look != null && World.Hooks(look.kind)) id = look.id; else if (lookCar != 0 && W.cars.Exists(q => q.id == lookCar && q.kind == VKind.Truck)) id = -lookCar; if (id == 0 && G.Me.hose == 0) { G.hud.Pop(W.HasHose ? L.T("Look at a trade pad, silo, pipe end or truck, then press H", "Κοίτα πίστα εμπορίου, σιλό, έξοδο σωλήνα ή φορτηγό και πάτα H") : Hud.HoseWhy(W), 2); return; } G.AskHook(id == G.Me.hose ? 0 : id);
        }
        void CarGhost()
        {
            var p = aimEnd; if (!carGhost) carGhost = Model.Make(Views.CarModel(car.Value), null, Mats.Ghost(true)); carGhost.transform.SetPositionAndRotation(new Vector3(p.x, W.f.Height(p.x, p.z), p.z), Views.Lie(W.f, p.x, p.z, rot * 90 + yaw, 1.2f, 1)); if (Pad.MHit(0)) { if (car != VKind.Titan && car != VKind.Airship && CarBlocked(p.x, p.z, W.f.Height(p.x, p.z))) { G.hud.Deny(3); return; } G.AskBuyCar(car.Value, p.x, p.z, rot * 90 + yaw); Cancel(); }
        }
        void Ghost()
        {
            var k = ghost.Value; var d = Rules.Def(k); int w = (rot & 1) == 0 ? d.w : d.d, l = (rot & 1) == 0 ? d.d : d.w; var p = aimEnd; int x = Mathf.RoundToInt(p.x - w * .5f), z = Mathf.RoundToInt(p.z - l * .5f); if (w == 1 && l == 1) { x = Mathf.FloorToInt(p.x); z = Mathf.FloorToInt(p.z); } if (testTo != null) { x = testTo.Value.x; z = testTo.Value.y; }
            if (k == BKind.Belt) { Belts(x, z); return; }
            var tu = G.tutor; if (tu != null && tu.Snap(k, ref x, ref z)) { } err = W.Check(k, x, z, rot); if (moving != 0) { if (!W.byId.TryGetValue(moving, out var mb) || mb.kind != k) { Cancel(); return; } err = W.CheckMove(moving, x, z, rot); } var t = new Building { kind = k, x = x, z = z, rot = rot, y = W.f.Height(x + w * .5f, z + l * .5f) }; into = t.Def.output && !World.Split(k) && k != BKind.Station ? W.Leads(t) : null; holo.Machine(W, t, err == 0 ? 0 : 1); if (Pad.MHit(0) && !AutoTest.Running) { if (err != 0) G.hud.Deny(err); else if (moving != 0) { G.AskMove(moving, x, z, rot); Cancel(); } else G.AskBuild(k, x, z, rot); }
        }
        readonly Holo holo = new Holo(); bool flip, byHand; Vector2Int handAt; public Building into; public List<PlanCell> plan;
        /// <summary>Belts: press at the start, drag, let go. R swaps the corner while dragging. Lines start at a machine's exit and end in what they reach.</summary>
        void Belts(int x, int z)
        {
            if (Pad.MHit(0) && !AutoTest.Running) { dragFrom = new Vector2Int(x, z); flip = false; } var a = dragFrom ?? new Vector2Int(x, z); if (byHand && handAt != a) byHand = false; var here = W.At(a.x, a.y); int r = byHand || here != null && here.kind == BKind.Belt ? rot : W.Suggest(a.x, a.y, rot); if (!byHand && a.x == x && a.y == z) shown = r;
            plan = W.Join(a.x, a.y, x, z, r, flip, out into); holo.Line(W, plan, false); DragCount = 0; err = 0; foreach (var c in plan) { if (!c.old) DragCount++; if (c.err != 0 && err == 0) err = c.err; }
            if (dragFrom != null && !Pad.M(0) && !AutoTest.Running) { LayPlan(); dragFrom = null; byHand = false; }
        }
        int shown; public void LayPlan() { if (plan == null) return; foreach (var c in plan) { if (c.err != 0) { G.hud.Deny(c.err); break; } G.AskBuild(c.split ? BKind.Splitter : BKind.Belt, c.x, c.z, c.rot); if (!c.split) rot = c.rot; } holo.Clear(); }
        /// <summary>For the self-test: shows a line without a mouse.</summary>
        public void TestPlan(int ax, int az, int bx, int bz) { ghost = BKind.Belt; dragFrom = new Vector2Int(ax, az); testTo = new Vector2Int(bx, bz); } Vector2Int? testTo;
        void Turn(int by) { if (ghost == BKind.Belt) { if (dragFrom != null) { flip = !flip; return; } if (!byHand) { var p = aimEnd; handAt = new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z)); var o = W.At(handAt.x, handAt.y); rot = o != null && o.kind == BKind.Belt ? o.rot : shown; byHand = true; } } rot = (rot + by) & 3; }
        public int DragCount;

        static readonly Vector3[] HoldPos = { new Vector3(.150f, -.150f, .33f), new Vector3(.165f, -.165f, .34f), new Vector3(.200f, -.255f, .30f), new Vector3(.205f, -.225f, .40f), new Vector3(.205f, -.225f, .40f), new Vector3(.215f, -.238f, .39f) }; static readonly Vector3[] HoldRot = { new Vector3(-10, -32, 0), new Vector3(-6, -26, 6), new Vector3(3, -20, 0), new Vector3(-1, -8, 0), new Vector3(-1, -8, 0), new Vector3(-1, -8, 0) };
        bool bite; float raise = 1; int lookN = -1;
        Spring eye, kick, arm, wrist; float roll, bobK, suckK, varyA; Vector3 armVel;
        void Hold(float dt)
        {
            int n = W.Tool; if (toolN != n || lookN != G.myLook) { if (tool) Destroy(tool.gameObject); tool = Model.Make("tool" + n, cam.transform, null, false); tool.Dye("cloth", Looks.Suit[Looks.S(G.myLook)]); tool.Dye("wrap", Looks.Trim[Looks.T(G.myLook)]); if (toolN != n) { if (toolN >= 0) Gesture(FpInspect); raise = 1; } toolN = n; lookN = G.myLook; tool.transform.localScale = Vector3.one * (n >= 3 ? .82f : 1); } bool hide = ghost != null || car != null || removing || HandsOff; Hands(dt);
            raise = Mathf.MoveTowards(raise, hide ? 1 : 0, dt * 5); tool.gameObject.SetActive(raise < .99f && !G.hud.cinematic); swing = Mathf.Max(0, swing - dt / Mathf.Max(.12f, Rules.ToolTime[n] * .96f)); if (TestSwing > 0) swing = 1 - TestSwing;
            float u = swing > 0 ? 1 - swing : 0, sp = Mathf.Clamp01(vel.magnitude / 5), run = Mathf.Clamp01(vel.magnitude / 5 - 1); suckK = Mathf.MoveTowards(suckK, n >= 3 && swing > 0 ? 1 : 0, dt * 7); Swing.At(n, n >= 3 ? suckK * suckK * (3 - 2 * suckK) : u, out var p, out var r, out bool load); if (n < 3 && TestSwing <= 0) { p *= 1 + varyA * .10f; r.y += varyA * 4 * Mathf.Sin(u * Mathf.PI); } if (bite && u >= Swing.Bite) { bite = false; varyA = Random.Range(-1f, 1f); kick.v += new Vector3(9 + 5 * n, Random.Range(-3f, 3f), 0); arm.v += new Vector3(0, -.10f, .06f); G.sfx.Play(n == 0 ? "spoon" : "dig", .8f); G.views.Puff(digAt, .1f + .08f * n, 1 + n, .5f); G.views.Grains(digAt + Vector3.up * .03f, 26 + n * 22, 1.5f + n * .35f, (Vector3.up * 1.2f - cam.transform.forward * .35f).normalized, .05f + .05f * n); } else if (n < 3 && load && Random.value < dt * 26) G.views.Grains(tool.transform.TransformPoint(new Vector3(0, .02f, n == 2 ? .75f : .28f)), 2, .15f, Vector3.down, .03f + .02f * n);
            var ld = tool.P("load"); if (n < 3) ld.gameObject.SetActive(load); else { float f = G.Me.sand / (float)W.PackOf(G.Me); ld.gameObject.SetActive(f > .01f); ld.localScale = new Vector3(1, Mathf.Max(.02f, f), 1); if (swing > 0 && canDig) G.views.Suck(digAt, tool.transform.TransformPoint(new Vector3(0, .07f, .62f))); }
            // the tool has weight: it comes a little after the eyes and the legs, and settles
            float d1 = Mathf.Max(dt, 1e-3f), ty = Mathf.Clamp(Mathf.DeltaAngle(yaw, oldYaw) / d1 * .016f, -7, 7), tp = Mathf.Clamp((pitch - oldPitch) / d1 * -.016f, -7, 7); oldYaw = yaw; oldPitch = pitch; if (AutoTest.Running) ty = tp = 0; var w = wrist.To(new Vector3(-tp, ty, ty * .9f), dt, 2.7f, .62f);
            var lv = Quaternion.Euler(0, -yaw, 0) * vel; var ac = (lv - armVel) / d1; armVel = lv; var a = arm.To(new Vector3(Mathf.Clamp(-ac.x * .0009f - lv.x * .0022f, -.03f, .03f), Mathf.Clamp(-vy * .004f, -.03f, .03f), Mathf.Clamp(-ac.z * .0009f - lv.z * .0018f, -.03f, .03f)), dt, 2.5f, .6f); runK = Mathf.MoveTowards(runK, swing > 0 ? 0 : run, dt * 4); float rk = runK * runK * (3 - 2 * runK), still = 1 - sp;
            float e = raise * raise * (3 - 2 * raise), br = Time.time * 1.5f; tool.transform.localPosition = HoldPos[n] + p + a + new Vector3(Mathf.Sin(bob) * (.010f + .010f * rk) * sp - rk * .03f, -Mathf.Abs(Mathf.Cos(bob)) * (.011f + .012f * rk) * sp + Mathf.Sin(br) * .0028f * still - e * .32f - rk * .03f, -rk * .03f + Mathf.Cos(br * .5f) * .0015f * still);
            tool.transform.localRotation = Turned() * Quaternion.Euler(HoldRot[n] + r + w + new Vector3(e * 35 + rk * 9 + Mathf.Sin(br + .8f) * .5f * still + Mathf.Sin(bob * 2) * .8f * sp, -rk * 12 + Mathf.Sin(bob) * 1.4f * sp, Mathf.Sin(bob) * 1.6f * sp - rk * 5));
        }
        float oldYaw, oldPitch, runK;
    }
}
