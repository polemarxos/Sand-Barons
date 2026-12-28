using UnityEngine;
namespace SandBarons
{
    /// <summary>A value on a spring: goes where it is told, a little too far, and settles.</summary>
    public struct Spring
    {
        public Vector3 x, v;
        public Vector3 To(Vector3 to, float dt, float hz, float damp) { float w = hz * 6.2832f; int n = Mathf.Clamp(Mathf.CeilToInt(dt / .008f), 1, 12); float d = Mathf.Min(dt, .1f) / n; for (int i = 0; i < n; i++) { v += (w * w * (to - x) - 2 * damp * w * v) * d; x += v * d; } return x; }
    }

    /// <summary>Walking: every foot stands still on the sand until it is lifted, and steps to where the body will be.</summary>
    public class Gait
    {
        public class Foot { public Vector3 p, from; public float yaw, yaw0, pitch, t = 1; public bool up; }
        public readonly Foot[] f = { new Foot(), new Foot() }; public float yaw, drop, k; public Vector3 vel; public bool air; bool set; float cycle, airT, fall; Spring land, lean; Vector3 lastVel, lastPos; int turn;
        public System.Func<float, float, float, float> Ground; public System.Action<Vector3> Step;
        public const float Hip = .92f, Ankle = .12f, Thigh = .42f, Shin = .38f;

        public float Cycle => cycle; public Vector3 Lean => lean.x; public float Dip => land.x.y;
        Vector3 Home(int i, Vector3 pos, float kneel) { float s = i == 0 ? -1 : 1; return pos + Quaternion.Euler(0, yaw, 0) * new Vector3(s * (.125f + .03f * kneel), 0, kneel * (i == 0 ? .30f : -.34f)); }
        static float Ease(float t) => t * t * (3 - 2 * t);
        float G(Vector3 q, float y) => Mathf.Clamp(Ground(q.x, q.z, y), y - .45f, y + .45f);

        public void Tick(Vector3 pos, float look, float kneel, float dt)
        {
            dt = Mathf.Clamp(dt, 1e-4f, .1f); if (!set || (pos - lastPos).sqrMagnitude > 9) { set = true; yaw = look; vel = lastVel = Vector3.zero; lastPos = pos; for (int i = 0; i < 2; i++) { f[i].p = Home(i, pos, 0); f[i].p.y = G(f[i].p, pos.y); f[i].yaw = look; f[i].t = 1; f[i].up = false; f[i].pitch = 0; } }
            var v = (pos - lastPos) / dt; float vy = v.y; v.y = 0; lastPos = pos; vel = Vector3.Lerp(vel, v, 1 - Mathf.Exp(-dt * 14)); float sp = vel.magnitude, run = Mathf.Clamp01((sp - 3.6f) / 3.4f); k = Mathf.Clamp01(sp / 3);
            // in the air?
            float g0 = Ground(pos.x, pos.z, pos.y); bool off = pos.y - g0 > .22f; airT = off ? airT + dt : 0; bool was = air; air = airT > .05f; if (air) fall = Mathf.Min(fall, vy); if (was && !air) { land.v += Vector3.down * Mathf.Clamp(-fall * .32f, .5f, 2.4f); fall = 0; for (int i = 0; i < 2; i++) { f[i].p = Home(i, pos, 0); f[i].p.y = G(f[i].p, pos.y); f[i].up = false; f[i].t = 1; f[i].yaw = yaw; } } land.To(Vector3.zero, dt, 2.6f, .75f);
            // the hips turn to where he walks, the chest stays where he looks
            float want = look; if (sp > .6f) { float a = Mathf.DeltaAngle(look, Mathf.Atan2(vel.x, vel.z) * Mathf.Rad2Deg); if (Mathf.Abs(a) > 100) a = Mathf.DeltaAngle(0, a + 180); want = look + Mathf.Clamp(a, -50, 50); yaw = Mathf.LerpAngle(yaw, want, 1 - Mathf.Exp(-dt * 8)); turn = 0; }
            else { float d = Mathf.DeltaAngle(yaw, look); if (Mathf.Abs(d) > 38) turn = 1; if (Mathf.Abs(d) < 3) turn = 0; if (turn > 0 || kneel > .01f) yaw = Mathf.LerpAngle(yaw, look, 1 - Mathf.Exp(-dt * 6)); d = Mathf.DeltaAngle(yaw, look); if (Mathf.Abs(d) > 65) yaw = look - Mathf.Sign(d) * 65; }
            var acc = (vel - lastVel) / dt; lastVel = vel; var la = Quaternion.Euler(0, -yaw, 0) * Vector3.ClampMagnitude(acc, 14); var lv = Quaternion.Euler(0, -yaw, 0) * vel; lean.To(new Vector3(Mathf.Clamp(la.z * .55f, -8, 8) + run * 7 + lv.z * .6f, 0, Mathf.Clamp(-la.x * .5f, -7, 7)), dt, 1.6f, .85f);
            if (air) { for (int i = 0; i < 2; i++) { var to = pos + Quaternion.Euler(0, yaw, 0) * new Vector3(i == 0 ? -.13f : .13f, vy > 0 ? .16f + .10f * i : .06f + .05f * i, i == 0 ? .16f : -.18f); f[i].p = Vector3.Lerp(f[i].p, to, 1 - Mathf.Exp(-dt * 13)); f[i].p += v * dt; f[i].pitch = Mathf.Lerp(f[i].pitch, 24, dt * 8); f[i].yaw = yaw; } drop = Mathf.Lerp(drop, .03f, dt * 8); return; }

            float stride = Mathf.Lerp(.85f, 1.45f, Mathf.Clamp01(sp / 3.6f)) + run * .95f, T = stride / Mathf.Max(sp, .5f), duty = Mathf.Lerp(.62f, .40f, run), sw = 1 - duty;
            if (sp > .35f)
            {
                cycle += dt / T; cycle %= 1;
                for (int i = 0; i < 2; i++)
                {
                    var q = f[i]; float ph = (cycle + i * .5f) % 1; bool up = ph < sw; if (up && !q.up) { q.from = q.p; q.yaw0 = q.yaw; } if (!up && q.up) Step?.Invoke(q.p); q.up = up; q.t = 1; var h = Home(i, pos, 0);
                    if (up) { float u = ph / sw, e = Ease(u); var to = h + vel * ((1 - u) * sw * T + duty * T * .5f); to.y = G(to, pos.y); if (q.from == Vector3.zero) q.from = q.p; var c = Vector3.Lerp(q.from, to, e); c.y += (.07f + .05f * k + .13f * run) * Mathf.Sin(Mathf.PI * Mathf.Pow(u, .8f)); q.p = c; q.yaw = Mathf.LerpAngle(q.yaw0, yaw, e); q.pitch = u < .35f ? Mathf.Lerp(34 + 20 * run, 40 + 24 * run, u / .35f) * k : Mathf.Lerp(40 + 24 * run, -16 + 10 * run, Ease((u - .35f) / .65f)) * k; }
                    else { float u = (ph - sw) / duty; q.pitch = (u < .16f ? Mathf.Lerp(-16 + 10 * run, 0, u / .16f) : u > .6f ? Mathf.Lerp(0, 34 + 20 * run, Ease((u - .6f) / .4f)) : 0) * k; var d = q.p - h; d.y = 0; float far = stride * .62f; if (d.magnitude > far) { d = d.normalized * far; q.p = new Vector3(h.x + d.x, q.p.y, h.z + d.z); } }
                }
            }
            else for (int i = 0; i < 2; i++)
            {
                // standing: a foot that is out of place takes one small step, one foot after the other
                var q = f[i]; var h = Home(i, pos, kneel); h.y = G(h, pos.y); var o = f[1 - i]; if (q.up) { q.up = false; q.from = q.p; q.yaw0 = q.yaw; q.t = 0; } var d = q.p - h; d.y = 0;
                if (q.t >= 1 && o.t >= .75f && (d.magnitude > (kneel > .01f ? .05f : .11f) || Mathf.Abs(Mathf.DeltaAngle(q.yaw, yaw)) > 24)) { q.t = 0; q.from = q.p; q.yaw0 = q.yaw; }
                if (q.t < 1) { q.t = Mathf.Min(1, q.t + dt / .30f); float e = Ease(q.t); q.p = Vector3.Lerp(q.from, h, e) + Vector3.up * .07f * Mathf.Sin(Mathf.PI * q.t); q.yaw = Mathf.LerpAngle(q.yaw0, yaw, e); } else q.p.y = Mathf.Lerp(q.p.y, G(q.p, pos.y), dt * 12);
                q.pitch = Mathf.Lerp(q.pitch, q.t < 1 ? 16 * Mathf.Sin(Mathf.PI * q.t) : i == 1 ? 52 * kneel : 0, 1 - Mathf.Exp(-dt * 14)); if (sp < .05f && kneel <= 0) cycle = 0;
            }
            // the hips come down until both feet can reach the sand
            float low = 0; for (int i = 0; i < 2; i++) { var a = AnkleOf(i); var hip = pos + Quaternion.Euler(0, yaw, 0) * new Vector3(i == 0 ? -.11f : .11f, Hip, 0); float hx = new Vector2(a.x - hip.x, a.z - hip.z).magnitude, max = Thigh + Shin - .006f; low = Mathf.Max(low, hip.y - (a.y + Mathf.Sqrt(Mathf.Max(.02f, max * max - hx * hx)))); }
            float bob = Mathf.Cos(cycle * 12.566f + .6f) * (.014f + .016f * run) * k; drop = Mathf.Lerp(drop, Mathf.Max(Mathf.Min(low, .34f), .022f + .035f * run + .40f * kneel), 1 - Mathf.Exp(-dt * (low > drop ? 30 : 10))) ; hipBob = bob;
        }
        float hipBob; public float Down => Mathf.Max(0, drop + hipBob - Mathf.Min(0, land.x.y));
        /// <summary>The ankle: the foot rolls over its toes or its heel.</summary>
        public Vector3 AnkleOf(int i) { var q = f[i]; float a = q.pitch * Mathf.Deg2Rad, r = q.pitch > 0 ? .15f : -.10f; return q.p + Quaternion.Euler(0, q.yaw, 0) * new Vector3(0, Ankle * Mathf.Cos(a) + r * Mathf.Sin(a), r - r * Mathf.Cos(a) + Ankle * Mathf.Sin(a)); }
        public Quaternion FootRot(int i) => Quaternion.Euler(f[i].pitch, f[i].yaw, 0);

        /// <summary>Bends a leg so that the ankle reaches a point, the knee to the front. Gives back how far it missed.</summary>
        public static float Bend(Transform leg, Transform shin, Transform foot, Vector3 to, Quaternion sole, Vector3 fwd)
        {
            var s = leg.position; var d = to - s; float l = Mathf.Clamp(d.magnitude, .2f, Thigh + Shin - .002f); d = d.normalized; float x = (Thigh * Thigh - Shin * Shin + l * l) / (2 * l), h = Mathf.Sqrt(Mathf.Max(0, Thigh * Thigh - x * x)); var side = Vector3.ProjectOnPlane(fwd, d).normalized; var kn = s + d * x + side * h; var an = s + d * l;
            leg.rotation = Along(s - kn, fwd); shin.rotation = Along(shin.position - an, fwd); foot.rotation = sole; return Vector3.Distance(foot.position, to);
        }
        static Quaternion Along(Vector3 up, Vector3 fwd) { up = up.normalized; var f = Vector3.ProjectOnPlane(fwd, up); if (f.sqrMagnitude < 1e-4f) f = Vector3.ProjectOnPlane(Vector3.up, up); return Quaternion.LookRotation(f, up); }
    }
}
