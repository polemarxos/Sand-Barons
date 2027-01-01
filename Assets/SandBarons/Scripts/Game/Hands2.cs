using UnityEngine;
namespace SandBarons
{
    /// <summary>What his own hands do besides digging: they push and pull, climb, turn a wrench, hold the wheel, and turn a new tool over to look at it.</summary>
    public partial class PlayerCtl
    {
        public const int FpPress = 1, FpClimb = 2, FpRepair = 3, FpInspect = 4; int gest; float gestT; Model palmL, palmR, wrench, ropeM; int palmLook = -1; static readonly float[] Long = { 0, .42f, 1.05f, 1.15f, 1.6f };
        public void Gesture(int kind) { if (G.Me == null || G.Me.veh != 0 || G.Me.ride != 0) return; if (gest == kind && gestT < Long[kind] * .5f) return; gest = kind; gestT = 0; }
        /// <summary>For the self-test: one moment of a gesture, 0 to 1.</summary>
        public void TestGesture(int kind, float k) { gest = kind; gestT = Long[kind] * k; testHold = true; } bool testHold; public void TestDone() { testHold = false; gest = 0; }
        bool HandsOff => gest == FpClimb || gest == FpRepair;
        static float Bell(float k) => Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI); static float S(float k) { k = Mathf.Clamp01(k); return k * k * (3 - 2 * k); }
        /// <summary>A new tool is lifted and turned over once.</summary>
        Quaternion Turned() { if (gest != FpInspect) return Quaternion.identity; float k = gestT / Long[FpInspect], u = S((k - .15f) / .75f) * S((1 - k) / .2f); return Quaternion.Euler(-14 * Bell(k), -52 * Bell(u), 26 * Mathf.Sin(k * 6.283f) * Bell(k)); }
        Model Palm(ref Model m, string n) { if (!m) { m = Model.Make(n, cam.transform, null, false); m.Dye("cloth", Looks.Suit[Looks.S(G.myLook)]); m.Dye("wrap", Looks.Trim[Looks.T(G.myLook)]); } return m; }
        static void Show(Model m, bool on) { if (m && m.gameObject.activeSelf != on) m.gameObject.SetActive(on); }
        void Hands(float dt)
        {
            if (palmLook != G.myLook) { foreach (var m in new[] { palmL, palmR, wrench }) if (m) Destroy(m.gameObject); palmL = palmR = wrench = null; palmLook = G.myLook; }
            if (gest != 0 && !testHold) { gestT += dt; if (gestT >= Long[gest]) gest = 0; } bool see = !G.hud.cinematic; Show(wrench, gest == FpRepair && see); Show(ropeM, gest == FpClimb && see); Show(palmR, gest == FpClimb && see); Show(palmL, (gest == FpClimb || gest == FpPress) && see); if (gest == 0 || gest == FpInspect || !see) { if (tool) Grip(true); return; } float k = gestT / Long[gest]; Grip(gest != FpPress);
            if (gest == FpPress)
            {
                // the left hand goes out, pushes, and comes back
                float e = k < .45f ? S(k / .45f) : 1 - S((k - .45f) / .55f), push = Bell((k - .32f) / .30f); var m = Palm(ref palmL, "fpalm"); Show(m, true); m.transform.localPosition = Vector3.Lerp(new Vector3(-.26f, -.46f, .16f), new Vector3(-.075f, -.115f, .47f), e) + new Vector3(.012f, .008f, .05f) * push; m.transform.localRotation = Quaternion.Euler(-16 + 10 * push, 14 + 6 * e, 26 * (1 - e) - 8);
            }
            else if (gest == FpClimb)
            {
                // hand over hand along the rope
                float inK = S(k / .16f) * S((1 - k) / .14f); { var q = Palm(ref ropeM, "fprope"); Show(q, true); q.transform.localPosition = new Vector3(.004f, -.06f - .5f * k, .605f) - Vector3.up * (1.3f * (1 - inK)); q.transform.localRotation = Quaternion.Euler(4 + Mathf.Sin(k * 14) * 1.5f, 0, Mathf.Sin(k * 9) * 2); } for (int i = 0; i < 2; i++) { float ph = Mathf.Repeat(k * 2.6f + i * .5f, 1), up = ph < .4f ? S(ph / .4f) : 1 - (ph - .4f) / .6f, reach = ph < .4f ? Bell(ph / .4f) : 0; var m = i == 0 ? Palm(ref palmL, "fpalm") : Palm(ref palmR, "fpalmr"); Show(m, true); m.transform.localPosition = new Vector3((i == 0 ? -.040f : .040f), -.30f + .34f * up, .56f - .07f * reach) - Vector3.up * (.4f * (1 - inK)); m.transform.localRotation = Quaternion.Euler(-44 + 22 * up, i == 0 ? 24 : -24, i == 0 ? -12 : 12); }
            }
            else
            {
                // a wrench on a stiff nut: pull, let go, set again
                float inK = S(k / .18f) * S((1 - k) / .18f), ph = Mathf.Repeat(k * 3, 1), pull = ph < .6f ? S(ph / .6f) : 1 - S((ph - .6f) / .4f); var m = Palm(ref wrench, "wrench"); Show(m, true); m.transform.localPosition = new Vector3(.06f + .03f * pull, -.20f - .05f * pull, .43f) - Vector3.up * (.42f * (1 - inK)); m.transform.localRotation = Quaternion.Euler(26 + 34 * pull, -24, 20 - 26 * pull);
                if (ph < .5f && Random.value < dt * 26 && inK > .8f) G.views.Glint(m.transform.TransformPoint(new Vector3(0, .22f, 0))); if (!testHold && (int)(k * 3) != (int)((gestT - dt) / Long[gest] * 3)) G.sfx.Play("clang", .22f);
            }
        }
        /// <summary>The left hand lets go of the tool while it does something else.</summary>
        void Grip(bool on) { var h = tool.P("handL"); if (h && h.gameObject.activeSelf != on) h.gameObject.SetActive(on); }
        /// <summary>From the driver's seat: both hands on the wheel, which stays in the car while the head moves a little.</summary>
        void AtWheel(Vehicle v)
        {
            if (G.hud.cinematic) { NoWheel(); return; }   // the camera is somewhere else: no hands in the air
            int kind = (int)v.kind; var rig = G.garage.Of(v.id); var q0 = rig != null ? Quaternion.Euler(rig.Pitch, rig.Yaw, rig.Roll) : Quaternion.Euler(v.pitch, v.yaw, v.roll); var at = rig != null ? Garage.U(rig.Ahead) : new Vector3(v.x, v.y, v.z); var l = Palm(ref palmL, "fpalm"); var r = Palm(ref palmR, "fpalmr"); Show(palmL, true); Show(palmR, true); Show(wrench, false); float shake = Mathf.Sin(Time.time * 31) * .0012f;
            if (v.kind == VKind.Dozer)
            {
                for (int i = 0; i < 2; i++) { var m = i == 0 ? l : r; var tilt = Quaternion.Euler(Views.LeverTilt(rig, i), 0, 0); m.transform.SetPositionAndRotation(at + q0 * (Views.LeverFoot(i) + tilt * new Vector3(0, .42f + shake, 0)), q0 * tilt * Quaternion.Euler(6, i == 0 ? 6 : -6, 0)); } return;
            }
            // the wheel of the car itself: it stays on its column, only the hands are his
            var tr = G.views.CarAt(v.id); var sw = tr ? tr.GetComponent<Model>().P("sw") : null; if (!sw) { NoWheel(); return; } float t = Views.WheelLean(v.kind), R = v.kind == VKind.Buggy ? .160f : .190f, a = Views.WheelTurn(v.steer); var c = sw.localPosition; var up = new Vector3(0, Mathf.Sin(t), Mathf.Cos(t));
            for (int i = 0; i < 2; i++) { float q = ((i == 0 ? 158 : 22) - a * .62f) * Mathf.Deg2Rad; var m = i == 0 ? l : r; m.transform.SetPositionAndRotation(at + q0 * (c + new Vector3(Mathf.Cos(q) * R, 0, 0) + up * (Mathf.Sin(q) * R + shake)), q0 * Quaternion.Euler(50 - t * Mathf.Rad2Deg, 0, 0) * Quaternion.Euler(8, i == 0 ? 10 : -10, (i == 0 ? 62 : -62) - a * .5f)); }
        }
        void OnDisable() { NoWheel(); }   // he does not steer now: no hands stay behind in the picture
        void NoWheel() { Show(palmL, false); Show(palmR, false); Show(wrench, false); }

        // ---------------- the camera walks over when he gets in or out
        int wasSeat; bool wasDriving; float seatT; Vector3 endP; Quaternion endR = Quaternion.identity;
        void Turnover(float dt, bool control)
        {
            TickNow(dt, control); StepBack(); var me = G.Me; if (me == null) return; var t = cam.transform; int s = me.veh != 0 ? me.veh : me.ride != 0 ? -100000 - me.ride : 0; if (s != wasSeat) { wasSeat = s; if (!AutoTest.Running && (endP - t.position).sqrMagnitude < 900) seatT = 1; }
            var c = me.veh > 0 && Inside ? W.CarOf(me.veh) : null; if (s != 0 && s > -100000) { if (c != null && c.kind != VKind.Airship && c.kind != VKind.Boat && c.driver == G.myId) { AtWheel(c); } else NoWheel(); } else if (s != 0) NoWheel(); else if (wasDriving) NoWheel(); wasDriving = s != 0;
            if (seatT > 0) { seatT = Mathf.Max(0, seatT - dt / .5f); float k = S(1 - seatT); var p = Vector3.Lerp(endP, t.position, k); p.y = Mathf.Max(p.y, W.f.Height(p.x, p.z) + (World.Below(p.y) ? -999 : .3f)); var r = Quaternion.Slerp(endR, t.rotation, k); if (seatT > 0) { t.SetPositionAndRotation(p, r); return; } }
            endP = t.position; endR = t.rotation;
        }

        /// <summary>Takes a machine in hand to set it down somewhere else.</summary>
        void PickUp(Building b) { if (!World.Movable(b)) { G.hud.Deny(22); return; } if (b.kind == BKind.Charge) { G.hud.Deny(22); return; } Cancel(); moving = b.id; ghost = b.kind; rot = b.rot; byHand = true; G.sfx.Play("click", .7f); Gesture(FpPress); }
        /// <summary>For the self-test.</summary>
        public void TestMove(Building b, int x, int z, int r) { Cancel(); moving = b.id; ghost = b.kind; rot = r; testTo = new Vector2Int(x, z); }
    }
}
