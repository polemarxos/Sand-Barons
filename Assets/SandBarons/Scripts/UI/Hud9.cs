using System.Collections.Generic; using UnityEngine;
namespace SandBarons
{
    /// <summary>Screens of 0.17: the shop for the tent, the instruments, how cold or hot it is.</summary>
    public partial class Hud
    {
        readonly Dictionary<string, Texture2D> shots = new Dictionary<string, Texture2D>(); Texture2D rim;
        /// <summary>A small picture of any model, made once.</summary>
        Texture2D ShotOf(string model)
        {
            if (shots.TryGetValue(model, out var t) && t) return t; var c = new GameObject("shot cam").AddComponent<Camera>(); c.enabled = false; c.cullingMask = 1 << 30; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0, 0, 0, 0); c.fieldOfView = 24; c.allowHDR = false; var li = new GameObject("l").AddComponent<Light>(); li.type = LightType.Directional; li.cullingMask = 1 << 30; li.intensity = .8f; li.transform.rotation = Quaternion.Euler(38, 150, 0); var rt = RenderTexture.GetTemporary(256, 256, 24, RenderTextureFormat.ARGB32); c.targetTexture = rt; bool fog = RenderSettings.fog, sun = Env.sun && Env.sun.enabled; RenderSettings.fog = false; if (sun) Env.sun.enabled = false; var old = RenderTexture.active; float sd = QualitySettings.shadowDistance; QualitySettings.shadowDistance = 0;
            var m = Model.Make(model, null, null, false, 30); m.transform.position = new Vector3(0, 900, 0); var b = new Bounds(m.transform.position, Vector3.zero); bool any = false; foreach (var r in m.GetComponentsInChildren<Renderer>()) { if (!any) b = r.bounds; else b.Encapsulate(r.bounds); any = true; } var d = Quaternion.Euler(24, 205, 0) * Vector3.forward; c.transform.position = b.center - d * b.extents.magnitude * 4.4f; c.transform.rotation = Quaternion.LookRotation(d); c.nearClipPlane = .05f; c.farClipPlane = 200; c.Render(); RenderTexture.active = rt; t = new Texture2D(256, 256, TextureFormat.RGBA32, true); t.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); t.Apply(); m.gameObject.SetActive(false); Destroy(m.gameObject);
            RenderTexture.active = old; RenderSettings.fog = fog; if (sun) Env.sun.enabled = true; QualitySettings.shadowDistance = sd; c.targetTexture = null; Destroy(c.gameObject); Destroy(li.gameObject); RenderTexture.ReleaseTemporary(rt); return shots[model] = t;
        }
        void DecoPage()
        {
            float x = W / 2 - 620, y = 110; Box(new Rect(0, 0, W, H), new Color(0, 0, 0, .45f), false); Box(new Rect(x, y, 1240, 850), new Color(Ink.r, Ink.g, Ink.b, .97f)); Txt(new Rect(x + 40, y + 18, 700, 54), L.T("Make the tent nice", "Στόλισε τη σκηνή"), 40, Cream, true); Txt(new Rect(x + 40, y + 72, 1100, 32), L.T("All your friends see it. Whatever you put away again gives its whole price back", "Το βλέπουν όλοι. Ό,τι μαζέψεις ξανά σου δίνει πίσω όλη την τιμή του"), 21, Dim); Txt(new Rect(x + 760, y + 22, 390, 40), w.decos.Count + " / " + World.DecoMax, 24, Amber, true, TextAnchor.MiddleRight); if (Btn(new Rect(x + 1176, y + 18, 46, 46), "X")) { page = Page.None; return; }
            for (int i = 0; i < World.DecoCost.Length; i++)
            {
                var r = new Rect(x + 40 + i % 4 * 294, y + 122 + i / 4 * 208, 280, 194); bool can = w.money >= World.DecoCost[i] && w.decos.Count < World.DecoMax, over = r.Contains(Event.current.mousePosition); Box(r, over && can ? new Color(.36f, .26f, .15f, .95f) : new Color(.17f, .13f, .09f, .95f)); if (Event.current.type == EventType.Repaint || shots.ContainsKey("deco" + i)) GUI.DrawTexture(new Rect(r.x + 75, r.y + 4, 130, 130), ShotOf("deco" + i), ScaleMode.ScaleToFit, true); Txt(new Rect(r.x, r.y + 130, r.width, 30), L.T(World.DecoEn[i], World.DecoEl[i]), 21, Cream, true, TextAnchor.MiddleCenter); Txt(new Rect(r.x, r.y + 158, r.width, 28), "$" + N(World.DecoCost[i]), 19, can ? Amber : Red, false, TextAnchor.MiddleCenter); if (can && GUI.Button(r, GUIContent.none, GUIStyle.none)) { G.sfx.Play("click", .5f); page = Page.None; G.ctl.Furnish(i); return; }
            }
            if (Btn(new Rect(x + 40, y + 768, 380, 56), L.T("Put things away", "Μάζεψε πράγματα"), w.decos.Count > 0, false, 23)) { page = Page.None; G.ctl.Furnish(-1); }
        }
        void BandPage()
        {
            var me = G.Me; if (me == null) return; float x = W / 2 - 620, y = 190; Box(new Rect(0, 0, W, H), new Color(0, 0, 0, .45f), false); Box(new Rect(x, y, 1240, 640), new Color(Ink.r, Ink.g, Ink.b, .97f)); Txt(new Rect(x + 40, y + 18, 900, 54), L.T("Play music", "Παίξε μουσική"), 40, Cream, true); Txt(new Rect(x + 40, y + 72, 1150, 34), L.T("Keys 1 to 8 are the notes. With P your hands play their part of our tune, and everybody's parts fit together", "Τα πλήκτρα 1 ως 8 είναι οι νότες. Με P τα χέρια σου παίζουν μόνα τους το κομμάτι τους, και όλων τα κομμάτια ταιριάζουν"), 21, Dim); if (Btn(new Rect(x + 1176, y + 18, 46, 46), "X")) { page = Page.None; return; }
            for (int i = 1; i <= 4; i++)
            {
                var r = new Rect(x + 40 + (i - 1) * 294, y + 130, 280, 400); bool mine = (me.song & 7) == i; Box(r, mine ? new Color(.36f, .26f, .15f, .97f) : new Color(.17f, .13f, .09f, .95f)); if (Event.current.type == EventType.Repaint || shots.ContainsKey(Song.Mod[i])) GUI.DrawTexture(new Rect(r.x + 40, r.y + 16, 200, 200), ShotOf(Song.Mod[i]), ScaleMode.ScaleToFit, true); Txt(new Rect(r.x, r.y + 226, r.width, 36), L.T(Song.En[i], Song.El[i]), 27, mine ? Amber : Cream, true, TextAnchor.MiddleCenter); string who = ""; foreach (var p in w.players.Values) if ((p.song & 7) == i && p.id != me.id) who += (who == "" ? "" : ", ") + p.name; Txt(new Rect(r.x + 10, r.y + 264, r.width - 20, 28), who, 18, Green, false, TextAnchor.MiddleCenter);
                if (Btn(new Rect(r.x + 24, r.y + 306, 232, 40), L.T("Take it", "Πάρ' το"), !mine, false, 21)) { me.song = (byte)i; page = Page.None; G.ctl.Cancel(); G.ctl.Unfurnish(); } if (Btn(new Rect(r.x + 24, r.y + 352, 232, 40), L.T("Play along", "Παίξε μαζί"), true, true, 21)) { me.song = (byte)(i | Song.Auto); page = Page.None; G.ctl.Cancel(); G.ctl.Unfurnish(); }
            }
            if ((me.song & 7) != 0 && Btn(new Rect(x + 40, y + 556, 320, 54), L.T("Put it away", "Άφησέ το"), true, false, 22)) { me.song = 0; page = Page.None; }
        }
        /// <summary>The eight notes while he plays, and how the air feels.</summary>
        void AirAndNotes(Player me)
        {
            int n = me.song & 7; if (n != 0 && page == Page.None)
            {
                float ww = 8 * 86, x = W / 2 - ww / 2, y = H - 204; bool auto = (me.song & Song.Auto) != 0; Box(new Rect(x - 16, y - 44, ww + 26, 122), Soft); Txt(new Rect(x, y - 42, ww, 34), L.T(Song.En[n], Song.El[n]) + (auto ? L.T("     P  play it yourself     right click  put away", "     P  παίξε εσύ     δεξί κλικ  άφησέ το") : L.T("     P  play along     right click  put away", "     P  παίξε μαζί     δεξί κλικ  άφησέ το")), 19, Amber, false, TextAnchor.MiddleCenter);
                float h = G.views.Hit(me.id); int nt = (int)G.views.HitNote(me.id); for (int i = 0; i < 8; i++) { bool on = h < .2f && nt == i; Box(new Rect(x + i * 86, y, 78, 66), on ? Amber : new Color(.17f, .13f, .09f, .95f)); Txt(new Rect(x + i * 86, y + 2, 78, 36), (i + 1).ToString(), 24, on ? Ink : Cream, true, TextAnchor.MiddleCenter); Txt(new Rect(x + i * 86, y + 35, 78, 26), n == Song.Defi ? L.T(Song.HitEn[i], Song.HitEl[i]) : L.T(Song.NoteEn[i], Song.NoteEl[i]), 17, on ? Ink : Dim, false, TextAnchor.MiddleCenter); }
            }
            float a = Mathf.Abs(me.heat); if (a < .04f) return; bool cold = me.heat < 0; float k = Mathf.Clamp01((a - .3f) / .7f); if (k > 0 && Event.current.type == EventType.Repaint) { if (!rim) { rim = new Texture2D(96, 54, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < 54; y++) for (int x = 0; x < 96; x++) { float u = x / 47.5f - 1, v = y / 26.5f - 1, r = Mathf.Clamp01((Mathf.Pow(Mathf.Pow(Mathf.Abs(u), 3) + Mathf.Pow(Mathf.Abs(v), 3), .333f) - .62f) / .5f); rim.SetPixel(x, y, new Color(1, 1, 1, r * r)); } rim.Apply(); } GUI.color = cold ? new Color(.72f, .88f, 1, .55f * k) : new Color(1, .58f, .22f, .42f * k * (.9f + .1f * Mathf.Sin(Time.time * 2))); GUI.DrawTexture(new Rect(0, 0, W, H), rim, ScaleMode.StretchToFill, true); GUI.color = Color.white; }
            if (a > .12f) { var r = new Rect(W / 2 - 110, H - 104, 220, 24); Box(r, Soft); Txt(new Rect(r.x + 10, r.y - 2, 90, 26), cold ? L.T("Cold", "Κρύο") : L.T("Heat", "Ζέστη"), 17, cold ? new Color(.7f, .88f, 1) : new Color(1, .66f, .35f), true, TextAnchor.MiddleLeft); Bar(new Rect(r.x + 74, r.y + 8, 136, 8), a, cold ? new Color(.55f, .80f, 1) : new Color(1, .50f, .18f)); }
        }
        bool LookNew(PlayerCtl c, out string a, out string b)
        {
            a = b = null; if (c.lookPull) { a = L.T("The rope of the boat", "Το σκοινί της βάρκας"); b = L.T("E  pull the boat over here", "E  τράβα τη βάρκα εδώ"); return true; } if (c.decoTake) { a = c.lookDeco >= 0 && c.lookDeco < w.decos.Count ? L.T(World.DecoEn[w.decos[c.lookDeco].kind], World.DecoEl[w.decos[c.lookDeco].kind]) + "  +$" + N(World.DecoCost[w.decos[c.lookDeco].kind]) : L.T("Put things away", "Μάζεμα"); b = L.T("Left click  put it away     Right click  done", "Αριστερό κλικ  μάζεψέ το     Δεξί κλικ  τέλος"); return true; }
            if (c.decoKind >= 0) { a = L.T(World.DecoEn[c.decoKind], World.DecoEl[c.decoKind]) + "  $" + N(World.DecoCost[c.decoKind]); b = L.T("Left click  put it here     R or wheel  turn     Right click  done", "Αριστερό κλικ  βάλ' το εδώ     R ή ροδέλα  στρίψιμο     Δεξί κλικ  τέλος"); return true; } return false;
        }
    }
}
