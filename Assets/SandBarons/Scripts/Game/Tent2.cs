using UnityEngine;
namespace SandBarons
{
    /// <summary>What the hands and legs of the player learned with 0.17: rowing, setting things up in the tent, playing an instrument, feeling cold and heat.</summary>
    public partial class PlayerCtl
    {
        // ---------------- the boat
        public bool lookPull; float boatV, boatTurn; public static bool Feels { get => PlayerPrefs.GetInt("climate", 1) == 1; set => PlayerPrefs.SetInt("climate", value ? 1 : 0); }
        void Sail(Player me, float dt, bool control)
        {
            var b = W.Boat; var c = W.Lake; if (b == null || c == null) { me.veh = 0; return; } look = null; lookFind = -1; lookCar = lookWorm = 0; canDig = lookPull = lookOut = false; if (tool) tool.gameObject.SetActive(false); vel = Vector3.zero; vy = 0; if (!camSet) { yaw = cYaw = b.yaw; pitch = 14; boatV = b.speed; boatTurn = 0; } if (control) { var ms = Pad.Look(dt); yaw += ms.x; pitch = Mathf.Clamp(pitch - ms.y, -40, 60); if (Pad.Hit(KeyCode.V)) Inside = !Inside; }
            if (b.driver == G.myId)
            {
                float gas = control ? Mathf.Clamp((Key(KeyCode.W) ? 1 : 0) - (Key(KeyCode.S) ? 1 : 0) + Pad.Gas + Pad.Move.y, -1, 1) : TestGas, st = control ? Mathf.Clamp((Key(KeyCode.D) ? 1 : 0) - (Key(KeyCode.A) ? 1 : 0) + Pad.Move.x, -1, 1) : TestSteer; boatV = Mathf.MoveTowards(boatV, gas * (gas < 0 ? 1.8f : Rules.VSpeed[(int)VKind.Boat]), dt * 1.3f); boatTurn = Mathf.MoveTowards(boatTurn, st * 46, dt * 60); float yw = b.yaw + boatTurn * dt; var f = Quaternion.Euler(0, yw, 0) * Vector3.forward; float x = b.x + f.x * boatV * dt, z = b.z + f.z * boatV * dt;
                if (c.Fits(x, z)) { b.x = x; b.z = z; } else if (c.Fits(x, b.z)) { b.x = x; boatV *= 1 - dt * 2; } else if (c.Fits(b.x, z)) { b.z = z; boatV *= 1 - dt * 2; } else { if (Mathf.Abs(boatV) > 1) { G.sfx.At("clang", new Vector3(b.x, b.y, b.z), .25f); G.views.Ripple(new Vector3(b.x, 0, b.z), .4f); } boatV *= -.25f; } b.yaw = yw; b.speed = boatV; b.steer = st; if (G.IsHost) W.MoveCar(me, b.x, Cave.Water, b.z, yw, 0, 0, boatV, st, false);
            }
            yaw += Mathf.DeltaAngle(cYaw, b.yaw); cYaw = b.yaw; var tr = G.views.BoatAt; var at = tr ? tr.position : new Vector3(b.x, Cave.Water + .1f, b.z); pos = at + Vector3.up * .1f; me.x = pos.x; me.y = pos.y; me.z = pos.z; me.yaw = yaw; me.pitch = pitch; camSet = true;
            if (control && Pad.Hit(KeyCode.E)) { if (Ashore(c, at, out var p)) { G.AskBoard(0); pos = p; me.x = p.x; me.y = p.y; me.z = p.z; camSet = false; G.sfx.At("splash", p, .5f); } else G.hud.Pop(L.T("Too far from the shore", "Πολύ μακριά από τη στεριά"), 2); return; }
            var q = Quaternion.Euler(pitch, yaw, 0); if (Inside && tr) { cam.transform.SetPositionAndRotation(tr.TransformPoint(b.driver == G.myId ? new Vector3(0, 1.12f, -.08f) : new Vector3(0, 1.12f, -1.0f)), q); return; } var e = at + Vector3.up * 1.5f; var d = q * Vector3.forward; float len = 5.6f; for (float t = .6f; t <= 5.6f; t += .2f) { var p = e - d * t; if (c.Wall(p.x, p.z) < .35f || p.y > c.Roof(p.x, p.z) - .3f || p.y < Mathf.Max(Cave.Water, c.Floor(p.x, p.z)) + .25f) { len = t - .2f; break; } } cam.transform.SetPositionAndRotation(e - d * len, q);
        }
        /// <summary>The nearest dry or shallow place to step out.</summary>
        static bool Ashore(Cave c, Vector3 at, out Vector3 p) { p = at; for (float r = 1.2f; r < 5.2f; r += .25f) for (int i = 0; i < 24; i++) { float a = i * .2618f, x = at.x + Mathf.Sin(a) * r, z = at.z + Mathf.Cos(a) * r; if (!c.Free(x, z) || c.Floor(x, z) < Cave.Water - .55f) continue; p = new Vector3(x, c.Floor(x, z), z); return true; } return false; }
        /// <summary>By the water: the boat, or the rope that brings it.</summary>
        void AimBoat(Cave c, Vector3 o, Vector3 d)
        {
            lookPull = false; var b = W.Boat; if (!c.lake || b == null) return; var v = new Vector3(b.x, Cave.Water + .4f, b.z) - o; float far = new Vector2(v.x, v.z).magnitude; if (lookFind >= 0) return; if (far < 5.6f && (b.driver == 0 || b.mate == 0) && Vector3.Angle(new Vector3(v.x, 0, v.z), new Vector3(d.x, 0, d.z)) < 60) { lookCar = World.BoatId; lookOut = false; return; } if (far < 6 || b.driver != 0 || b.auto) return; for (int i = 0; i < 8; i++) { float a = i * .785f; if (c.Floor(pos.x + Mathf.Sin(a) * 2.2f, pos.z + Mathf.Cos(a) * 2.2f) < Cave.Water - .2f) { lookPull = true; return; } }
        }
        float wetT; /// <summary>Water slows the legs and splashes.</summary>
        float Wade(float dt) { if (!Down) return 1; var c = W.CaveAt(pos.x, pos.z); if (c == null || !c.lake) return 1; float deep = Cave.Water - c.Floor(pos.x, pos.z); if (deep < .04f) return 1; wetT -= dt * new Vector2(vel.x, vel.z).magnitude; if (wetT < 0) { wetT = 1.3f; G.sfx.Play("splash", .25f); G.views.Ripple(pos, .3f); G.views.Grains(new Vector3(pos.x, Cave.Water, pos.z), 5, 1, Vector3.up, .15f); } return Mathf.Lerp(1, .5f, deep / World_Wade); } const float World_Wade = Cave.Wade;

        // ---------------- cold and heat
        float airT; void Climate(Player me, float dt) { if (!Feels || G.tutor != null || AutoTest.Running && !TestAir) { me.heat = 0; return; } airT += dt; if (airT < .25f) return; float was = Mathf.Abs(me.heat); W.Feel(me, airT); airT = 0; if (was < .35f && Mathf.Abs(me.heat) >= .35f) G.hud.Pop(me.heat < 0 ? L.T("You are getting cold: a fire, the tent or a cab keeps you warm", "Κρυώνεις: ζεσταίνεσαι σε φωτιά, στη σκηνή ή σε καμπίνα οχήματος") : L.T("The noon sun burns: stand beside a machine, by water or in the tent", "Ο ήλιος καίει: στάσου δίπλα σε μηχανή, κοντά σε νερό ή στη σκηνή"), 2); } public bool TestAir;

        // ---------------- things for the tent
        public int decoKind = -1; public bool decoTake; public int lookDeco = -1; float decoYaw; Model decoGhost; int decoGhostK = -1; bool decoGhostOk; public bool Furnishing => decoKind >= 0 || decoTake;
        public void Furnish(int kind) { Cancel(); Unfurnish(); decoTake = kind < 0; decoKind = kind; var t = G.views.tentAt; if (t) decoYaw = Mathf.Round((yaw + 180 - t.eulerAngles.y) / 15) * 15; }
        public void Unfurnish() { decoKind = -1; decoTake = false; lookDeco = -1; G.views.DecoHot = -1; if (decoGhost) Destroy(decoGhost.gameObject); decoGhost = null; decoGhostK = -1; }
        /// <summary>True while he is busy with the furniture.</summary>
        bool Furniture(bool control)
        {
            if (!Furnishing) return false; var t = G.views.tentAt; if (!t || !World.InTent(pos.x, pos.z)) { Unfurnish(); return false; } var o = cam.transform.position; var d = cam.transform.forward; look = null; canDig = false;
            if (decoTake) { lookDeco = G.views.DecoLook(o, d); G.views.DecoHot = lookDeco; if (!control) return true; if (Pad.MHit(0) && lookDeco >= 0 && lookDeco < W.decos.Count) { G.AskUndeco(lookDeco, W.decos[lookDeco].kind); G.sfx.Play("build", .5f); } }
            else
            {
                var lo = t.InverseTransformPoint(o); var ld = t.InverseTransformDirection(d); float k = ld.y < -.05f ? Mathf.Min(6, -lo.y / ld.y) : 6; float a = Mathf.Clamp(lo.x + ld.x * k, -(World.TX - .2f), World.TX - .2f), b = Mathf.Clamp(lo.z + ld.z * k, -(World.TZ - .1f), World.TZ - .1f); if (decoGhostK != decoKind || !decoGhost) { if (decoGhost) Destroy(decoGhost.gameObject); decoGhost = Model.Make("deco" + decoKind, t, Mats.Ghost(true)); decoGhostK = decoKind; } decoGhost.transform.localPosition = new Vector3(a, .036f, b); decoGhost.transform.localRotation = Quaternion.Euler(0, decoYaw, 0); if (!control) return true;
                float wh = Input.mouseScrollDelta.y; if (Pad.Hit(KeyCode.R)) decoYaw += Key(KeyCode.LeftShift) ? -45 : 45; if (wh != 0) decoYaw += wh > 0 ? 15 : -15; if (Pad.MHit(0)) { G.AskDeco(decoKind, a, b, Mathf.Repeat(decoYaw, 360)); G.sfx.Play("build", .7f); }
            }
            if (Pad.MHit(1) || Pad.Hit(KeyCode.Q)) Unfurnish(); return true;
        }

        // ---------------- instruments
        Model held; int heldN; float heldBeat; public int Held => G.Me == null ? 0 : G.Me.song & 7;
        /// <summary>Notes on the number keys. True while he has an instrument in his hands.</summary>
        bool Playing(Player me, bool control)
        {
            int n = me.song & 7; if (n != 0 && (me.veh != 0 || me.ride != 0)) { me.song = 0; n = 0; } if (heldN != n) { if (held) Destroy(held.gameObject); held = n > 0 ? Model.Make(Song.Mod[n], cam.transform, null, false) : null; heldN = n; } if (n == 0) return false; if (tool) tool.gameObject.SetActive(false); look = null; canDig = false; float h = Mathf.Exp(-G.views.Hit(me.id) * 9), sw = Mathf.Sin(Time.time * 2.1f); int nt = (int)G.views.HitNote(me.id); var at = n == Song.Lyra ? new Vector3(.02f, -.36f, .62f) : n == Song.Flute ? new Vector3(.20f, -.21f, .42f) : n == Song.Defi ? new Vector3(-.05f, -.27f, .62f) : new Vector3(.20f, -.33f, .60f);
            held.transform.localPosition = at + new Vector3(sw * .008f, -.012f * h, 0); held.transform.localRotation = (n == Song.Lyra ? Quaternion.Euler(-6, 180, 0) : n == Song.Flute ? Quaternion.Euler(0, -38, -8) : n == Song.Defi ? Quaternion.Euler(-12, 205, 5 * h) : Quaternion.Euler(-24, 178, 10)) * Quaternion.Euler(0, 0, sw * 1.2f); if (n == Song.Lyra) { float to = (nt & 1) == 0 ? .13f : -.13f; heldBeat = Mathf.Lerp(heldBeat, to, 1 - Mathf.Exp(-Time.deltaTime * 5)); held.P("bow").localPosition = new Vector3(heldBeat, 0, .06f); }
            if (!control) return true; for (int k = 0; k < 8; k++) if (Input.GetKeyDown(KeyCode.Alpha1 + k) || Input.GetKeyDown(KeyCode.Keypad1 + k)) { me.song = (byte)n; G.AskNote(n, k); } if (Pad.Hit(KeyCode.P)) { me.song ^= Song.Auto; G.sfx.Play("click", .4f); } if (Pad.MHit(1) || Pad.Hit(KeyCode.Q)) me.song = 0; return true;
        }
    }
}
