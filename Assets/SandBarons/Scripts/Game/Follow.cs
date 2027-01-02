using System; using System.Collections.Generic; using System.Linq; using System.Text; using UnityEngine;
namespace SandBarons
{
    /// <summary>0.15: when the host is gone, the game goes on at the computer of the next player, and the others find him by themselves. Also what people write to each other.</summary>
    public partial class Game
    {
        // ---------------- a new host. Everybody works out the same order and the same codes, so nobody has to ask anybody
        class Try { public int who; public string code, name; public float time; } readonly List<Try> tries = new List<Try>(); Try now_; float tryT, askT; public bool following; string hostCode = ""; int hostDoor; Vector3 wasAt; float wasYaw, wasT = -999; readonly Dictionary<string, Player> kept = new Dictionary<string, Player>(); public string HostCode => hostCode; /// <summary>Which number I had when I took over.</summary>
        public int HeirId;
        public static string NextCode(string code, int id) { unchecked { uint h = 2166136261; foreach (char c in code ?? "") h = (h ^ c) * 16777619; h = (h ^ (uint)(id * 7919)) * 16777619; var b = new StringBuilder(); for (int i = 0; i < 5; i++) { h = (h ^ (uint)(i + 1)) * 16777619; b.Append(OnlineTransport.Letters[(int)((h >> 11) % (uint)OnlineTransport.Letters.Length)]); } return b.ToString(); } }
        /// <summary>The line to the host is dead. bye: he said so himself; otherwise it may be my own line, so the old server is asked first.</summary>
        void HostGone(bool bye)
        {
            tries.Clear(); int host = hostId; if (!bye && hostCode != "") tries.Add(new Try { who = -1, code = hostCode, time = 32 }); foreach (var p in world.players.Values.Where(p => p.id != host).OrderBy(p => p.id)) tries.Add(new Try { who = p.id, code = NextCode(hostCode, p.id), name = p.name, time = 26 });
            if (Me != null) Keep(Me); wasAt = ctl.pos; wasYaw = ctl.yaw; wasT = Time.realtimeSinceStartup; try { net?.Close(); } catch { } net = null; conn.Clear(); joins.Clear(); inbox.SetLength(0); early.Clear(); ctl.Cancel(); hud.Begin(); playing = false; joining = true; following = true; now_ = null; voice.Forget(); Cursor.lockState = CursorLockMode.None; Cursor.visible = true; NextTry();
        }
        void NextTry()
        {
            try { net?.Close(); } catch { } net = null; OpenGames.Stop(); if (tries.Count == 0) { following = false; Leave(L.T("The connection to the host was lost", "Χάθηκε η σύνδεση με τον οικοδεσπότη")); return; }
            now_ = tries[0]; tries.RemoveAt(0); tryT = 0; askT = now_.who < 0 ? 0 : 3; if (now_.who == myId) { TakeOver(now_.code); return; } status = now_.who < 0 ? L.T("The line broke. Looking for the host...", "Κόπηκε η γραμμή. Ψάχνω τον οικοδεσπότη...") : L.T("The host has left. The game goes on with ", "Ο οικοδεσπότης έφυγε. Το παιχνίδι συνεχίζει με: ") + now_.name + "...";
        }
        void FollowTick(float dt)
        {
            if (!following || playing || now_ == null) return; dt = Mathf.Min(dt, .25f); /* a computer that stood still for a minute must not use up all its tries in one frame */ tryT += dt; if (net != null && inbox.Length > 0) return; if (tryT > now_.time) { NextTry(); return; }
            OpenGames.Tick(); var g = OpenGames.All.Find(q => q.lan && q.code == now_.code); if (g != null && (net == null || net is OnlineTransport o && !o.Reached)) { try { net?.Close(); } catch { } var keep = g.join; net = null; keep(); joining = true; status = L.T("Found! Going in...", "Τον βρήκα! Μπαίνω..."); return; }
            askT -= dt; if (net == null && askT <= 0) { askT = 4; net = OnlineTransport.Connect(now_.code, Proto.Net); }
        }
        /// <summary>An attempt came to nothing: again until its time is over.</summary>
        void TryFailed() { try { net?.Close(); } catch { } net = null; inbox.SetLength(0); askT = 1.5f; }
        void TakeOver(string code)
        {
            World w = null; try { w = world.Heir(); } catch (Exception e) { Debug.LogWarning("net: heir " + e); } if (w == null) { following = false; Leave(L.T("The connection to the host was lost", "Χάθηκε η σύνδεση με τον οικοδεσπότη")); return; }
            var mineWas = HeirId = myId; var others = world.players.Values.Where(p => p.id != myId && p.id != hostId).ToList(); following = false; joining = false; now_ = null; tries.Clear(); inbox.SetLength(0); garage.Clear(); foreach (var p in others) Keep(p); slot = Friends; OpenGames.Door = hostDoor; net = Server(code); Open(w); Back_(); Save();
            hud.Pop(others.Count > 0 ? L.T("The host has left. The game goes on at your computer; the others are on their way", "Ο οικοδεσπότης έφυγε. Το παιχνίδι συνεχίζει στον δικό σου υπολογιστή· οι άλλοι έρχονται") : L.T("The host has left. You go on with the same desert, and it is saved on your computer", "Ο οικοδεσπότης έφυγε. Συνεχίζεις την ίδια έρημο, και αποθηκεύεται στον υπολογιστή σου"), 1); hud.Pop(L.T("Your server is open. Its code: ", "Ο server σου άνοιξε. Κωδικός: ") + code, 1);
        }
        /// <summary>The fourth place for a desert: one that began at a friend's.</summary>
        public const int Friends = 3;
        void Keep(Player p) { if (p == null || string.IsNullOrEmpty(p.name)) return; kept[p.name] = new Player { name = p.name, sand = p.sand, rich = p.rich, x = p.x, y = p.y, z = p.z }; }
        /// <summary>Whoever comes back within a while finds in his pack what he had.</summary>
        void Restore(Player p) { if (kept.TryGetValue(p.name, out var k)) { p.sand = Mathf.Min(k.sand, world.Pack); p.rich = Mathf.Max(1, k.rich); kept.Remove(p.name); } }
        /// <summary>Back to where he stood, if that was a moment ago and in the open.</summary>
        void Back_() { if (Me != null) Restore(Me); if (Time.realtimeSinceStartup - wasT > 150) return; wasT = -999; if (World.Below(wasAt.y) || Mathf.Abs(wasAt.x) > 154 || Mathf.Abs(wasAt.z) > 154) return; ctl.pos = new Vector3(wasAt.x, Mathf.Max(wasAt.y, world.f.Height(wasAt.x, wasAt.z) + .05f), wasAt.z); ctl.yaw = wasYaw; }

        // ---------------- written words
        readonly Dictionary<int, float> said = new Dictionary<int, float>(); public const int MaxSay = 140;
        static string Tidy(string s) { var b = new StringBuilder(); foreach (char c in s ?? "") if (!char.IsControl(c) && b.Length < MaxSay) b.Append(c); return b.ToString().Trim(); }
        public void Say(string s) { s = Tidy(s); if (s == "" || net == null || !playing) return; if (IsHost) Tell(myId, s); else { Begin(Msg.Chat).Write(s); SendTo(0, true); hud.Heard(Me?.name ?? myName, s, true); sfx.Play("click", .4f); } }
        void Tell(int from, string s) { s = Tidy(s); if (s == "" || !world.players.TryGetValue(from, out var p)) return; if (from != myId && said.TryGetValue(from, out float t) && Time.realtimeSinceStartup - t < .4f) return; said[from] = Time.realtimeSinceStartup; foreach (var c in conn) if (c.Value != from && !joins.Exists(j => j.conn == c.Key)) { Begin(Msg.Chat).Write((byte)from); wr.Write(s); SendTo(c.Key, true); } hud.Heard(p.name, s, from == myId); sfx.Play(from == myId ? "click" : "find", .4f); }
        float tDeeds; void SendDeeds(float dt) { tDeeds += dt; if (tDeeds < 3) return; tDeeds = 0; Begin(Msg.Deeds); world.WriteDeeds(wr); SendAll(false); }
        public void AskFox(int id) => AskBeast(id);
    }
}
