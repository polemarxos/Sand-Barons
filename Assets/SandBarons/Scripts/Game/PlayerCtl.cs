using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>First person: walking, digging, building, using things.</summary>
    public class PlayerCtl : MonoBehaviour
    {
        public Camera cam; public Vector3 pos; public float yaw, pitch; float vy, bob, coolT, swing, footT; bool grounded; public Vector3 vel;
        public BKind? ghost; public int rot; public bool removing; float removeHold; Model gm; BKind gk; bool gOk; readonly List<Model> line = new List<Model>(); Vector2Int? dragFrom;
        Model tool; int toolN = -1; public Building look; public int lookFind = -1; public Vector3 digAt; public bool canDig; public int err; GameObject ring; public static float Sens = 1.8f; public float RemoveHold => removeHold; public float TestSwing; public GameObject ToolView => tool ? tool.gameObject : null;
        Game G => Game.I; World W => G.world;
        public void Spawn(int id) { pos = new Vector3(-3 + id * 1.6f, 0, 1.5f); pos.y = Floor(pos.x, pos.z, 99); yaw = 12; pitch = 6; vel = Vector3.zero; vy = 0; Cancel(); }
        public void Cancel() { ghost = null; removing = false; dragFrom = null; if (gm) Destroy(gm.gameObject); gm = null; foreach (var m in line) if (m) Destroy(m.gameObject); line.Clear(); }

        static bool Inside(Building b, float x, float z, float r) { float k = b.kind == BKind.Turbine || b.kind == BKind.Solar ? .5f : 0; return x > b.x + k - r && x < b.x + b.W - k + r && z > b.z + k - r && z < b.z + b.D - k + r; }
        /// <summary>The highest thing to stand on at a spot, not above "head".</summary>
        float Floor(float x, float z, float head)
        {
            float y = W.f.Height(x, z); for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { var b = W.At(Mathf.FloorToInt(x + i * .25f), Mathf.FloorToInt(z + j * .25f)); if (b != null && Inside(b, x, z, .25f)) { float t = b.y + Views.Solid[(int)b.kind]; if (t > y && t <= head) y = t; } } return y;
        }
        bool Blocked(float x, float z, float y)
        {
            if (Mathf.Abs(x) > 153 || Mathf.Abs(z) > 153) return true;
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { var b = W.At(Mathf.FloorToInt(x + i * .28f), Mathf.FloorToInt(z + j * .28f)); if (b != null && Inside(b, x, z, .28f) && b.y + Views.Solid[(int)b.kind] > y + .55f) return true; }
            float dx = x - 8.5f, dz = z - 15; if (dx * dx + dz * dz < 4.4f) return true; return false;
        }

        public void Tick(float dt, bool control)
        {
            if (!enabled) { return; }
            var me = G.Me; if (me == null) return; Vector3 wish = Vector3.zero;
            if (control)
            {
                yaw += Input.GetAxisRaw("Mouse X") * Sens; pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * Sens, -85, 85); float x = (Key(KeyCode.D) ? 1 : 0) - (Key(KeyCode.A) ? 1 : 0), z = (Key(KeyCode.W) ? 1 : 0) - (Key(KeyCode.S) ? 1 : 0); wish = Quaternion.Euler(0, yaw, 0) * Vector3.ClampMagnitude(new Vector3(x, 0, z), 1) * Rules.WalkSpeed(W.up[(int)Up.Boots]) * (Key(KeyCode.LeftShift) ? 1.55f : 1);
                if (grounded && Input.GetKeyDown(KeyCode.Space)) { vy = 5.2f; grounded = false; }
            }
            Vector3 dir = wish.normalized; float slope = wish.sqrMagnitude > .1f ? (W.f.Height(pos.x + dir.x * .5f, pos.z + dir.z * .5f) - W.f.Height(pos.x, pos.z)) / .5f : 0; wish *= Mathf.Clamp(1 - slope * .55f, .35f, 1.15f);
            vel = Vector3.MoveTowards(vel, wish, dt * (grounded ? 38 : 9)); float nx = pos.x + vel.x * dt, nz = pos.z + vel.z * dt; if (!Blocked(nx, pos.z, pos.y) || Blocked(pos.x, pos.z, pos.y)) pos.x = nx; else vel.x = 0; if (!Blocked(pos.x, nz, pos.y) || Blocked(pos.x, pos.z, pos.y)) pos.z = nz; else vel.z = 0; pos.x = Mathf.Clamp(pos.x, -154, 154); pos.z = Mathf.Clamp(pos.z, -154, 154);
            float fl = Floor(pos.x, pos.z, pos.y + .56f); vy -= 14 * dt; pos.y += vy * dt; if (pos.y <= fl + .02f || grounded && pos.y - fl < .45f && vy <= 0) { if (vy < -5) { G.sfx.Play("step", 1); swing = .2f; } pos.y = pos.y < fl ? Mathf.MoveTowards(pos.y, fl, dt * 7 + (fl - pos.y) * .3f) : Mathf.Max(fl, pos.y - dt * 7); vy = 0; grounded = true; } else grounded = false;
            float sp = new Vector2(vel.x, vel.z).magnitude; bob += sp * dt * 1.75f; footT += grounded ? sp * dt : 0; if (footT > 2.1f) { footT = 0; G.sfx.Play("step", .5f); }
            cam.transform.SetPositionAndRotation(pos + Vector3.up * (1.66f + (grounded ? Mathf.Sin(bob * 2) * .028f * Mathf.Clamp01(sp / 4) : 0)), Quaternion.Euler(pitch, yaw, 0));
            me.x = pos.x; me.y = pos.y; me.z = pos.z; me.yaw = yaw; me.pitch = pitch; me.tool = (byte)W.Tool; Aim(); if (control) Act(dt); else if (AutoTest.Running && ghost != null) Ghost(); Hold(dt);
        }
        static bool Key(KeyCode k) => Input.GetKey(k);

        void Aim()
        {
            var o = cam.transform.position; var d = cam.transform.forward; look = null; lookFind = -1; canDig = false; float best = 1e9f;
            for (float t = .3f; t < 16; t += t < 5 ? .07f : .2f)
            {
                var p = o + d * t; int cx = Mathf.FloorToInt(p.x), cz = Mathf.FloorToInt(p.z); var b = W.At(cx, cz);
                if (b != null && p.y < b.y + Mathf.Max(.5f, Views.Solid[(int)b.kind]) && p.y > b.y - .3f) { look = b; best = t; break; }
                if (p.y < W.f.Height(p.x, p.z)) { best = t; digAt = p; canDig = t < 4.4f; break; }
            }
            aimEnd = o + d * Mathf.Min(best, 16); if (best > 5.5f) { if (ghost == null && !removing) look = null; }
            for (int i = 0; i < W.finds.Count; i++) { var q = W.finds[i]; if (q.taken || !W.Exposed(q)) continue; var v = new Vector3(q.x, q.y + .1f, q.z) - o; if (v.magnitude < 3.8f && Vector3.Angle(v, d) < 14) { lookFind = i; break; } }
        }
        Vector3 aimEnd;

        void Act(float dt)
        {
            coolT -= dt; G.Me.anim = 0; bool lmb = Input.GetMouseButton(0);
            if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Q)) { Cancel(); return; }
            if (Input.GetKeyDown(KeyCode.X)) { bool r = !removing; Cancel(); removing = r; }
            if (Input.GetKeyDown(KeyCode.R)) rot = (rot + (Key(KeyCode.LeftShift) ? 3 : 1)) & 3; float wh = Input.mouseScrollDelta.y; if (ghost != null && wh != 0) rot = (rot + (wh > 0 ? 1 : 3)) & 3;
            if (ghost != null) { Ghost(); return; }
            if (removing) { removeHold = look != null && lmb ? removeHold + dt : 0; if (removeHold > .45f) { removeHold = 0; G.AskRemove(look.id); } return; }
            if (Input.GetKeyDown(KeyCode.E)) { if (lookFind >= 0) G.AskTake(lookFind); else if (look != null) G.Use(look); }
            if (lmb && canDig && lookFind < 0)
            {
                G.Me.anim = 1; if (coolT <= 0) { coolT = Rules.ToolTime[W.Tool]; if (G.Me.sand >= W.Pack) { G.hud.Full(); coolT = .5f; } else { swing = 1; G.AskDig(digAt.x, digAt.z); G.sfx.Play(W.Tool >= 3 ? "vac" : W.Tool == 0 ? "spoon" : "dig", W.Tool >= 3 ? .35f : .8f); G.views.Puff(digAt, .1f + .08f * W.Tool, W.Tool >= 3 ? 2 : 1 + W.Tool, .5f); } }
            }
        }

        void Ghost()
        {
            var k = ghost.Value; var d = Rules.Def(k); int w = (rot & 1) == 0 ? d.w : d.d, l = (rot & 1) == 0 ? d.d : d.w; var p = aimEnd; int x = Mathf.RoundToInt(p.x - w * .5f), z = Mathf.RoundToInt(p.z - l * .5f); if (w == 1) { x = Mathf.FloorToInt(p.x); z = Mathf.FloorToInt(p.z); }
            if (k == BKind.Belt && (dragFrom != null || Input.GetMouseButtonDown(0))) { Drag(x, z); return; }
            err = W.Check(k, x, z, rot); if (gm == null || gk != k || gOk != (err == 0)) { if (gm) Destroy(gm.gameObject); gm = Model.Make(k.ToString().ToLower(), null, Mats.Ghost(err == 0)); gk = k; gOk = err == 0; Arrow(gm.transform, d); }
            float y = W.f.Height(x + w * .5f, z + l * .5f); var t = new Building { kind = k, x = x, z = z, rot = rot, y = y }; Views.Pose(W, t, gm.transform); if (Input.GetMouseButtonDown(0)) { if (err == 0) G.AskBuild(k, x, z, rot); else G.hud.Deny(err); }
        }
        static Mesh arrow; void Arrow(Transform p, BDef d)
        {
            if (!d.output) return; if (!arrow) { arrow = new Mesh { vertices = new[] { new Vector3(-.28f, 0, 0), new Vector3(.28f, 0, 0), new Vector3(0, 0, .6f) }, triangles = new[] { 0, 2, 1, 0, 1, 2 } }; arrow.normals = new[] { Vector3.up, Vector3.up, Vector3.up }; }
            var g = new GameObject("arrow"); g.transform.SetParent(p, false); g.transform.localPosition = new Vector3(0, .62f, d.d * .5f - (d.w == 1 ? .4f : -.1f)); g.AddComponent<MeshFilter>().sharedMesh = arrow; g.AddComponent<MeshRenderer>().sharedMaterial = Mats.Ghost(true);
        }
        /// <summary>Belts: press at the start, drag, let go. The line goes along the longer side first, then turns.</summary>
        void Drag(int x, int z)
        {
            if (dragFrom == null) { dragFrom = new Vector2Int(x, z); if (gm) Destroy(gm.gameObject); gm = null; } var a = dragFrom.Value; var cells = Path(a, new Vector2Int(x, z), rot); foreach (var m in line) if (m) Destroy(m.gameObject); line.Clear(); long left = W.money; bool all = true;
            foreach (var c in cells) { int e = W.Check(BKind.Belt, c.x, c.y, c.z, false); if (left < Rules.Def(BKind.Belt).cost) e = 2; left -= Rules.Def(BKind.Belt).cost; var m = Model.Make("belt", null, Mats.Ghost(e == 0)); Arrow(m.transform, Rules.Def(BKind.Belt)); Views.Pose(W, new Building { kind = BKind.Belt, x = c.x, z = c.y, rot = c.z, y = 0 }, m.transform); line.Add(m); if (e != 0) { all = false; err = e; } } if (all) err = 0; DragCount = cells.Count;
            if (!Input.GetMouseButton(0)) { foreach (var c in cells) if (W.Check(BKind.Belt, c.x, c.y, c.z) == 0) G.AskBuild(BKind.Belt, c.x, c.y, c.z); if (!all) G.hud.Deny(err); rot = cells[cells.Count - 1].z; foreach (var m in line) if (m) Destroy(m.gameObject); line.Clear(); dragFrom = null; DragCount = 0; }
        }
        public int DragCount;
        public static List<Vector3Int> Path(Vector2Int a, Vector2Int b, int rot)
        {
            var l = new List<Vector3Int>(); int dx = Mathf.Clamp(b.x - a.x, -40, 40), dz = Mathf.Clamp(b.y - a.y, -40, 40); if (dx == 0 && dz == 0) { l.Add(new Vector3Int(a.x, a.y, rot)); return l; } bool xf = Mathf.Abs(dx) >= Mathf.Abs(dz); int rx = dx > 0 ? 1 : 3, rz = dz > 0 ? 0 : 2; var p = a;
            int n1 = Mathf.Abs(xf ? dx : dz), n2 = Mathf.Abs(xf ? dz : dx), r1 = xf ? rx : rz, r2 = xf ? rz : rx; for (int i = 0; i < n1; i++) { l.Add(new Vector3Int(p.x, p.y, r1)); p += new Vector2Int(World.DX(r1), World.DZ(r1)); } for (int i = 0; i < n2; i++) { l.Add(new Vector3Int(p.x, p.y, r2)); p += new Vector2Int(World.DX(r2), World.DZ(r2)); } l.Add(new Vector3Int(p.x, p.y, n2 > 0 ? r2 : r1)); return l;
        }

        static readonly Vector3[] HoldPos = { new Vector3(.17f, -.15f, .36f), new Vector3(.20f, -.17f, .40f), new Vector3(.24f, -.24f, .34f), new Vector3(.22f, -.25f, .42f), new Vector3(.24f, -.26f, .42f) }; static readonly Vector3[] HoldRot = { new Vector3(-8, -38, 12), new Vector3(-4, -30, 10), new Vector3(8, -16, 8), new Vector3(1, -4, 0), new Vector3(1, -4, 0) };
        void Hold(float dt)
        {
            int n = W.Tool; if (toolN != n) { if (tool) Destroy(tool.gameObject); tool = Model.Make("tool" + n, cam.transform, null, false); toolN = n; } bool hide = ghost != null || removing; tool.gameObject.SetActive(!hide && !G.hud.cinematic); swing = Mathf.Max(0, swing - dt / Mathf.Max(.12f, Rules.ToolTime[n] * .9f));
            if (TestSwing > 0) swing = TestSwing; float s = Mathf.Sin((1 - swing) * Mathf.PI), sp = Mathf.Clamp01(vel.magnitude / 4); if (swing <= 0) s = 0; var p = HoldPos[n] + new Vector3(Mathf.Sin(bob) * .009f * sp, Mathf.Abs(Mathf.Cos(bob)) * -.009f * sp + Mathf.Sin(Time.time * 1.3f) * .002f, 0); var r = HoldRot[n];
            if (n < 3) { p += new Vector3(-.05f, -.06f - n * .02f, .13f + n * .04f) * s; r += new Vector3(26 * s - 34 * Mathf.Clamp01(.55f - swing) * (swing > 0 ? 1 : 0), 0, 0); } else p += Random.insideUnitSphere * .002f * (swing > 0 ? 1 : 0) + Vector3.back * .012f * (swing > 0 ? 1 : 0); tool.transform.localPosition = p; tool.transform.localRotation = Quaternion.Euler(r);
        }
    }
}
