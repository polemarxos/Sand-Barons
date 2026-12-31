// How cars, the truck and the bulldozer move. Tests: Tools/CoreTest/New6.cs, New9.cs, Real.cs
using System; using System.Numerics;
namespace SandBarons
{
    /// <summary>The body of a vehicle: weight, springs, tyres or tracks that grip and slip, knocks against solid things. Its middle is the centre of mass; the model stands at "Origin".</summary>
    public class Rig
    {
        public class Foot { public Vector3 at; public float comp, spin, om, load, slip, vel, side, drop; public bool ground, front, rear; public Vector3 point; }
        public readonly VKind kind; public Vector3 p, v, w; public Quaternion q = Quaternion.Identity; public readonly Foot[] feet; public float gas, turn, drag, steer, trackL, trackR; public bool brake, asleep, idle; public float power = 1, hold = 1, mud;
        public Func<float, float, float, float> ground; public Func<Vector3, bool> inside; public float hit; public Vector3 hitAt; public float Mass => kind == VKind.Buggy ? 1150 : Six ? 4600 : 9000;
        readonly Vector3 com, inertia; readonly float k, c, rest, rad; readonly Vector3[] hull; float calm, over, pedal, high; /// <summary>How hard it came down, until somebody has seen it.</summary>
        public float land; public const float Step = 1 / 240f, G = 9.81f; public static readonly float[] SteerMax = { .56f, 0, .50f, 0, 0, .56f }; /// <summary>The truck and what is built on its frame.</summary>
        bool Six => kind == VKind.Truck || kind == VKind.Sweeper;
        public Rig(VKind kind)
        {
            this.kind = kind; bool b = kind != VKind.Dozer, tr = Six; com = tr ? new Vector3(0, .85f, .1f) : b ? new Vector3(0, .42f, .02f) : new Vector3(0, .62f, 0); inertia = tr ? new Vector3(11500, 12500, 3600) : b ? new Vector3(1050, 1250, 560) : new Vector3(11500, 15500, 8200); rad = tr ? .56f : b ? .46f : .03f; k = tr ? 62000 : b ? 13500 : 92000; c = tr ? 6200 : b ? 1550 : 12500; rest = tr ? .32f : b ? .44f : .26f; float sag = Mass * G / (tr ? 6 : b ? 4 : 8) / k;
            // where the spring starts, so that the wheels stand where the model has them
            feet = new Foot[tr ? 6 : b ? 4 : 8]; for (int i = 0; i < feet.Length; i++) { var a = tr ? new Vector3(i % 2 == 0 ? -1.02f : 1.02f, .56f, i < 2 ? 2.15f : i < 4 ? -1.15f : -2.40f) : b ? new Vector3(i % 2 == 0 ? -1.02f : 1.02f, .46f, i < 2 ? 1.25f : -1.2f) : new Vector3(i < 4 ? -1.08f : 1.08f, .03f, -1.45f + .95f * (i % 4)); a.Y += rest - sag; feet[i] = new Foot { at = a - com, front = b && i < 2, rear = b && i > 1 }; }
            hull = tr ? new[] { V(-1.1f, .75f, 3.05f), V(-.4f, .75f, 3.1f), V(.4f, .75f, 3.1f), V(1.1f, .75f, 3.05f), V(-1.25f, .8f, 2f), V(1.25f, .8f, 2f), V(-1.25f, .9f, 0), V(1.25f, .9f, 0), V(-1.3f, 1f, -1.6f), V(1.3f, 1f, -1.6f), V(-1.25f, .95f, -3.1f), V(-.4f, .95f, -3.15f), V(.4f, .95f, -3.15f), V(1.25f, .95f, -3.1f), V(-1f, 2.5f, 1.7f), V(1f, 2.5f, 1.7f), V(-1f, 2.5f, .5f), V(1f, 2.5f, .5f), V(-1.25f, 1.9f, -3f), V(1.25f, 1.9f, -3f) } : b ? new[] { V(-.75f, .55f, 1.85f), V(.75f, .55f, 1.85f), V(-.38f, .55f, 1.88f), V(.38f, .55f, 1.88f), V(-1.2f, .5f, 1.6f), V(1.2f, .5f, 1.6f), V(0, .6f, 1.9f), V(-1.2f, .5f, 1.25f), V(1.2f, .5f, 1.25f), V(-.75f, .7f, 0), V(.75f, .7f, 0), V(-1.2f, .5f, -1.2f), V(1.2f, .5f, -1.2f), V(-.6f, .7f, -1.75f), V(.6f, .7f, -1.75f), V(0, .8f, -1.8f), V(-.5f, 1.95f, .1f), V(.5f, 1.95f, .1f), V(-.5f, 1.95f, -.75f), V(.5f, 1.95f, -.75f) }
                : new[] { V(-1.8f, .7f, 2.35f), V(-1.35f, .7f, 2.35f), V(-.9f, .7f, 2.35f), V(-.45f, .7f, 2.35f), V(0, .7f, 2.35f), V(.45f, .7f, 2.35f), V(.9f, .7f, 2.35f), V(1.35f, .7f, 2.35f), V(1.8f, .7f, 2.35f), V(-1.4f, .6f, 1.2f), V(1.4f, .6f, 1.2f), V(-1.4f, .6f, 0), V(1.4f, .6f, 0), V(-1.4f, .6f, -1.75f), V(0, .8f, -1.75f), V(1.4f, .6f, -1.75f), V(-.7f, 2.5f, .05f), V(.7f, 2.5f, .05f), V(-.7f, 2.5f, -1.15f), V(.7f, 2.5f, -1.15f) };
        }
        Vector3 V(float x, float y, float z) => new Vector3(x, y, z) - com;
        public Vector3 Origin => p - Turn(com); public Vector3 Turn(Vector3 a) => Vector3.Transform(a, q); public Vector3 Fwd => Turn(Vector3.UnitZ); public Vector3 Up => Turn(Vector3.UnitY); public float Speed => Vector3.Dot(v, Fwd);
        public float Yaw { get { var f = Fwd; return (float)(Math.Atan2(f.X, f.Z) * 180 / Math.PI); } }
        /// <summary>Degrees: nose down is plus, like Unity's x angle. Roll like Unity's z angle.</summary>
        public float Pitch => (float)(Math.Asin(Math.Max(-1, Math.Min(1, -Fwd.Y))) * 180 / Math.PI);
        public float Roll { get { var f = Fwd; var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, f)); var up = Vector3.Cross(f, side); var r = Turn(Vector3.UnitX); return (float)(Math.Atan2(Vector3.Dot(r, up), Vector3.Dot(r, side)) * 180 / Math.PI); } }
        public static Quaternion Look(float yaw, float pitch, float roll) { const float d = (float)Math.PI / 180; return Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw * d) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, pitch * d) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, roll * d); }
        public void Place(float x, float y, float z, float yaw, float pitch, float roll, float speed) { q = Look(yaw, pitch, roll); p = new Vector3(x, y, z) + Turn(com); v = Fwd * speed; w = Vector3.Zero; asleep = false; calm = 0; foreach (var f in feet) { f.om = speed / Math.Max(rad, .1f); f.comp = 0; } trackL = trackR = speed; }

        public Vector3[] Hull => hull; public Vector3 Ahead => Origin + (asleep ? Vector3.Zero : v * bank); /// <summary>How high a wheel's axle stands in the model.</summary>
        public float Axle(int i) => feet[i].at.Y + com.Y - feet[i].drop;
        float bank; public void Run(float dt) { bank = Math.Min(bank + dt, .12f); while (bank >= Step) { bank -= Step; One(Step); } }
        Vector3 F, T; void Push(Vector3 f, Vector3 at) { F += f; T += Vector3.Cross(at - p, f); }
        public Vector3 VelAt(Vector3 a) => v + Vector3.Cross(w, a - p);
        Vector3 Spin(Vector3 t) { var l = Vector3.Transform(t, Quaternion.Conjugate(q)); return Turn(new Vector3(l.X / inertia.X, l.Y / inertia.Y, l.Z / inertia.Z)); }

        void One(float dt)
        {
            if (asleep) return; bool b = kind != VKind.Dozer, tr6 = Six; float big = Six ? 3.6f : 1; F = new Vector3(0, -Mass * G, 0); T = Vector3.Zero; Vector3 up = Up, fwd = Fwd; float sp = Speed, va = Math.Abs(sp); int on = 0;
            float want = b ? turn * SteerMax[(int)kind] / (1 + va * .085f) : 0; float sr = (big > 1 ? 1.0f : 1.6f) * dt; steer += Math.Max(-sr, Math.Min(sr, want - steer)); float pr0 = (Math.Abs(gas) < Math.Abs(pedal) ? 5 : big > 1 || !b ? 1.4f : 2.4f) * dt; pedal += Math.Max(-pr0, Math.Min(pr0, gas - pedal)); float g = gas == 0 ? 0 : pedal; bool stop = brake || idle; if (g * sp < 0 && va > .7f) { stop = true; g = 0; } if (g == 0 && !stop && va < 1.2f) stop = true;
            if (!b) { float max = Rules.VSpeed[1] * (.4f + .6f * power) * (g < 0 ? .6f : 1) * Math.Max(.12f, 1 - drag / (72000f * power)), a = 2.4f * dt, l = g * max + turn * 1.6f, r = g * max - turn * 1.6f;   // it swings round slowly, like nine tonnes do
                trackL += Math.Max(-a, Math.Min(a, l - trackL)); trackR += Math.Max(-a, Math.Min(a, r - trackR)); }
            for (int i = 0; i < feet.Length; i++)
            {
                var f = feet[i]; var m = p + Turn(f.at); float top = rest + rad, t = top; for (int n = 0; n < 2; n++) { var e = m - up * t; float gy = ground(e.X, e.Z, m.Y + .1f); if (n == 1) { float l = b ? rad * .85f : .42f; gy = gy * .5f + (ground(e.X + fwd.X * l, e.Z + fwd.Z * l, m.Y + .1f) + ground(e.X - fwd.X * l, e.Z - fwd.Z * l, m.Y + .1f)) * .25f; } /* a tyre lies over small bumps, a track even more */ t += (e.Y - gy) / Math.Max(.35f, up.Y); t = Math.Max(-.2f, Math.Min(top + .01f, t)); }
                float comp = top - t, cv = (comp - f.comp) / dt; f.comp = comp; f.drop = Math.Max(0, t) - rad; f.point = m - up * t; f.ground = comp > 0 && up.Y > .2f; if (!f.ground) { f.load = 0; f.slip = 0; if (b) f.om += ((stop && !(brake && f.front) ? 0 : g * (big > 1 ? 24 : 46)) - f.om) * Math.Min(1, dt * (g != 0 ? 5 : 1)); f.spin += f.om * dt; continue; }
                on++; float x = f.point.X, z = f.point.Z, y = m.Y + .1f; const float s = .3f; var nr = Vector3.Normalize(new Vector3(ground(x - s, z, y) - ground(x + s, z, y), 2 * s, ground(x, z - s, y) - ground(x, z + s, y))); if (nr.Y < .55f) nr = Vector3.Normalize(new Vector3(nr.X * .6f, .55f, nr.Z * .6f));
                float N = Math.Max(0, k * comp + c * (cv < 0 ? 2.8f : 1) * Math.Max(-3, Math.Min(2.2f, cv)));   // it gives way easily and comes back slowly
                if (comp > rest * .85f) N += (comp - rest * .85f) * k * 2.6f; N = Math.Min(N, Mass * G * (tr6 ? .7f : b ? .85f : .5f)); f.load = N;
                var hd = f.front ? fwd * (float)Math.Cos(steer) + Turn(Vector3.UnitX) * (float)Math.Sin(steer) : fwd; hd = Vector3.Normalize(hd - nr * Vector3.Dot(hd, nr)); var sd = Vector3.Cross(nr, hd); var vp = VelAt(f.point); float vl = Vector3.Dot(vp, hd), vs = Vector3.Dot(vp, sd), sc = (idle && va < 1 ? .11f : .22f) + .13f * va, mu = (idle ? 1.12f : b ? .96f : .92f) * hold, belt = b ? f.om * rad : i < 4 ? trackL : trackR; f.vel = vl; f.side = vs;
                float sx = (vl - belt) / sc, sy = vs / sc * (b ? 1 : .7f), mag = (float)Math.Sqrt(sx * sx + sy * sy), grip = mag < 1 ? 2 - mag : (1 - .2f * Math.Min(1, (mag - 1) / 6)) / mag; float fx = -mu * N * grip * sx, fy = -mu * N * grip * sy; f.slip = (float)Math.Sqrt((vl - belt) * (vl - belt) + vs * vs);
                if (b)
                {
                    // engine: pulls hard from standing, then what the power gives; sand drags on every wheel
                    float pull = g == 0 ? 0 : g > 0 ? (big > 1 ? Math.Min(3500 * power, 42000 * power / Math.Max(1, Math.Abs(belt))) : Math.Min(2050 * power, 18500 * power / Math.Max(1, Math.Abs(belt)))) : sp > -6 ? -1100 * big : 0; float I = 1.5f * big, K = mu * N * 2 / sc * rad * rad, tq = pull * rad - fx * rad; float om = f.om + dt * tq / I / (1 + dt * K / I); bool hold = stop && !(brake && !idle && f.front); if (hold) { float d = 1100 * big * dt / I; om = Math.Abs(om) < d ? 0 : om - Math.Sign(om) * d; } f.om = Math.Max(-60, Math.Min(60, om));
                }
                f.spin += (b ? f.om : belt) * dt; Push(nr * N + hd * (fx - Math.Sign(vl) * Math.Min(1, Math.Abs(vl) * 3) * N * (b ? .055f : .03f) / hold) + sd * fy, f.point);
            }
            Push(-v * (b ? 6.2f * big * big / power * v.Length() : 60 * v.Length()) , p); if (mud > 0) Push(new Vector3(-v.X, 0, -v.Z) * Mass * mud * 1.7f, p); if (drag > 0 && sp > .02f) Push(-fwd * Math.Min(drag, sp * 90000), p + fwd * 2.2f - up * .5f);
            // it holds on to the sand: the faster, the more, and what flies comes down soon
            { if (on > 0) Push(-up * Mass * Math.Min(!b || big > 1 ? 3 : 7, va * .55f) * (on / (float)feet.Length), p); F.Y -= Mass * 10 * (1 - on / (float)feet.Length); if (on == 0) high += dt; else { if (high > .16f) land = Math.Max(land, -v.Y); high = 0; } }
            // the body itself against the ground
            foreach (var h in hull) { var a = p + Turn(h); float gy = ground(a.X, a.Z, a.Y + .8f), d = gy - a.Y; if (d <= 0) continue; var va2 = VelAt(a); float N = Math.Min(Mass * (b ? 26 : 34), d * Mass * 60) - va2.Y * Mass * 2.2f; if (N <= 0) continue; var ta = new Vector3(va2.X, 0, va2.Z); float tl = ta.Length(); Push(new Vector3(0, N, 0) - (tl > .01f ? ta / tl * N * .5f * Math.Min(1, tl * 2) : Vector3.Zero), a); }
            v += F / Mass * dt; w += Spin(T) * dt; w *= 1 - dt * (on > 0 ? .9f : 1.6f); { var pr = w - up * Vector3.Dot(w, up); w -= pr * Math.Min(1, dt * (on > 0 ? 4.5f : 2.0f)); } if (on > 1) { var tilt = Vector3.Cross(up, Vector3.UnitY); w += tilt * dt * 2.6f; } else if (on == 0) w += Vector3.Cross(up, Vector3.UnitY) * dt * 5;
            // on its back: it is put on its wheels again
            over = up.Y < .3f && v.Length() < 2 ? over + dt : 0; if (over > 1.6f) { var o = Origin; Place(o.X, Math.Max(o.Y, ground(o.X, o.Z, o.Y + 3)) + .5f, o.Z, Yaw, 0, 0, 0); over = 0; }
            p += v * dt; float wl = w.Length(); if (wl > 7) { w *= 7 / wl; wl = 7; } if (wl > 1e-5f) q = Quaternion.Normalize(Quaternion.CreateFromAxisAngle(w / wl, wl * dt) * q); if (inside != null) Knock();
            if (idle && on == feet.Length && v.LengthSquared() < .012f && wl < .08f) { calm += dt; if (calm > .7f) { asleep = true; v = w = Vector3.Zero; foreach (var f in feet) f.om = 0; } } else calm = 0;
        }
        /// <summary>Walls, machines, rocks and other cars: the nearest way out, a bounce and a scrape.</summary>
        void Knock()
        {
            foreach (var h in hull)
            {
                var a = p + Turn(h); if (!inside(a)) continue; var n = Vector3.Zero; for (int i = 0; i < 12; i++) { float an = i * .5236f; var d = new Vector3((float)Math.Cos(an), 0, (float)Math.Sin(an)); if (!inside(a + d * .3f)) n += d; if (!inside(a + d * .7f)) n += d * .5f; } if (n.LengthSquared() < .01f) { n = p - a; n.Y = 0; } if (n.LengthSquared() < 1e-6f) n = Vector3.UnitX; n = Vector3.Normalize(n);
                Bump(a, n, Vector3.Zero, 1e9f); for (int i = 0; i < 6 && inside(p + Turn(h)); i++) p += n * .02f;
            }
        }
        /// <summary>One knock at a point; n points away from what was hit, "ov" is how fast that moves, "om" its weight.</summary>
        public void Bump(Vector3 a, Vector3 n, Vector3 ov, float om)
        {
            asleep = false; var r = a - p; var rv = VelAt(a) - ov; float vn = Vector3.Dot(rv, n); if (vn >= 0) return; float inv = 1 / Mass + 1 / om + Vector3.Dot(Vector3.Cross(Spin(Vector3.Cross(r, n)), r), n), j = -(vn < -1.5f ? 1.22f : 1) * vn / inv; var J = n * j; var tan = rv - n * vn; float tl = tan.Length(); if (tl > .02f) J -= tan / tl * Math.Min(j * .35f, tl / inv); v += J / Mass; w += Spin(Vector3.Cross(r, J)); if (-vn > hit) { hit = -vn; hitAt = a; }
        }
    }
}
