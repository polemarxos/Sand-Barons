using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>0.19: the camera behind the player, over his right shoulder (V). He still digs and reaches from where he stands: only the picture is taken from further back.</summary>
    public partial class PlayerCtl
    {
        public bool Behind { get; private set; } /// <summary>Is he seen from outside in this frame? Against a wall the camera slips back into his eyes.</summary>
        public bool Outside { get; private set; } float backNow = 2.7f; Vector3 eyeP; bool onFoot; readonly List<Renderer> mine = new List<Renderer>(); bool hid;
        public void SetBehind(bool on) { Behind = on; backNow = .3f; if (!AutoTest.Running) PlayerPrefs.SetInt("behind", on ? 1 : 0); }
        /// <summary>Nothing solid at this point, so the camera may be there.</summary>
        bool Air(Vector3 p)
        {
            if (Down) { var c = W.CaveAt(pos.x, pos.z); if (c == null) return false; if (c.tomb || c.hull || c.pyr) return c.Free(p.x, p.z) && p.y > Cave.Depth + .2f && p.y < Cave.Depth + 2.35f; return !c.Closed3(p.x, p.z) && c.Wall(p.x, p.z) > .30f && p.y > c.Floor(p.x, p.z) + .22f && p.y < c.Roof(p.x, p.z) - .28f; }
            if (p.y < W.f.Height(p.x, p.z) + .24f || CamHit(p)) return false; if (World.InTent(pos.x, pos.z) && (!World.InTent(p.x, p.z) || p.y > pos.y + 2.05f)) return false; var b = W.At(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z)); return b == null || p.y > b.y + Views.Solid[(int)b.kind] + .1f || b.kind == BKind.Belt && p.y > b.y + .9f;
        }
        /// <summary>Right after the eyes are in place: turns them to what lies under the dot in the middle of the picture seen from behind.</summary>
        void LookAhead(float dt)
        {
            onFoot = true; Outside = false; if (!Behind || fade > .6f) return; eyeP = cam.transform.position; var q = Quaternion.Euler(pitch, yaw, 0); float far = World.InTent(pos.x, pos.z) && !Down ? 1.7f : Down ? 2.1f : 2.75f; var root = eyeP + Vector3.up * .10f; float side = 0; for (float s = .1f; s <= .56f; s += .1f) { if (!Air(root + q * new Vector3(s, 0, 0))) break; side = s; }
            root += q * new Vector3(side, 0, 0); float len = 0; for (float s = .15f; s <= far + .01f; s += .15f) { var p = root - q * Vector3.forward * s; if (!Air(p) || !Air(p + q * new Vector3(.16f, 0, 0)) || !Air(p - q * new Vector3(.16f, 0, 0))) break; len = s; } backNow = len < backNow ? Mathf.MoveTowards(backNow, len, dt * 26 + (backNow - len) * .5f) : Mathf.MoveTowards(backNow, len, dt * 3.2f); if (AutoTest.Running) backNow = len; if (backNow < .85f) return; Outside = true;
            viewP = root - q * Vector3.forward * backNow; viewQ = Quaternion.Euler(Mathf.Clamp(pitch + kick.x.x * .5f, -86, 86), yaw + kick.x.y * .5f, 0); var d = viewQ * Vector3.forward; var hit = viewP + d * (backNow + 14); for (float t = backNow + .35f; t < backNow + 14; t += t < backNow + 6 ? .08f : .25f) { var p = viewP + d * t; if (!Solid(p)) continue; hit = p; break; }
            var to = hit - eyeP; if (to.magnitude > .6f && Vector3.Angle(to, d) < 60) cam.transform.rotation = Quaternion.LookRotation(to);
        }
        bool Solid(Vector3 p) { if (Down) { var c = W.CaveAt(pos.x, pos.z); return c == null || p.y < c.Floor(p.x, p.z) || c.Wall(p.x, p.z) < 0; } if (p.y < W.f.Height(p.x, p.z)) return true; var b = W.At(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z)); return b != null && p.y < b.y + Mathf.Max(b.kind == BKind.Station ? 1.4f : .5f, Views.Solid[(int)b.kind]) && p.y > b.y - .3f; }
        Vector3 viewP; Quaternion viewQ;
        /// <summary>At the very end: the camera goes back, his own hands of the first person are not drawn.</summary>
        void StepBack()
        {
            bool out_ = onFoot && Outside; if (!onFoot) Outside = false; if (out_ || hid) { hid = out_; cam.GetComponentsInChildren(true, mine); foreach (var r in mine) r.forceRenderingOff = out_; } if (lamp) { if (out_) { lamp.enabled = false; } } if (out_) cam.transform.SetPositionAndRotation(viewP, viewQ); onFoot = false;
        }
    }
}
