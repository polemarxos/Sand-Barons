using System; using System.Collections.Generic;
namespace SandBarons
{
    /// <summary>A dune whose foot is dug away: it cracks, and then a whole side of it comes down. No sand is made or lost.</summary>
    public class Slide { public int id; public float x, z, dx, dz, t; public bool runs; public const float Warn = 3.2f, Last = 7f, R = 13; }
    public partial class World
    {
        public readonly List<Slide> slides = new List<Slide>(); float strain, strainX, strainZ, calmT, watchT; readonly Dictionary<int, float> before = new Dictionary<int, float>();
        /// <summary>Is there a wall of sand over this spot? Gives how high, and the way it would come down.</summary>
        public float Over(float x, float z, out float dx, out float dz)
        {
            float h = f.Height(x, z), best = 0; dx = dz = 0; for (int k = 0; k < 16; k++) { float c = (float)Math.Cos(k * .3927), s = (float)Math.Sin(k * .3927), X = x + c * 9.5f, Z = z + s * 9.5f; if (Math.Abs(X) > 150 || Math.Abs(Z) > 150) continue; float d = f.Height(X, Z) - h; if (d <= best || f.Height(X, Z) - f.Rock(X, Z) < 2.2f) continue; best = d; dx = -c; dz = -s; } return best;
        }
        /// <summary>Somebody took sand here by hand, by blade or by blast.</summary>
        void Undermine(float x, float z, float vol)
        {
            if (calmT > 0 || slides.Count > 0 || !Wilds || Tent && Dist(x, z, TentX, TentZ) < 17) return; float o = Over(x, z, out float dx, out float dz); if (o < 4.4f) return; if (Dist(x, z, strainX, strainZ) > 7) { strain = 0; strainX = x; strainZ = z; }
            strain += vol * (.4f + (o - 4.4f)); if (strain > 5) Slip(x, z, dx, dz);
        }
        public Slide Slip(float x, float z, float dx, float dz) { strain = 0; calmT = 150; var s = new Slide { id = nextId++, x = x - dx * 9, z = z - dz * 9, dx = dx, dz = dz }; slides.Add(s); E(EvKind.SlideWarn, s.x, f.Height(s.x, s.z), s.z, s.id, (int)(Math.Atan2(dx, dz) * 1000)); return s; }
        void RunSlides(float dt)
        {
            calmT -= dt; for (int i = slides.Count - 1; i >= 0; i--)
            {
                var s = slides[i]; s.t += dt; if (!s.runs) { if (s.t < Slide.Warn) continue; s.runs = true; before.Clear(); foreach (var b in list) if (Dist(b.CX, b.CZ, s.x, s.z) < Slide.R + 14) before[b.id] = f.Height(b.CX, b.CZ); E(EvKind.SlideGo, s.x, f.Height(s.x, s.z), s.z, s.id, (int)(Math.Atan2(s.dx, s.dz) * 1000)); }
                bool over = s.t > Slide.Warn + Slide.Last; f.Slip(s.x, s.z, over ? 0 : Slide.R, s.dx, s.dz); if (!over) { f.Relax(9000); f.Relax(9000); f.Relax(9000); } watchT -= dt; if (watchT < 0 || over) { watchT = .4f; foreach (var b in list) if (before.TryGetValue(b.id, out float was) && Fills(b.kind) && b.silt < .7f && Ring(b) - was > .7f) { b.silt = Math.Max(b.silt, .7f); b.sent = -1; } } if (over) slides.RemoveAt(i);
            }
        }
        public static Slide SlideOf(Ev e) { float a = e.b / 1000f; return new Slide { id = e.a, x = e.x, z = e.z, dx = (float)Math.Sin(a), dz = (float)Math.Cos(a) }; }
        /// <summary>For the other players: only the clock of a slide runs here, the sand comes from the host.</summary>
        public void ShowSlides(float dt) { for (int i = slides.Count - 1; i >= 0; i--) { slides[i].t += dt; if (slides[i].t > Slide.Warn + Slide.Last) slides.RemoveAt(i); } }
        float Ring(Building b) { float h = 0, r = Math.Max(b.W, b.D) * .5f + 1.2f; for (int k = 0; k < 8; k++) h = Math.Max(h, f.Height(b.CX + (float)Math.Cos(k * .785) * r, b.CZ + (float)Math.Sin(k * .785) * r)); return h; }
        /// <summary>How hard moving sand drags at somebody here, 0 to 1, and which way.</summary>
        public float Drag(float x, float z, out float dx, out float dz) { dx = dz = 0; foreach (var s in slides) { if (!s.runs) continue; float a = (x - s.x) * s.dx + (z - s.z) * s.dz, b = Math.Abs((x - s.x) * s.dz - (z - s.z) * s.dx); if (b > Slide.R || a < -Slide.R || a > Slide.R + 9) continue; dx = s.dx; dz = s.dz; return Math.Min(1, (Slide.R - b) / 4) * Math.Min(1, (Slide.Warn + Slide.Last - s.t) / 2); } return 0; }
    }
}
