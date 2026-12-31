using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering;
namespace SandBarons
{
    /// <summary>0.18: sand flows along the belts as one stream, thick where much comes and thin where little does.</summary>
    public partial class Views
    {
        const int Batch = 200; static Mesh strip; static Material stream; static readonly int[] FlowId = { Shader.PropertyToID("_Bend"), Shader.PropertyToID("_Slope"), Shader.PropertyToID("_FD"), Shader.PropertyToID("_FE"), Shader.PropertyToID("_FR"), Shader.PropertyToID("_FB") };
        readonly List<Matrix4x4> flowM = new List<Matrix4x4>(); readonly List<Vector4>[] flowV = { new List<Vector4>(), new List<Vector4>(), new List<Vector4>(), new List<Vector4>(), new List<Vector4>(), new List<Vector4>() }; readonly Matrix4x4[] flowBuf = new Matrix4x4[Batch]; readonly Vector4[] vecBuf = new Vector4[Batch]; MaterialPropertyBlock flowB; int flowStep; public int Flowing;
        static Mesh Strip() { const int X = 10, Z = 20; var v = new List<Vector3>(); var t = new List<int>(); for (int j = 0; j <= Z; j++) for (int i = 0; i <= X; i++) { float x = i * 2f / X - 1; v.Add(new Vector3(Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), .8f), .4f, j / (float)Z - .5f)); } for (int j = 0; j < Z; j++) for (int i = 0; i < X; i++) { int a = j * (X + 1) + i; t.Add(a); t.Add(a + X + 1); t.Add(a + 1); t.Add(a + 1); t.Add(a + X + 1); t.Add(a + X + 2); } var m = new Mesh { name = "stream" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.bounds = new Bounds(new Vector3(0, .3f, 0), new Vector3(1.4f, 2.4f, 1.4f)); return m; }
        readonly float[] fd = new float[5], fr = new float[5], fb = new float[5];
        void Pour(Building o, float from)
        {
            for (int k = 0; k < 4; k++)
            {
                int it = (int)o.slot[k]; if (it == 0) continue; bool mv = (o.moved & 1 << k) != 0; float s = from + (k + .5f) / 4, much = it == 3 ? .8f : 1; if (k == 1 && mv && (o.moved & 48) != 0) much *= beltFrac * beltFrac; else if (mv) s -= .25f * (1 - beltFrac);
                for (int i = 0; i < 5; i++) { float d = (i * .25f - s) / .34f; if (d > 2.2f || d < -2.2f) continue; d = much * Mathf.Exp(-d * d); fd[i] += d; if (it == 2) fr[i] += d; else if (it == 3) fb[i] += d; }
            }
        }
        /// <summary>The belt that hands its loads on to this one from behind.</summary>
        Building Before(BView v) { if (v.beforeAt != w.layout) { v.beforeAt = w.layout; var o = v.b; int d = v.shape.turn == 0 ? (o.rot + 2) & 3 : v.shape.turn < 0 ? (o.rot + 3) & 3 : (o.rot + 1) & 3; var n = w.At(o.x + World.DX(d), o.z + World.DZ(d)); v.before = n != null && n.kind == BKind.Belt && World.Feeds(n, o.x, o.z, d + 2) ? n.id : 0; n = w.At(o.x + World.DX(o.rot), o.z + World.DZ(o.rot)); v.after = n != null && n.kind == BKind.Belt && n.rot == o.rot ? n.id : n != null && n.kind == BKind.Belt && n.rot != ((o.rot + 2) & 3) && b.TryGetValue(n.id, out var q) && q.shape.turn != 0 ? n.id : 0; } return v.before != 0 && w.byId.TryGetValue(v.before, out var r) ? r : null; }
        void Belt(BView v, Vector3 cam)
        {
            var o = v.b; bool any = false; foreach (var s in o.slot) if (s != Item.None) any = true; if (stepped) { if (!any) v.phase = flowStep; else if (o.moved != 0) v.phase++; } float far = (v.m.transform.position - cam).sqrMagnitude; if (far > 8100) return; var q = v.shape;
            var back = Before(v); if (!any && (back == null || back.slot[3] == Item.None)) { bool near = v.after != 0 && w.byId.TryGetValue(v.after, out var f0) && f0.slot[0] != Item.None; if (!near) return; }
            for (int i = 0; i < 5; i++) fd[i] = fr[i] = fb[i] = 0; Pour(o, 0); if (back != null) Pour(back, -1); if (v.after != 0 && w.byId.TryGetValue(v.after, out var next)) Pour(next, 1);
            for (int i = 0; i < 5; i++) if (fd[i] > .001f) { fr[i] /= fd[i]; fb[i] /= fd[i]; } if (!q.fed) fd[0] = 0; if (q.ends) fd[4] = 0; var L = v.m.transform.localToWorldMatrix;
            flowM.Add(L); flowV[0].Add(new Vector4(q.h0, q.h1, q.turn, 1)); flowV[1].Add(new Vector4(q.m0, q.m1, q.lift, 1)); flowV[2].Add(new Vector4(fd[0], fd[1], fd[2], fd[3])); flowV[3].Add(new Vector4(fd[4], ((v.phase & 255) - (o.moved != 0 ? 1 - beltFrac : 0)) * .25f, fr[4], fb[4])); flowV[4].Add(new Vector4(fr[0], fr[1], fr[2], fr[3])); flowV[5].Add(new Vector4(fb[0], fb[1], fb[2], fb[3]));
            if ((o.moved & 2) != 0 && (o.moved & 48) != 0 && far < 1600) { int it = (int)o.slot[1], side = (o.moved & 16) != 0 ? -1 : 1; float t = beltFrac; if (it != 0) inst[it].Add(L * Matrix4x4.TRS(new Vector3(Mathf.Lerp(side * .62f, side * .08f, t), q.H(.42f) + .355f - .05f * t * t, Mathf.Lerp(-.05f, -.12f, t)), Quaternion.Euler(0, o.id * 37 % 360, 0), new Vector3(.9f, .9f * (1 - .5f * t), .9f))); }   // from a side line
        }
        void Streams()
        {
            Flowing = flowM.Count; if (stepped) flowStep++; if (Flowing == 0) return; if (!strip) strip = Strip(); if (!stream) { stream = new Material(Resources.Load<Shader>("Shaders/Stream")) { enableInstancing = true }; stream.SetTexture("_Sand", Mats.Tex("sand_diff")); stream.SetTexture("_SandN", Mats.Tex("sand_nor")); } if (flowB == null) flowB = new MaterialPropertyBlock();
            for (int k = 0; k < flowM.Count; k += Batch) { int n = Mathf.Min(Batch, flowM.Count - k); flowM.CopyTo(k, flowBuf, 0, n); for (int j = 0; j < 6; j++) { flowV[j].CopyTo(k, vecBuf, 0, n); flowB.SetVectorArray(FlowId[j], vecBuf); } Graphics.DrawMeshInstanced(strip, 0, stream, flowBuf, n, flowB, PostFx.quality > 0 ? ShadowCastingMode.On : ShadowCastingMode.Off, true); }
            flowM.Clear(); foreach (var l in flowV) l.Clear();
        }
    }
}
