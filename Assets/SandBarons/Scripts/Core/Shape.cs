using System; using System.Collections.Generic;
namespace SandBarons
{
    /// <summary>What a model fills, in small columns: made from its own triangles, so you walk under an arch and bump into its legs.</summary>
    public class Shape
    {
        public const float Cell = .2f, Slice = .125f; public float x0, y0, z0, radius, top; public int nx, nz; public ulong[] col, wide;
        readonly List<float> pts = new List<float>();
        public void Add(float ax, float ay, float az, float bx, float by, float bz, float cx, float cy, float cz)
        {
            float L(float a, float b, float c) => (float)Math.Sqrt(a * a + b * b + c * c); float m = Math.Max(L(bx - ax, by - ay, bz - az), Math.Max(L(cx - ax, cy - ay, cz - az), L(cx - bx, cy - by, cz - bz))); int n = Math.Max(1, (int)Math.Ceiling(m / .11f));
            for (int i = 0; i <= n; i++) for (int j = 0; j <= n - i; j++) { float u = i / (float)n, v = j / (float)n, t = 1 - u - v; pts.Add(ax * t + bx * u + cx * v); pts.Add(ay * t + by * u + cy * v); pts.Add(az * t + bz * u + cz * v); }
        }
        public Shape Done()
        {
            if (pts.Count == 0) { nx = nz = 0; col = wide = new ulong[0]; return this; } float X = -1e9f, Z = -1e9f; x0 = y0 = z0 = 1e9f; top = -1e9f; for (int i = 0; i < pts.Count; i += 3) { x0 = Math.Min(x0, pts[i]); X = Math.Max(X, pts[i]); y0 = Math.Min(y0, pts[i + 1]); top = Math.Max(top, pts[i + 1]); z0 = Math.Min(z0, pts[i + 2]); Z = Math.Max(Z, pts[i + 2]); }
            y0 = Math.Max(y0, -1f); nx = (int)((X - x0) / Cell) + 1; nz = (int)((Z - z0) / Cell) + 1; col = new ulong[nx * nz]; for (int i = 0; i < pts.Count; i += 3) { int s = (int)Math.Floor((pts[i + 1] - y0) / Slice); if (s < 0 || s > 63) continue; col[(int)((pts[i + 2] - z0) / Cell) * nx + (int)((pts[i] - x0) / Cell)] |= 1ul << s; }
            radius = (float)Math.Sqrt(Math.Max(x0 * x0, X * X) + Math.Max(z0 * z0, Z * Z)); pts.Clear(); pts.TrimExcess(); Fatten(); return this;
        }
        /// <summary>The same, half a hand thicker, for the few corners of a car.</summary>
        void Fatten() { wide = new ulong[col.Length]; for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++) { ulong c = col[j * nx + i]; if (c != 0) for (int b = Math.Max(0, j - 1); b <= Math.Min(nz - 1, j + 1); b++) for (int a = Math.Max(0, i - 1); a <= Math.Min(nx - 1, i + 1); a++) wide[b * nx + a] |= c; } }
        ulong At(float x, float z, bool fat = false) { int i = (int)Math.Floor((x - x0) / Cell), j = (int)Math.Floor((z - z0) / Cell); return i < 0 || j < 0 || i >= nx || j >= nz ? 0 : (fat ? wide : col)[j * nx + i]; }
        /// <summary>Is anything there between two heights?</summary>
        public bool Hits(float x, float z, float lo, float hi, bool fat = false)
        {
            ulong c = At(x, z, fat); if (c == 0) return false; int a = (int)Math.Floor((lo - y0) / Slice), b = (int)Math.Floor((hi - y0) / Slice); if (b < 0 || a > 63) return false; a = Math.Max(0, a); b = Math.Min(63, b); ulong m = (b == 63 ? ulong.MaxValue : (1ul << (b + 1)) - 1) & ~((1ul << a) - 1); return (c & m) != 0;
        }
        /// <summary>The highest place to stand on that is not above "head".</summary>
        public float Floor(float x, float z, float head) { ulong c = At(x, z); if (c == 0) return -1e9f; int s = Math.Min(63, (int)Math.Floor((head - y0) / Slice) - 1); for (; s >= 0; s--) if ((c >> s & 1) != 0) return y0 + (s + 1) * Slice; return -1e9f; }
    }
}
