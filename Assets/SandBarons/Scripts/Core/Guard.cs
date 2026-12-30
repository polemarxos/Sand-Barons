using System;
namespace SandBarons
{
    /// <summary>Wild worms and what shoots at them.</summary>
    public partial class World
    {
        /// <summary>From before 0.17: the mother of the worms was beaten here, so no wild worm comes.</summary>
        public bool calm;
        /// <summary>Hurts a wild worm.</summary>
        void Damage(Worm w, int d) { if (w.st != WormState.Raid) return; w.hp = Math.Max(0, w.hp - d); if (w.hp > 0) return; long v = (long)(1500 * Deal); money += v; Earn(v); Scare(w, 2); }
        void RunGun(Building b, float dt, float pr)
        {
            b.on = false; b.work = Math.Max(0, b.work - dt * Math.Max(.3f, pr) * Pace(b)); if (pr <= 0) return; float bd = Rules.HarpoonReach; Worm t = null; foreach (var w in worms) { if (!w.wild || w.st != WormState.Raid) continue; float d = Dist(w.x, w.z, b.CX, b.CZ); if (d < bd && w.y > f.Height(w.x, w.z) - 1.2f) { bd = d; t = w; } } if (t == null) { GunBeast(b, dt); return; }
            b.on = true; b.turn = (int)((Math.Atan2(t.x - b.CX, t.z - b.CZ) * 180 / Math.PI + 360) % 360); if (b.work > 0) return; b.work = Rules.HarpoonTime; E(EvKind.Shot, t.x, t.y + 1, t.z, b.id, t.id); Damage(t, Rules.HarpoonHit);
        }
    }
}
