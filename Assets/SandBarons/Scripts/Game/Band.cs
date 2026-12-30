using System; using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>Four instruments. Everybody can play notes with the number keys, or let the hands play their part of a tune of our own; the clock of the desert keeps all parts together.</summary>
    public static class Song
    {
        public const int Lyra = 1, Flute = 2, Defi = 3, Lute = 4, Auto = 8; public static readonly string[] En = { "", "Lyra", "Shepherd's flute", "Frame drum", "Lute" }, El = { "", "Λύρα", "Φλογέρα", "Ντέφι", "Λαούτο" }, Mod = { "", "lyra", "flute", "defi", "lute" };
        public static readonly string[] NoteEl = { "Ρε", "Μιb", "Φα#", "Σολ", "Λα", "Σιb", "Ντο", "Ρε" }, NoteEn = { "D", "Eb", "F#", "G", "A", "Bb", "C", "D" }, HitEl = { "ντουμ", "ντουμ", "τεκ", "τεκ", "κα", "κα", "ζίλια", "ρολό" }, HitEn = { "doum", "doum", "tek", "tek", "ka", "ka", "jingle", "roll" };
        static readonly int[] semi = { 0, 1, 4, 5, 7, 8, 10, 12 }; public static float Hz(int instr, int n) => (instr == Lute ? 146.83f : instr == Flute ? 587.33f : 293.66f) * Mathf.Pow(2, semi[n & 7] / 12f);
        // eight bars of seven eighths, 3+2+2. A digit is a note, a dot holds the last one
        public const float Step = .205f; public const int Bar = 7, Steps = 56;
        const string A1 = "4.54.3.", A2 = "2.34...", A3 = "5.43.2.", A4 = "1.20...", B1 = "0.24.7.", B2 = "6.54...", B3 = "3.45432", B4 = "1.20...";
        static readonly string[] part = { "", A1 + A2 + A3 + A4 + B1 + B2 + B3 + B4, "7......" + "4..5.4." + "3......" + "0......" + "4..5.7." + "6...5.4" + "5..4.3." + "2..1.0.", "0.12.12" + "0.12.32" + "0.12.12" + "0.12333" + "0.12.12" + "0.12.32" + "0.12.12" + "0.12777", "0.24.24" + "0.24.74" + "3.53.57" + "0.24.24" + "0.24.24" + "3.63.63" + "3.53.53" + "1.30.0." };
        static readonly int[] drum = { 0, 3, 4, 6, 0, 0, 0, 7 };
        /// <summary>The note this instrument strikes at a step of the tune, or -1.</summary>
        public static int At(int instr, long step) { char c = part[instr][(int)(step % Steps)]; if (c == '.') return -1; int n = c - '0'; return instr == Defi ? drum[n] : n; }
        /// <summary>How long a note lasts, in steps.</summary>
        public static int Long(int instr, long step) { int n = 1; while (n < 7 && part[instr][(int)((step + n) % Steps)] == '.') n++; return n; }
        static readonly Dictionary<int, AudioClip> clips = new Dictionary<int, AudioClip>();
        public static AudioClip Clip(int instr, int n)
        {
            int key = instr * 16 + n; if (clips.TryGetValue(key, out var c) && c) return c; const int SR = 44100; float len = instr == Lute ? 1.7f : instr == Defi ? .55f : 1.5f, f = Hz(instr, n); int N = (int)(len * SR); var d = new float[N]; var r = new System.Random(key); float Rn() => (float)(r.NextDouble() * 2 - 1);
            if (instr == Lute) { int P = Mathf.RoundToInt(SR / f); var b = new float[P]; float lp = 0; for (int i = 0; i < P; i++) { lp += (Rn() - lp) * .55f; b[i] = lp; } float body = 0; for (int i = 0, k = 0; i < N; i++, k = (k + 1) % P) { float o = b[k], q = b[(k + 1) % P]; b[k] = (o + q) * .4982f; body += (o - body) * .35f; d[i] = o * .6f + body * .6f; } }
            else if (instr == Defi) { bool low = n < 2, tek = n < 6, ring = n >= 4; float a = 0, ph = 0; for (int i = 0; i < N; i++) { float t = i / (float)SR; if (low) { ph += (78 + 60 * Mathf.Exp(-t * 26)) / SR; d[i] = Mathf.Sin(ph * 6.2832f) * Mathf.Exp(-t * 9) + Rn() * .25f * Mathf.Exp(-t * 90); } else if (tek) { a += (Rn() - a) * .5f; d[i] = (a * Mathf.Exp(-t * 55) + .5f * Mathf.Sin(t * 6.2832f * 420) * Mathf.Exp(-t * 34)); } if (ring) { float e = n == 7 ? (t < .4f ? .5f + .5f * Mathf.Abs(Mathf.Sin(t * 60)) : Mathf.Exp(-(t - .4f) * 16)) : Mathf.Exp(-t * 16); d[i] += .30f * e * (Mathf.Sin(t * 6.2832f * 5230) + Mathf.Sin(t * 6.2832f * 6870) + Mathf.Sin(t * 6.2832f * 8120) + Rn()) * .4f; } } }
            else
            {
                float ph = 0, a = 0, b = 0; for (int i = 0; i < N; i++)
                {
                    float t = i / (float)SR, vib = 1 + (instr == Lyra ? .0065f : .005f) * Mathf.Sin(t * 6.2832f * 5.6f) * Mathf.Clamp01((t - .18f) * 4); ph += f * vib / SR; float x = ph % 1, s; if (instr == Lyra) { s = 0; for (int h = 1; h < 14 && h * f < 9000; h++) s += Mathf.Sin(ph * 6.2832f * h) / h * (h == 2 || h == 3 ? 1.25f : h > 6 ? .55f : 1); a += (Rn() - a) * .3f; s = s * .55f + a * .10f; float env = Mathf.Clamp01(t / .05f) * Mathf.Exp(-Mathf.Max(0, t - .55f) * 4.2f); b += (s - b) * .62f; d[i] = b * env * (.92f + .08f * Mathf.Sin(t * 31)); }
                    else { s = Mathf.Sin(ph * 6.2832f) + .28f * Mathf.Sin(ph * 12.566f) + .10f * Mathf.Sin(ph * 18.85f); a += (Rn() - a) * .22f; b += (a - b) * .05f; d[i] = (s + (a - b) * (.35f + 1.6f * Mathf.Exp(-t * 28))) * Mathf.Clamp01(t / .045f) * Mathf.Exp(-Mathf.Max(0, t - .65f) * 4.6f); }
                }
            }
            float pk = .001f; foreach (float v in d) pk = Mathf.Max(pk, Mathf.Abs(v)); int fade = SR / 50; for (int i = 0; i < N; i++) d[i] *= .8f / pk * Mathf.Clamp01((N - i) / (float)fade); c = AudioClip.Create("note", N, 1, SR, false); c.SetData(d, 0); return clips[key] = c;
        }
    }
    public partial class Views
    {
        // ---------------- who plays, and what is heard of it
        class Player4 { public long step = -1; public AudioSource[] s; public int n; public float hit, note; } readonly Dictionary<int, Player4> band = new Dictionary<int, Player4>(); public int Struck, Playing; readonly List<int> bandGone = new List<int>();
        /// <summary>A note at the place of this player, stopped when his next one begins.</summary>
        public void Note(int id, int instr, int n, float loud = 1)
        {
            if (!w.players.TryGetValue(id, out var p) || instr < 1 || instr > 4) return; if (!band.TryGetValue(id, out var b)) band[id] = b = new Player4(); if (b.s == null) { b.s = new AudioSource[4]; for (int i = 0; i < 4; i++) { var a = b.s[i] = new GameObject("note").AddComponent<AudioSource>(); a.transform.SetParent(transform, false); a.spatialBlend = id == Game.I.myId ? 0 : 1; a.minDistance = 5; a.maxDistance = 70; a.rolloffMode = AudioRolloffMode.Linear; a.dopplerLevel = 0; } }
            if (instr == Song.Lyra || instr == Song.Flute) for (int i = 0; i < 4; i++) if (b.s[i].isPlaying) b.s[i].volume *= .35f; var q = b.s[b.n = (b.n + 1) & 3]; q.transform.position = new Vector3(p.x, p.y + 1.2f, p.z); q.clip = Song.Clip(instr, n & 7); q.volume = loud * (instr == Song.Defi ? .75f : instr == Song.Lute ? .8f : instr == Song.Flute ? .42f : .55f) * (id == Game.I.myId ? .7f : 1); q.pitch = 1; q.Play(); b.hit = Time.time; b.note = n; Struck++;
            if (UnityEngine.Random.value < .5f) dust.Spark(q.transform.position + UnityEngine.Random.insideUnitSphere * .4f + Vector3.up * .5f);
        }
        public float Hit(int id) => band.TryGetValue(id, out var b) ? Time.time - b.hit : 9; public float HitNote(int id) => band.TryGetValue(id, out var b) ? b.note : 0;
        void Band(float dt)
        {
            Playing = 0; long s = (long)(w.time / Song.Step); foreach (var p in w.players.Values) { if ((p.song & Song.Auto) == 0) continue; Playing++; if (!band.TryGetValue(p.id, out var b)) band[p.id] = b = new Player4(); if (b.step == s) continue; bool late = b.step >= 0 && s - b.step > 4; b.step = s; if (late) continue; int i = p.song & 7; if (i < 1 || i > 4) continue; int n = Song.At(i, s); if (n >= 0) Note(p.id, i, n, s % Song.Bar == 0 ? 1 : .82f); }
            bandGone.Clear(); foreach (int k in band.Keys) if (!w.players.ContainsKey(k)) bandGone.Add(k); foreach (int k in bandGone) { if (band[k].s != null) foreach (var a in band[k].s) if (a) Destroy(a.gameObject); band.Remove(k); }
        }
    }
    public partial class Avatar
    {
        Model gear; int gearN; float bowX;
        /// <summary>With an instrument in his hands.</summary>
        void Music(float dt)
        {
            int n = p.song & 7; if (gearN != n) { if (gear) Destroy(gear.gameObject); gear = null; gearN = n; if (n > 0) gear = Model.Make(Song.Mod[n], m.P("chest")); } if (!gear) return; var c = m.P("chest"); float h = Game.I.views.Hit(p.id), beat = Mathf.Exp(-h * 9), sw = Mathf.Sin(Time.time * 2.1f + p.id) * .5f; int note = (int)Game.I.views.HitNote(p.id); c.localRotation *= Quaternion.Euler(4 + 2 * beat, sw * 6, sw * 3); m.P("head").localRotation *= Quaternion.Euler(6 + 5 * beat, sw * 8, sw * 5); var g = gear.transform; Vector3 R, L; var rt = c;
            if (n == Song.Lyra) { g.localPosition = new Vector3(-.07f, -.10f, .27f); g.localRotation = Quaternion.Euler(-8, 0, 4); bowX = Mathf.Lerp(bowX, (note & 1) == 0 ? .13f : -.13f, 1 - Mathf.Exp(-dt * (h < .5f ? 5 : 1))); gear.P("bow").localPosition = new Vector3(bowX, .0f, .06f); R = g.TransformPoint(new Vector3(bowX + .28f, .0f, .07f)); L = g.TransformPoint(new Vector3(-.03f, .24f + .015f * (note & 3), .02f)); }
            else if (n == Song.Flute) { g.localPosition = new Vector3(.02f, .29f, .24f); g.localRotation = Quaternion.Euler(0, -58, -26); R = g.TransformPoint(new Vector3(.16f, -.02f, 0)); L = g.TransformPoint(new Vector3(-.02f, -.02f, 0)); }
            else if (n == Song.Defi) { g.localPosition = new Vector3(-.10f, .10f, .30f); g.localRotation = Quaternion.Euler(-6, 24, 6 * beat); L = g.TransformPoint(new Vector3(-.05f, -.18f, 0)); R = g.TransformPoint(new Vector3(.05f, note < 2 ? 0 : .13f, .05f + .13f * (1 - beat))); }
            else { g.localPosition = new Vector3(.10f, -.04f, .20f); g.localRotation = Quaternion.Euler(0, 6, -14); R = g.TransformPoint(new Vector3(.03f, .02f - .05f * beat + .02f, .05f)); L = g.TransformPoint(new Vector3(-.40f - .035f * (note % 5), -.01f, .02f)); }
            Swing.Reach(m.P("armR"), m.P("foreR"), R, rt.right * .8f - rt.up - rt.forward * .2f); Swing.Reach(m.P("armL"), m.P("foreL"), L, -rt.right * .8f - rt.up - rt.forward * .2f);
        }
    }
}
