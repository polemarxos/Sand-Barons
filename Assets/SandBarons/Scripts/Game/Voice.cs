using System; using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>Talking inside the game: 16 kHz, four bits a sample, heard from where the other one stands and fainter the further away he is.</summary>
    public class Voice : MonoBehaviour
    {
        public const int Rate = 16000, Frame = 640, Bytes = 4 + Frame / 2; public const float Far = 60;
        /// <summary>0 off, 1 while T is held, 2 always when somebody speaks.</summary>
        public static int Mode = 1; public static float Loud = 1; public bool Talking; public float Level; Game G => Game.I; AudioClip mic; int at; string dev; readonly List<float> store = new List<float>(); float hold, noise = .01f, frac; ushort seq; bool failed;
        /// <summary>For the self-test: a tone instead of a microphone.</summary>
        public bool TestTone; float tone, toneT;

        // ---------------- the codec: IMA ADPCM, one frame stands alone
        static readonly int[] StepT = MakeSteps(), IndexT = { -1, -1, -1, -1, 2, 4, 6, 8 }; static int[] MakeSteps() { var s = new int[89]; double v = 7; for (int i = 0; i < 89; i++) { s[i] = (int)v; v = Math.Min(32767, Math.Max(v * 1.1, v + 1)); } return s; }
        static int lastIndex;
        public static void Pack(float[] s, int o, byte[] to, int at)
        {
            int p = Mathf.Clamp((int)(s[o] * 32767), -32768, 32767), ix = lastIndex; to[at] = (byte)(p & 255); to[at + 1] = (byte)(p >> 8 & 255); to[at + 2] = (byte)ix; to[at + 3] = 0; for (int i = 0; i < Frame; i++) { int v = Mathf.Clamp((int)(s[o + i] * 32767), -32768, 32767), d = v - p, c = 0; if (d < 0) { c = 8; d = -d; } int st = StepT[ix], q = st >> 3; if (d >= st) { c |= 4; d -= st; q += st; } st >>= 1; if (d >= st) { c |= 2; d -= st; q += st; } st >>= 1; if (d >= st) { c |= 1; q += st; } p = Mathf.Clamp(p + ((c & 8) != 0 ? -q : q), -32768, 32767); ix = Mathf.Clamp(ix + IndexT[c & 7], 0, 88); int b = at + 4 + i / 2; if ((i & 1) == 0) to[b] = (byte)c; else to[b] |= (byte)(c << 4); } lastIndex = ix;
        }
        public static void Unpack(byte[] f, int at, float[] to)
        {
            int p = (short)(f[at] | f[at + 1] << 8), ix = Mathf.Clamp(f[at + 2], 0, 88); for (int i = 0; i < Frame; i++) { int c = f[at + 4 + i / 2] >> ((i & 1) * 4) & 15, st = StepT[ix], q = st >> 3; if ((c & 4) != 0) q += st; if ((c & 2) != 0) q += st >> 1; if ((c & 1) != 0) q += st >> 2; p = Mathf.Clamp(p + ((c & 8) != 0 ? -q : q), -32768, 32767); ix = Mathf.Clamp(ix + IndexT[c & 7], 0, 88); to[i] = p / 32768f; }
        }

        // ---------------- listening
        class Mouth { public AudioSource s; public readonly float[] ring = new float[Rate * 2]; public volatile int w, r; public float last = -9, peak; public ushort seq; public int n; public bool run; } readonly Dictionary<int, Mouth> mouths = new Dictionary<int, Mouth>(); readonly float[] buf = new float[Frame];
        public bool Speaks(int id) => mouths.TryGetValue(id, out var m) && Time.unscaledTime - m.last < .35f; public (int n, float peak) Heard(int id) => mouths.TryGetValue(id, out var m) ? (m.n, m.peak) : (0, 0);
        public void Hear(int id, ushort sq, byte[] d, int at)
        {
            if (Mode == 0) return; if (!mouths.TryGetValue(id, out var m)) { var q = m = new Mouth(); m.s = new GameObject("voice " + id).AddComponent<AudioSource>(); m.s.transform.SetParent(transform, false); m.s.spatialBlend = 1; m.s.dopplerLevel = 0; m.s.rolloffMode = AudioRolloffMode.Linear; m.s.minDistance = 4; m.s.maxDistance = Far; m.s.loop = true; m.s.clip = AudioClip.Create("voice", Rate, 1, Rate, true, o => Fill(q, o)); mouths[id] = m; }
            if (m.n > 0 && (short)(sq - m.seq) <= 0) return; m.seq = sq; m.n++; Unpack(d, at, buf); int have = (m.w - m.r + m.ring.Length) % m.ring.Length; if (have > Rate / 2) m.r = (m.w - Rate / 8 + m.ring.Length) % m.ring.Length; int w = m.w; foreach (float v in buf) { m.ring[w] = v; w = (w + 1) % m.ring.Length; m.peak = Mathf.Max(m.peak, Mathf.Abs(v)); } m.w = w; m.last = Time.unscaledTime; if (!m.s.isPlaying) m.s.Play();
        }
        /// <summary>Starts when an eighth of a second has come in, so that a late packet is not heard.</summary>
        static void Fill(Mouth m, float[] o) { int have = (m.w - m.r + m.ring.Length) % m.ring.Length; if (!m.run && have < Rate / 8) { Array.Clear(o, 0, o.Length); return; } m.run = true; int r = m.r; for (int i = 0; i < o.Length; i++) { if (r == m.w) { o[i] = 0; m.run = false; continue; } o[i] = m.ring[r]; r = (r + 1) % m.ring.Length; } m.r = r; }

        // ---------------- speaking
        void Awake() { Mode = PlayerPrefs.GetInt("voice", 1); Loud = PlayerPrefs.GetFloat("voicevol", 1); }
        void OnMic(bool on) { if (on == (mic != null)) return; if (on) { if (failed || AutoTest.Running || Microphone.devices.Length == 0) return; try { dev = null; mic = Microphone.Start(dev, true, 2, Rate); at = 0; if (!mic) failed = true; } catch { failed = true; } } else { Microphone.End(dev); mic = null; store.Clear(); } }
        void Update()
        {
            foreach (var q in mouths) { var m = q.Value; m.s.volume = Loud; if (G.world != null && G.world.players.TryGetValue(q.Key, out var p)) m.s.transform.position = new Vector3(p.x, p.y + 1.6f, p.z); if (m.s.isPlaying && Time.unscaledTime - m.last > 3) { m.s.Stop(); m.run = false; } }
            bool with = G.net != null && G.playing && Mode > 0 && G.Crew > 1; OnMic(with); bool key = with && !G.hud.Typing && Pad.Get(KeyCode.T); Talking = false; if (!with) return;
            if (TestTone) { toneT += Time.unscaledDeltaTime * Rate; while (toneT > 0) { toneT--; tone += 440f / Rate; store.Add(.4f * Mathf.Sin(tone * 6.2832f)); } key = true; }
            else { if (mic == null) return; int now = Microphone.GetPosition(dev), n = (now - at + mic.samples) % mic.samples; if (n > 0) { var s = new float[n * mic.channels]; mic.GetData(s, at); at = now; float st = mic.frequency / (float)Rate; for (; frac < n - 1; frac += st) { int i = (int)frac; float k = frac - i; store.Add(Mathf.Lerp(s[i * mic.channels], s[(i + 1) * mic.channels], k)); } frac -= n; if (frac < 0) frac = 0; } }
            var f = new float[Frame]; while (store.Count >= Frame)
            {
                store.CopyTo(0, f, 0, Frame); store.RemoveRange(0, Frame); float e = 0; foreach (float v in f) e += v * v; e = Mathf.Sqrt(e / Frame); Level = e; if (!key) noise = Mathf.Lerp(noise, Mathf.Min(e, .05f), .03f); if (e > Mathf.Max(.012f, noise * 3)) hold = .45f; else hold -= Frame / (float)Rate; bool go = Mode == 1 || TestTone ? key : hold > 0; if (!go) continue; Talking = true; var d = new byte[Bytes]; Pack(f, 0, d, 0); G.SendVoice(++seq, d);
            }
        }
        public void Forget() { foreach (var m in mouths.Values) if (m.s) Destroy(m.s.gameObject); mouths.Clear(); OnMic(false); }
    }
}
