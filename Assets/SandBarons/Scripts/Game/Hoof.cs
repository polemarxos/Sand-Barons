using UnityEngine;
namespace SandBarons
{
    /// <summary>One foot of an animal: it stands where it was put until it is time to lift it.</summary>
    public struct Hoof { public Vector3 at, from; public bool up, set; public float t; }
    /// <summary>Takes its mesh along when it goes.</summary>
    public class OwnMesh : MonoBehaviour { void OnDestroy() { var f = GetComponent<MeshFilter>(); if (f) Destroy(f.sharedMesh); } }
    public partial class Views
    {
        static readonly float[] Turn4 = { .22f, 0, .72f, .5f };   // front left, back left, front right, back right: a walk; in a run both legs of a side go together
        /// <summary>A camel puts its feet down and walks over them; the legs bend to reach where they stand.</summary>
        void Hooves(BeastView v, float sp, float k, float run, float li, float dt)
        {
            if (v.hoof == null) v.hoof = new Hoof[4]; var root = v.m.transform; float step = Mathf.Lerp(1.55f, 2.5f, run), duty = Mathf.Lerp(.66f, .46f, run), cyc = v.ph / 6.2832f, freq = Mathf.Max(.25f, (sp > .1f ? 1.1f + sp * .62f : 0) * 2.2f / 6.2832f); var go = root.forward * sp;
            for (int i = 0; i < 4; i++)
            {
                bool back = (i & 1) == 1; ref var h = ref v.hoof[i]; var hip = v.leg[i].position; var home = root.TransformPoint(new Vector3(i < 2 ? -.16f : .16f, 0, back ? -.62f : .46f)); home.y = w.f.Height(home.x, home.z);
                if (!h.set || (h.at - home).sqrMagnitude > 4) { h.at = h.from = home; h.set = true; h.up = false; }
                float off = Mathf.Lerp(Turn4[i], i < 2 ? 0 : .5f, run), p = Mathf.Repeat(cyc + off, 1); bool want = k > .05f ? p > duty : h.up && h.t < 1 || (h.at - home).sqrMagnitude > .022f && !Lifted(v, i);
                if (want && !h.up) { h.up = true; h.from = h.at; h.t = 0; }
                if (h.up)
                {
                    h.t = k > .05f ? Mathf.Max(h.t, Mathf.Clamp01((p - duty) / (1 - duty))) : Mathf.Min(1, h.t + dt * 2.6f); var to = home + go * (duty / freq * .5f * Mathf.Clamp01(k * 1.2f)); var d = to - home; if (d.magnitude > step * .5f) to = home + d.normalized * step * .5f; to.y = w.f.Height(to.x, to.z); float e = h.t * h.t * (3 - 2 * h.t); h.at = Vector3.Lerp(h.from, to, e); h.at.y += Mathf.Sin(h.t * Mathf.PI) * Mathf.Lerp(.05f + .09f * k, .24f, run); if (!want || h.t >= 1) { h.up = false; h.at = Vector3.Lerp(h.at, to, h.t >= 1 ? 1 : 0); h.at.y = w.f.Height(h.at.x, h.at.z); if (run > .4f) dust.Puff(h.at, .35f, 1, .3f); }
                }
                if (li > .98f) continue; var ql = v.leg[i].rotation; var qs = v.shin[i].rotation; Limb(v.leg[i], v.shin[i], root, i < 2 ? -.16f : .16f, back ? -.62f : .46f, h.at, h.up ? Mathf.Sin(h.t * Mathf.PI) : 0, back); if (li > 0) { v.leg[i].rotation = Quaternion.Slerp(v.leg[i].rotation, ql, li); v.shin[i].rotation = Quaternion.Slerp(v.shin[i].rotation, qs, li); }
            }
        }
        static bool Lifted(BeastView v, int but) { for (int i = 0; i < 4; i++) if (i != but && v.hoof[i].up) return true; return false; }
        static void Limb(Transform leg, Transform shin, Transform root, float x, float z, Vector3 foot, float lift, bool back)
        {
            leg.localRotation = Quaternion.identity; shin.localRotation = Quaternion.identity; var hip = leg.position; var knee = shin.position; var body = leg.rotation; var pad = knee + body * (new Vector3(x, 0, z) - new Vector3(x, .62f, back ? z - .05f : z)); Vector3 a = knee - hip, b = pad - knee; float la = a.magnitude, lb = b.magnitude, max = (la + lb) * .999f; var to = foot - hip; float d = Mathf.Clamp(to.magnitude, Mathf.Abs(la - lb) + .05f, max); var n = to.normalized;
            float ca = Mathf.Clamp((la * la + d * d - lb * lb) / (2 * la * d), -1, 1), an = Mathf.Acos(ca) * Mathf.Rad2Deg; var ax = root.right; var th = Quaternion.AngleAxis(back ? an : -an, ax) * n; leg.rotation = Quaternion.FromToRotation(a, th) * body; var k2 = shin.position; shin.rotation = Quaternion.FromToRotation(b, hip + n * d - k2) * body;
        }
        /// <summary>It turns its head to whoever comes close. Gives back degrees to the side.</summary>
        float Eyes(BeastView v, float dt)
        {
            Player best = null; float bd = 9; foreach (var p in w.players.Values) { float d = new Vector2(p.x - v.pos.x, p.z - v.pos.z).magnitude; if (d < bd && p.ride != v.o.id) { bd = d; best = p; } } float yaw = best == null ? 0 : Mathf.DeltaAngle(v.yaw, Mathf.Atan2(best.x - v.pos.x, best.z - v.pos.z) * Mathf.Rad2Deg); bool on = best != null && bd > .6f && Mathf.Abs(yaw) < 120 && v.bite < .2f && Mathf.Repeat(Time.time * .11f + v.o.id * .37f, 1) < .7f; v.lookK = Mathf.MoveTowards(v.lookK, on ? 1 : 0, dt * 1.2f); v.look.x = Mathf.Lerp(v.look.x, on ? Mathf.Clamp(yaw, -75, 75) : 0, 1 - Mathf.Exp(-dt * 2.2f)); return v.look.x;
        }
    }
}
