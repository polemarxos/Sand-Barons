using System; using System.Collections.Generic; using System.IO; using System.IO.Compression; using UnityEngine;
namespace SandBarons
{
    public partial class Game
    {
        readonly List<NetEvent> evs = new List<NetEvent>(); readonly Dictionary<int, int> conn = new Dictionary<int, int>(); readonly MemoryStream inbox = new MemoryStream(); readonly MemoryStream ms = new MemoryStream(); BinaryWriter wr; float tSend, tStat, tState, tFull, beltAt, tTrain, tRate, tBot; bool botsSent; bool ratesSent; int lastBelt = -1, fullAt; class Join_ { public int conn; public volatile byte[] data; public int at; } readonly List<Join_> joins = new List<Join_>(); int helloName;
        BinaryWriter Begin(Msg m) { if (wr == null) wr = new BinaryWriter(ms); wr.Flush(); ms.SetLength(0); wr.Write((byte)m); return wr; }
        void SendTo(int c, bool rel) { wr.Flush(); net.Send(c, ms.GetBuffer(), (int)ms.Length, rel); } void SendAll(bool rel) { wr.Flush(); foreach (int c in conn.Keys) if (!joins.Exists(j => j.conn == c)) net.Send(c, ms.GetBuffer(), (int)ms.Length, rel); }
        void SendAllAlways() { wr.Flush(); foreach (int c in conn.Keys) net.Send(c, ms.GetBuffer(), (int)ms.Length, true); }
        void CloseNet() { banned.Clear(); kick.Clear(); try { net?.Close(); } catch { } net = null; conn.Clear(); joins.Clear(); }
        public int Crew => world?.players.Count ?? 0;

        // ---------------- what a player asks for
        public void AskDig(float x, float z) { if (IsHost) { world.DigBy(Me, x, z); return; } Begin(Msg.Dig).Write(x); wr.Write(z); SendTo(0, true); }
        public void AskDump(int id) { if (IsHost) world.Dump(Me, id); else { Begin(Msg.Dump).Write(id); SendTo(0, true); } }
        public void AskBuild(BKind k, int x, int z, int r) { if (IsHost) world.Build(k, x, z, r); else { Begin(Msg.Build).Write((byte)k); wr.Write((short)x); wr.Write((short)z); wr.Write((byte)r); SendTo(0, true); } }
        public void AskRemove(int id) { if (IsHost) world.Remove(id); else { Begin(Msg.Remove).Write(id); SendTo(0, true); } }
        public void AskMove(int id, int x, int z, int r) { if (IsHost) world.Move(id, x, z, r); else { Begin(Msg.MoveB).Write(id); wr.Write((short)x); wr.Write((short)z); wr.Write((byte)r); SendTo(0, true); } }
        public void AskImprove(int id) { if (IsHost) world.Improve(id); else { Begin(Msg.Improve).Write(id); SendTo(0, true); } }
        public void AskBuy(Up u) { if (IsHost) world.Buy(u); else { Begin(Msg.Buy).Write((byte)u); SendTo(0, true); } }
        public void AskTake(int i) { if (IsHost) world.Take(Me, i); else { Begin(Msg.Take).Write(i); SendTo(0, true); } }

        public void AskBoard(int id) { if (IsHost) world.Board(Me, id); else { Begin(Msg.Board).Write(id); SendTo(0, true); if (id == 0) Me.veh = 0; } if (id != 0) sfx.Play("clang", .4f); }
        public void AskRide(int id) { if (id != 0) Goals.Add("ride"); if (IsHost) world.Ride(Me, id); else { Begin(Msg.Ride).Write(id); SendTo(0, true); if (id == 0) Me.ride = 0; } }
        public void AskBuyCar(VKind k, float x, float z, float yaw) { if (IsHost) world.BuyCar(k, x, z, yaw); else { Begin(Msg.BuyCar).Write((byte)k); wr.Write(x); wr.Write(z); wr.Write(yaw); SendTo(0, true); } }
        public void AskSellCar(int id) { if (IsHost) world.SellCar(id); else { Begin(Msg.SellCar).Write(id); SendTo(0, true); } }
        public void AskFilter(int id, int item) { if (IsHost) world.SetFilter(id, item); else { Begin(Msg.Filter).Write(id); wr.Write((byte)item); SendTo(0, true); if (world.byId.TryGetValue(id, out var b)) b.cargo = item; } sfx.Play("click", .6f); }
        public void AskJob(int id, int j) { if (IsHost) world.SetJob(id, j); else { Begin(Msg.Job).Write(id); wr.Write((byte)j); SendTo(0, true); if (world.byId.TryGetValue(id, out var b)) b.cargo = j; } sfx.Play("click", .6f); }
        public void AskLink(int id) { if (IsHost) world.TryLink(id); else { Begin(Msg.Link).Write(id); SendTo(0, true); } }
        public void AskHatch(int id) { if (IsHost) world.Hatch(id); else { Begin(Msg.Hatch).Write(id); SendTo(0, true); } }
        public void AskLoseEgg(int f) { if (IsHost) world.LoseEgg(f); else { Begin(Msg.LoseEgg).Write(f); SendTo(0, true); } }
        public void AskRepair(int id) { if (IsHost) world.Repair(id); else { Begin(Msg.Repair).Write(id); SendTo(0, true); } }
        public void AskClean(int id) { if (IsHost) world.Clean(id); else { Begin(Msg.Clean).Write(id); SendTo(0, true); } }
        public void AskStow() { if (IsHost) world.Stow(Me); else { Begin(Msg.Stow); SendTo(0, true); } }
        public void AskSleep(bool on) { if (IsHost) { if (!world.Sleep(Me, on) && on) hud.Pop(L.T("You can only sleep at night", "Μόνο τη νύχτα μπορείς να κοιμηθείς"), 2); return; } if (on && world.Sun > 0) { hud.Pop(L.T("You can only sleep at night", "Μόνο τη νύχτα μπορείς να κοιμηθείς"), 2); return; } Me.sleep = on; Begin(Msg.Sleep).Write(on); SendTo(0, true); }
        public void AskTalk() { if (IsHost) world.Talk(Me); else { Begin(Msg.Talk); SendTo(0, true); } }
        public void AskLight(int id) { if (IsHost) world.Light(id); else { Begin(Msg.Light).Write(id); SendTo(0, true); } } public void AskReroute(int id) { if (IsHost) world.Reroute(id); else { Begin(Msg.Reroute).Write(id); SendTo(0, true); } }
        // ---------------- 0.16
        public void AskRole(int r) { PlayerPrefs.SetInt("role", r); if (Me != null) Me.role = (byte)r; if (!IsHost) { Begin(Msg.Role).Write((byte)r); SendTo(0, true); } sfx.Play("up", .5f); }
        public void AskPlay(int a, int x = 0, int y = 0) { if (IsHost) world.Play(Me, a, x, y); else { Begin(Msg.Play).Write((byte)a); wr.Write((sbyte)x); wr.Write((sbyte)y); SendTo(0, true); } }
        public void AskAlone(int id) { if (IsHost) world.Alone(Me, id); else { Begin(Msg.Alone).Write(id); SendTo(0, true); Me.veh = 0; } sfx.Play("clang", .4f); }
        public void AskPullBoat() { if (IsHost) world.Pull(Me); else { Begin(Msg.PullBoat); SendTo(0, true); } }
        public void AskDeco(int k, float a, float b, float y) { if (IsHost) world.Decorate(Me, k, a, b, y); else { Begin(Msg.Deco).Write((byte)k); wr.Write(a); wr.Write(b); wr.Write(y); SendTo(0, true); } }
        public void AskUndeco(int i, int k) { if (IsHost) world.Undecorate(Me, i, k); else { Begin(Msg.Undeco).Write((byte)i); wr.Write((byte)k); SendTo(0, true); } }
        /// <summary>A note is heard here at once and sent on to the others.</summary>
        public void AskNote(int instr, int n) { views.Note(myId, instr, n); Goals.Add("band"); if (net == null) return; Begin(Msg.Note).Write((byte)myId); wr.Write((byte)instr); wr.Write((byte)n); if (IsHost) SendAll(false); else SendTo(0, false); } int decoSent = -1; float tBoat;
        public void AskCurtain(bool on) { world.curtain = on; sfx.Play("build", .25f); if (!IsHost) { Begin(Msg.Curtain).Write(on); SendTo(0, true); } }
        public void AskWarm() { if (IsHost) world.Warm(Me); else { Begin(Msg.Warm); SendTo(0, true); } } int tableSent = -1; float tTable;
        /// <summary>E at a camel or at the one who was lost.</summary>
        public void AskBeast(int id) { if (IsHost) Meet(Me, id); else { Begin(Msg.Beast).Write(id); SendTo(0, true); } } void Meet(Player p, int id) { if (!world.Call(p, id) && !world.Pet(p, id) && !world.Camel(p, id)) world.Find(p, id); }
        public void AskSecret() { if (IsHost) world.OpenSecret(Me); else { Begin(Msg.Secret); SendTo(0, true); } } public void AskMis(int i) { if (IsHost) world.MisTake(Me, i); else { Begin(Msg.Mis).Write((byte)i); SendTo(0, true); } } public void AskAnswer() { if (IsHost) world.Answer(); else { Begin(Msg.Answer); SendTo(0, true); } }
        public void AskSign(int what, Vector3 p) { if (IsHost) world.Sign(Me, what, p.x, p.y, p.z); else { Begin(Msg.Sign).Write((byte)what); wr.Write(p.x); wr.Write(p.y); wr.Write(p.z); SendTo(0, true); } }
        public void AskHook(int id) { if (IsHost) { if (!world.Hook(Me, id)) hud.Pop(Hud.HoseWhy(world), 2); } else { if (id != 0 && !world.HasHose) { hud.Pop(Hud.HoseWhy(world), 2); return; } Begin(Msg.Hook).Write(id); SendTo(0, true); } }
        /// <summary>Hires one more worker, or lets one go.</summary>
        public void AskHire(bool on) { if (IsHost) { if (on) world.Hire(); else world.Fire(); } else { Begin(Msg.Hire).Write(on); SendTo(0, true); } }
        /// <summary>What guests may do: 0 everything, 1 no tearing down, no selling of vehicles, no letting people go.</summary>
        public static int Guests; public void Kick(int id) { int c = -1; foreach (var q in conn) if (q.Value == id) c = q.Key; if (c < 0) return; Begin(Msg.Kicked); SendTo(c, true); if (world.players.TryGetValue(id, out var p)) banned.Add(p.name); kick.Add((c, .4f)); } readonly HashSet<string> banned = new HashSet<string>(); readonly List<(int c, float t)> kick = new List<(int, float)>();
        public void AskPull(int id) { if (IsHost) world.Pull(Me, id); else { Begin(Msg.Pull).Write(id); SendTo(0, true); } }
        /// <summary>One frame of speech. The host hands it on to everybody close enough.</summary>
        public void SendVoice(ushort sq, byte[] d) { if (net == null || !playing) return; if (IsHost) Relay(myId, sq, d); else { Begin(Msg.Voice).Write(sq); wr.Write(d); SendTo(0, false); } }
        void Relay(int from, ushort sq, byte[] d) { if (!world.players.TryGetValue(from, out var a)) return; foreach (var c in conn) { if (c.Value == from || joins.Exists(j => j.conn == c.Key) || !world.players.TryGetValue(c.Value, out var b) || !Near(a, b)) continue; Begin(Msg.Voice).Write((byte)from); wr.Write(sq); wr.Write(d); SendTo(c.Key, false); } if (from != myId && Me != null && Near(a, Me)) voice.Hear(from, sq, d, 0); }
        static bool Near(Player a, Player b) => new Vector2(a.x - b.x, a.z - b.z).sqrMagnitude < Voice.Far * Voice.Far && World.Below(a.y) == World.Below(b.y); float tBeast; bool beastsSent;
        public void AskFetch(int id) { if (IsHost) world.Fetch(id); else { Begin(Msg.Fetch).Write(id); SendTo(0, true); } } public void AskCamp() { if (IsHost) world.TakeCamp(Me); else { Begin(Msg.CampTake); SendTo(0, true); } } int campSent = -1;
        /// <summary>A trap has hit: what was in the pack is gone.</summary>
        public void AskHurt() { if (IsHost) Me.sand = 0; else { Begin(Msg.Hurt); SendTo(0, true); } }
        /// <summary>After the end: the whole crew goes on to a new desert.</summary>
        public void NextDesert(int g)
        {
            if (!IsHost || world.ending < 3) return; var old = world.players; var w = world.Next(UnityEngine.Random.Range(1, 100000), g); foreach (var p in old.Values) w.players[p.id] = new Player { id = p.id, name = p.name, look = p.look, role = p.role, y = 50 }; garage.Clear(); Show(w); ctl.Spawn(myId); saveT = 0; Income.Reset(); hud.Begin(); Save(); sfx.Play("rank", 1); hud.Pop(L.T("Desert ", "Έρημος ") + (w.tier + 1) + L.T(": the storms are stronger here", ": εδώ οι θύελλες είναι πιο δυνατές"), 1);
            joins.Clear(); foreach (var c in conn) { Begin(Msg.Again); SendTo(c.Key, true); Send_(c.Key, c.Value); }
        }
        /// <summary>The whole desert for somebody who comes in. It is copied at once and packed beside the game, so nobody else notices.</summary>
        void Send_(int c, int id) { var m = new MemoryStream(); using (var b = new BinaryWriter(m, System.Text.Encoding.UTF8, true)) { b.Write(id); world.Write(b); } var j = new Join_ { conn = c }; joins.Add(j); System.Threading.Tasks.Task.Run(() => { var o = new MemoryStream(); using (var z = new DeflateStream(o, System.IO.Compression.CompressionLevel.Optimal, true)) z.Write(m.GetBuffer(), 0, (int)m.Length); j.data = o.ToArray(); }); }
        public void AskRename(int id, string n) { if (IsHost) world.Rename(id, n); else { Begin(Msg.Rename).Write(id); wr.Write(n); SendTo(0, true); } }
        public void SetLook(int l) { myLook = l; PlayerPrefs.SetInt("look", l); if (Me != null && playing) { Me.look = l; if (!IsHost) { Begin(Msg.Look).Write(l); SendTo(0, true); } } }

        void NetPoll()
        {
            if (net == null) return; evs.Clear(); net.Poll(evs);
            foreach (var e in evs)
            {
                try
                {
                    if (net == null) return;
                    if (e.type == NetEv.Connected) { if (!net.IsHost) { Begin(Msg.Hello).Write(Proto.Version); wr.Write(myName ?? ""); wr.Write(myLook); wr.Write(Ident); SendTo(0, true); } }
                    else if (e.type == NetEv.Disconnected) { if (net.IsHost) { if (conn.TryGetValue(e.conn, out int id)) { hud.Pop(L.T(world.players[id].name + " left", world.players[id].name + ": αποχώρησε"), 2); if (world.players.TryGetValue(id, out var gone)) Keep(gone); world.players.Remove(id); conn.Remove(e.conn); joins.RemoveAll(j => j.conn == e.conn); } } else if (following) { TryFailed(); return; } else if (playing && hostCode != "") { HostGone(net.Status == "bye"); return; } else { Leave(Lost(net.Status)); return; } }
                    else using (var r = new BinaryReader(new MemoryStream(e.data, 0, e.len))) { if (net.IsHost) { world.By = conn.TryGetValue(e.conn, out int who_) && world.players.TryGetValue(who_, out var by) ? by : null; FromClient(e.conn, r); if (world != null) world.By = Me; } else FromHost(r); }
                }
                catch (Exception x) { Debug.LogWarning("net: " + x); }
            }
            if (net != null && !net.IsHost && playing && Me != null) { tSend += Time.deltaTime; if (tSend > .066f) { tSend = 0; Begin(Msg.Move); PutP(Me); var c = Me.veh != 0 ? world.CarOf(Me.veh) : null; if (c != null && c.driver != myId) c = null; wr.Write(c != null); if (c != null) { wr.Write(c.x); wr.Write(c.y); wr.Write(c.z); wr.Write(c.yaw); wr.Write(c.pitch); wr.Write(c.roll); wr.Write(c.speed); wr.Write(c.steer); wr.Write(c.blade); } SendTo(0, false); } }
        }
        void PutP(Player p) { wr.Write(p.x); wr.Write(p.y); wr.Write(p.z); wr.Write((short)(Mathf.Repeat(p.yaw, 360) * 90)); wr.Write((sbyte)p.pitch); wr.Write(p.anim); wr.Write(p.song); }
        static void GetP(BinaryReader r, Player p) { p.x = r.ReadSingle(); p.y = r.ReadSingle(); p.z = r.ReadSingle(); p.yaw = r.ReadInt16() / 90f; p.pitch = r.ReadSByte(); p.anim = r.ReadByte(); p.song = r.ReadByte(); }

        readonly Dictionary<int, string> idents = new Dictionary<int, string>(); readonly Dictionary<int, float> heard = new Dictionary<int, float>(); static string ident;
        /// <summary>A number of this computer's own, made once. It only tells the host that somebody who knocks is the one whose line has just died.</summary>
        static string Ident { get { if (ident == null) { ident = PlayerPrefs.GetString("ident", ""); if (ident == "") { ident = Guid.NewGuid().ToString("N"); PlayerPrefs.SetString("ident", ident); PlayerPrefs.Save(); } } return AutoTest.Running ? ident + I.myName : ident; } }
        /// <summary>Who comes back does not find his own place taken by his dead line.</summary>
        void DropGhost(int c, string who)
        {
            if (who == "") return; int old = -1; foreach (var q in conn) if (q.Key != c && idents.TryGetValue(q.Key, out var w) && w == who && Time.realtimeSinceStartup - (heard.TryGetValue(q.Key, out float t) ? t : 0) > 3) old = q.Key; if (old < 0) return;
            int id = conn[old]; if (world.players.TryGetValue(id, out var p)) { Keep(p); world.players.Remove(id); } conn.Remove(old); idents.Remove(old); joins.RemoveAll(j => j.conn == old);
        }
        void FromClient(int c, BinaryReader r)
        {
            heard[c] = Time.realtimeSinceStartup; var m = (Msg)r.ReadByte(); if (m == Msg.Hello)
            {
                int v = r.ReadInt32(); string n = r.ReadString(); int look = v == Proto.Version ? r.ReadInt32() : 0; string who = v == Proto.Version ? r.ReadString() : ""; if (n.Length > 24) n = n.Substring(0, 24); if (who.Length > 64) who = ""; DropGhost(c, who); int id = 1; while (world.players.ContainsKey(id)) id++; if (banned.Contains(n)) { Begin(Msg.Kicked); SendTo(c, true); return; } if (v != Proto.Version || world.players.Count >= Rules.MaxPlayers || OpenGames.Door == 2 && !kept.ContainsKey(n)) { Begin(Msg.Reject).Write(v != Proto.Version); SendTo(c, true); return; }
                conn[c] = id; idents[c] = who; world.players[id] = new Player { id = id, name = n, y = 50, look = look }; Restore(world.players[id]); hud.Pop(L.T(n + " joined", n + ": μπήκε στην παρέα"), 1); Send_(c, id); return;
            }
            if (!conn.TryGetValue(c, out int pid) || !world.players.TryGetValue(pid, out var p)) return;
            switch (m)
            {
                case Msg.Move: if (p.ride != 0) { float ox = p.x, oy = p.y, oz = p.z; GetP(r, p); p.x = ox; p.y = oy; p.z = oz; } else GetP(r, p); if (r.ReadBoolean()) world.MoveCar(p, r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadBoolean()); break;
                case Msg.MoveB: { int id = r.ReadInt32(), x = r.ReadInt16(), z = r.ReadInt16(), ro = r.ReadByte(); world.Move(id, x, z, ro & 3); break; } case Msg.Improve: world.Improve(r.ReadInt32()); break;
                case Msg.Light: world.Light(r.ReadInt32()); break; case Msg.Reroute: world.Reroute(r.ReadInt32()); break; case Msg.Beast: Meet(p, r.ReadInt32()); break; case Msg.Mis: { int i = r.ReadByte(); if (i < 3) world.MisTake(p, i); break; } case Msg.Answer: world.Answer(); break; case Msg.Secret: world.OpenSecret(p); break; case Msg.Sign: world.Sign(p, r.ReadByte(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); break; case Msg.Pull: world.Pull(p, r.ReadInt32()); break; case Msg.Voice: { ushort sq = r.ReadUInt16(); var d = r.ReadBytes(Voice.Bytes); if (d.Length == Voice.Bytes) Relay(pid, sq, d); break; }
                case Msg.Board: world.Board(p, r.ReadInt32()); break; case Msg.Filter: world.SetFilter(r.ReadInt32(), r.ReadByte()); break; case Msg.Job: world.SetJob(r.ReadInt32(), r.ReadByte()); break; case Msg.Link: world.TryLink(r.ReadInt32()); break; case Msg.Hatch: world.Hatch(r.ReadInt32()); break; case Msg.LoseEgg: world.LoseEgg(r.ReadInt32()); break; case Msg.Ride: world.Ride(p, r.ReadInt32()); break; case Msg.BuyCar: { int k = r.ReadByte(); if (k < (int)VKind.Count) world.BuyCar((VKind)k, r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); break; } case Msg.SellCar: if (Guests == 0) world.SellCar(r.ReadInt32()); break; case Msg.Hook: world.Hook(p, r.ReadInt32()); break; case Msg.Hire: { bool on = r.ReadBoolean(); if (on) world.Hire(); else if (Guests == 0) world.Fire(); break; } case Msg.Repair: world.Repair(r.ReadInt32()); break; case Msg.Clean: world.Clean(r.ReadInt32()); break; case Msg.Stow: world.Stow(p); break; case Msg.Sleep: world.Sleep(p, r.ReadBoolean()); break; case Msg.Talk: world.Talk(p); break; case Msg.Hurt: p.sand = 0; break; case Msg.Rename: world.Rename(r.ReadInt32(), r.ReadString()); break; case Msg.Look: p.look = r.ReadInt32(); break; case Msg.Dig: world.DigBy(p, r.ReadSingle(), r.ReadSingle()); break; case Msg.Dump: world.Dump(p, r.ReadInt32()); break; case Msg.Remove: if (Guests == 0) world.Remove(r.ReadInt32()); break; case Msg.Buy: { int u = r.ReadByte(); if (u < (int)Up.Count) world.Buy((Up)u); break; } case Msg.Take: world.Take(p, r.ReadInt32()); break;
                case Msg.Role: world.Choose(p, r.ReadByte()); break; case Msg.Play: { int a = r.ReadByte(), x = r.ReadSByte(), y = r.ReadSByte(); world.Play(p, a, x, y); break; } case Msg.Alone: world.Alone(p, r.ReadInt32()); break; case Msg.Warm: world.Warm(p); break; case Msg.Curtain: world.Curtain(p, r.ReadBoolean()); break; case Msg.PullBoat: world.Pull(p); break; case Msg.Deco: { int k = r.ReadByte(); float a = r.ReadSingle(), b = r.ReadSingle(), y = r.ReadSingle(); world.Decorate(p, k, a, b, y); break; } case Msg.Undeco: { int i = r.ReadByte(), k = r.ReadByte(); world.Undecorate(p, i, k); break; } case Msg.Note: { r.ReadByte(); int i = r.ReadByte(), n = r.ReadByte(); if (i < 1 || i > 4 || n > 7) break; views.Note(p.id, i, n); Begin(Msg.Note).Write((byte)p.id); wr.Write((byte)i); wr.Write((byte)n); SendAll(false); break; }
                case Msg.Fetch: world.Fetch(r.ReadInt32()); break; case Msg.CampTake: world.TakeCamp(p); break;
                case Msg.Chat: Tell(pid, r.ReadString()); break;
                case Msg.Build: { int k = r.ReadByte(), x = r.ReadInt16(), z = r.ReadInt16(), ro = r.ReadByte(); if (k < (int)BKind.Count) world.Build((BKind)k, x, z, ro & 3); break; }
            }
        }

        void SendEvent(Ev e)
        {
            if (conn.Count == 0) return; if (e.k == EvKind.Built && world.byId.TryGetValue(e.a, out var b)) { Begin(Msg.BAdd); World.WriteB(wr, b); SendAllAlways(); } else if ((e.k == EvKind.Turned || e.k == EvKind.Moved || e.k == EvKind.Improved) && world.byId.TryGetValue(e.a, out var tb)) { Begin(Msg.BState); World.WriteB(wr, tb); SendAllAlways(); } else if (e.k == EvKind.Removed) { Begin(Msg.BDel).Write(e.a); SendAllAlways(); }
            if (e.k == EvKind.Linked) { var t = world.tracks.Find(q => q.id == e.a); if (t != null) { Begin(Msg.Track); World.WriteT(wr, t); SendAllAlways(); } }
            if (e.k == EvKind.Hung) { var t = world.ropes.Find(q => q.id == e.a); if (t != null) { Begin(Msg.Rope); World.WriteR(wr, t); SendAllAlways(); } }
            Begin(Msg.Event).Write((byte)e.k); wr.Write(e.a); wr.Write(e.b); wr.Write(e.x); wr.Write(e.y); wr.Write(e.z); SendAllAlways();
        }
        /// <summary>Has anything changed that the others see? Two states that differ must not give the same number, or a machine shows old contents at the guests.</summary>
        static long Hash(Building b) { unchecked { ulong h = 14695981039346656037UL; void A(int v) { h = (h ^ (uint)v) * 0x9E3779B97F4A7C15UL; h ^= h >> 29; h *= 0xBF58476D1CE4E5B9UL; h ^= h >> 32; } A(b.cargo); A(b.outCount); A(b.fed); A((b.on ? 1 : 0) | (b.fly > 0 ? 2 : 0) | (b.broken ? 4 : 0) | b.lv << 3); A(b.turn); A((int)(b.silt * 40)); foreach (int s in b.stock) A(s); A((int)b.outItem); return h == ulong.MaxValue ? 0 : (long)h; } } int healAt;

        void HostSend(float dt)
        {
            for (int i = joins.Count - 1; i >= 0; i--) { var j = joins[i]; if (j.data == null) continue; for (int k = 0; k < 24 && j.at < j.data.Length; k++) { int n = Mathf.Min(1000, j.data.Length - j.at); Begin(Msg.World).Write(j.data, j.at, n); SendTo(j.conn, true); j.at += n; } if (j.at >= j.data.Length) { Begin(Msg.WorldEnd); SendTo(j.conn, true); joins.RemoveAt(i); } }
            for (int i = kick.Count - 1; i >= 0; i--) { var k = kick[i]; k.t -= dt; kick[i] = k; if (k.t <= 0) { kick.RemoveAt(i); net.Kick(k.c); } }
            var f = world.f; if (conn.Count == 0) { while (f.dirtyQ.Count > 0) f.dirty[f.dirtyQ.Dequeue()] = false; foreach (var b in world.list) b.sent = -1; return; }
            tSend += dt; if (tSend > .066f)
            {
                tSend = 0; Begin(Msg.Players).Write((byte)world.players.Count); foreach (var p in world.players.Values) { wr.Write((byte)p.id); wr.Write((ushort)p.sand); wr.Write(Field.G(p.rich)); wr.Write(p.veh); wr.Write(p.ride); wr.Write(p.hose); PutP(p); } SendAll(false);
                if (world.cars.Count > 0 || carsSent) { carsSent = world.cars.Count > 0; Begin(Msg.Cars).Write((byte)world.cars.Count); foreach (var c in world.cars) { World.WriteV(wr, c); wr.Write(c.pitch); wr.Write(c.roll); wr.Write(c.steer); wr.Write(c.phys); wr.Write(c.speed); wr.Write(c.driver); wr.Write(c.blade); wr.Write(c.mate); wr.Write((byte)c.busy); } SendAll(!carsSent); }
                if (world.worms.Count > 0) { Begin(Msg.Worms).Write((byte)Mathf.Min(30, world.worms.Count)); for (int i = 0; i < world.worms.Count && i < 30; i++) { var w = world.worms[i]; wr.Write(w.id); wr.Write((byte)w.st); wr.Write(w.x); wr.Write(w.y); wr.Write(w.z); wr.Write(w.yaw); wr.Write((ushort)w.load); wr.Write(w.dock); wr.Write(w.xp); wr.Write(w.wild); wr.Write((ushort)w.hp); wr.Write((byte)w.rider); wr.Write(w.name); } SendAll(false); } else if (wormsSent) { Begin(Msg.Worms).Write((byte)0); SendAll(true); } wormsSent = world.worms.Count > 0;
                // sand that moved
                int left = Mathf.Min(48, f.dirtyQ.Count); while (left > 0) { int n = Mathf.Min(5, left); left -= n; Begin(Msg.Tiles).Write((byte)n); for (int i = 0; i < n; i++) { int t = f.dirtyQ.Dequeue(); f.dirty[t] = false; wr.Write((ushort)t); World.ForTile(t, q => { wr.Write(Field.Q(f.h[q])); wr.Write(Field.G(f.Top(q))); }); } SendAllAlways(); }
            }
            tTrain += dt; if (tTrain > .1f && world.tracks.Count > 0) { tTrain = 0; Begin(Msg.Trains).Write((byte)Mathf.Min(40, world.tracks.Count)); for (int i = 0; i < world.tracks.Count && i < 40; i++) { var t = world.tracks[i]; wr.Write(t.id); wr.Write(t.s); wr.Write(t.v); wr.Write((sbyte)t.dir); wr.Write((sbyte)t.at); wr.Write(t.off); wr.Write((byte)t.Total(t.load)); wr.Write((byte)t.Kind); wr.Write((ushort)t.Total(t.box[0])); wr.Write((ushort)t.Total(t.box[1])); } SendAll(false); }
            tRope += dt; if (tRope > .15f && world.ropes.Count > 0) { tRope = 0; foreach (var t in world.ropes) { Begin(Msg.Ropes).Write(t.id); wr.Write(t.s); wr.Write((ushort)t.Total(0)); wr.Write((ushort)t.Total(1)); World.WriteLoads(wr, t); SendAll(false); } }
            tBot += dt; if (tBot > .12f && (world.bots.Count > 0 || botsSent)) { tBot = 0; botsSent = world.bots.Count > 0; int n = 0; bool first = true; void Top() { Begin(Msg.Bots).Write(first); first = false; } Top(); foreach (var o in world.bots) { wr.Write(o.id); wr.Write((byte)o.job); wr.Write(o.x); wr.Write(o.z); wr.Write((byte)o.item); wr.Write((byte)o.load); wr.Write((byte)Mathf.Min(255, o.t * 20)); if (++n % 60 == 0) { SendAll(false); Top(); } } SendAll(!botsSent); }
            tBeast += dt; if (tBeast > .1f && (world.beasts.Count > 0 || beastsSent)) { tBeast = 0; beastsSent = world.beasts.Count > 0; int n = Mathf.Min(28, world.beasts.Count); Begin(Msg.Beasts).Write((byte)n); for (int i = 0; i < n; i++) World.WriteBeast(wr, world.beasts[i]); SendAll(!beastsSent); }
            tRate += dt; if (tRate > 2) { tRate = 0; int n = 0; bool first = true; void Head() { Begin(Msg.Rates).Write(first); first = false; } Head(); foreach (var b in world.list) if (b.rate > 0) { wr.Write(b.id); wr.Write(b.rate); wr.Write(b.worth); wr.Write((ushort)b.mix); if (++n % 80 == 0) { SendAll(true); Head(); } } if (n > 0 || ratesSent) SendAll(true); ratesSent = n > 0; }
            tStat += dt; if (tStat > .25f) { tStat = 0; Begin(Msg.Stat).Write(world.money); wr.Write(world.earned); wr.Write(world.relics); wr.Write((byte)world.eggs); wr.Write(world.calm); wr.Write(world.oasis); wr.Write(world.powerMade); wr.Write(world.powerUsed); foreach (int u in world.up) wr.Write((byte)u); foreach (int s in world.sold) wr.Write(s); wr.Write(world.time); wr.Write(world.storm); wr.Write(world.charge); wr.Write(world.rockets); wr.Write((byte)world.ending); wr.Write(world.f.LeftPart); for (int k = 0; k < 5; k++) wr.Write((ushort)(Mathf.Clamp01(world.f.LandPart(k)) * 65535)); wr.Write(world.done); wr.Write(world.stormIn); world.WriteBig(wr); world.WriteLife(wr); world.WriteAir(wr); world.WriteTrail(wr); world.WriteHome(wr); wr.Write((byte)myId); wr.Write(OpenGames.Code ?? ""); wr.Write((byte)OpenGames.Door); wr.Write((byte)world.players.Count); foreach (var p in world.players.Values) { wr.Write((byte)p.id); wr.Write(p.name); wr.Write(p.look); wr.Write(p.role); } SendAll(false); }
            tBoat += dt; if (tBoat > .1f && world.Boat != null) { bool any = false; foreach (var p in world.players.Values) if (p.id != myId && World.Below(p.y)) any = true; if (any) { tBoat = 0; var o = world.Boat; Begin(Msg.Boat).Write(o.x); wr.Write(o.z); wr.Write(o.yaw); wr.Write(o.speed); wr.Write(o.steer); wr.Write(o.driver); wr.Write(o.mate); wr.Write(o.auto); SendAll(false); } else tBoat = 0; }
            { int cs = world.CampSum; if (cs != campSent) { campSent = cs; Begin(Msg.Camp); world.CampOut(wr); SendAll(true); } }
            if (world.decoVer != decoSent) { decoSent = world.decoVer; Begin(Msg.Decos); world.WriteDeco(wr); SendAll(true); }
            tTable += dt; if (world.table.ver != tableSent || tTable > 3) { if (world.table.ver != tableSent || world.table.game != 0) { Begin(Msg.Table); world.table.Write(wr); SendAll(true); } tableSent = world.table.ver; tTable = 0; }
            SendDeeds(dt); tState += dt; if (tState > .25f) { tState = 0; if (world.list.Count > 0) for (int k = world.list.Count / 80 + 1; k > 0; k--) { healAt = (healAt + 1) % world.list.Count; if (world.list[healAt].kind != BKind.Belt) world.list[healAt].sent = -1; } /* each machine again every 20 s, whatever happened */ foreach (var b in world.list) if (b.kind != BKind.Belt) { long h = Hash(b); if (h != b.sent) { b.sent = h; Begin(Msg.BState); World.WriteB(wr, b); SendAll(true); } } }
            if (world.beltTick != lastBelt)
            {
                lastBelt = world.beltTick; int n = 0; Begin(Msg.Belts); int idx = 0, belts = 0; foreach (var b in world.list) if (b.kind == BKind.Belt) belts++; fullAt = belts > 0 ? (fullAt + 12) % belts : 0;   // a few unchanged ones each time, in case a packet got lost
                foreach (var b in world.list) { if (b.kind != BKind.Belt) continue; int s = (int)b.slot[0] | (int)b.slot[1] << 4 | (int)b.slot[2] << 8 | (int)b.slot[3] << 12 | b.moved << 16; bool turn = idx >= fullAt && idx < fullAt + 12; idx++; if (s == b.sent && !turn) continue; b.sent = s; wr.Write(b.id); wr.Write((ushort)s); wr.Write(b.moved); if (++n == 150) { SendAll(false); n = 0; Begin(Msg.Belts); } } if (n > 0) SendAll(false);
            }
        }
        int hostId = 1; float tRope; bool wormsSent, carsSent; int lastVeh, lastRide; readonly HashSet<int> seen = new HashSet<int>();

        void FromHost(BinaryReader r)
        {
            var m = (Msg)r.ReadByte(); switch (m)
            {
                case Msg.World: { var b = r.ReadBytes((int)(r.BaseStream.Length - 1)); inbox.Write(b, 0, b.Length); status = L.T("Receiving the desert... ", "Λήψη της ερήμου... ") + inbox.Length / 1024 + " KB"; return; }
                case Msg.WorldEnd: { inbox.Position = 0; using var z = new DeflateStream(inbox, CompressionMode.Decompress, true); using var b = new BinaryReader(z); int id = b.ReadInt32(); var w = new World(); if (!w.Read(b)) { Leave("version"); return; } myId = id; slot = -1; joining = false; garage.Clear(); following = false; now_ = null; tries.Clear(); Open(w); Back_(); if (Me.role != 0) { Begin(Msg.Role).Write(Me.role); SendTo(0, true); } inbox.SetLength(0); lastVeh = lastRide = 0; foreach (var q in early) q(); early.Clear(); return; }
                case Msg.Again: playing = false; joining = true; inbox.SetLength(0); early.Clear(); hud.Begin(); status = L.T("On to the next desert...", "Πάμε στην επόμενη έρημο..."); return;
                case Msg.Kicked: Leave(L.T("The host has sent you away", "Ο οικοδεσπότης σε έβγαλε από το παιχνίδι")); return;
                case Msg.Reject: { bool v = r.ReadBoolean(); if (!v && following) { TryFailed(); return; } Leave(v ? L.T("The host has another version of the game", "Ο οικοδεσπότης έχει άλλη έκδοση του παιχνιδιού") : L.T("The crew is full", "Η παρέα είναι πλήρης")); return; }
            }
            if (!playing) { if (m == Msg.Tiles || m == Msg.BState || m == Msg.BAdd || m == Msg.BDel || m == Msg.Event || m == Msg.Track || m == Msg.Rope) { var d = ((MemoryStream)r.BaseStream).ToArray(); early.Add(() => { using var q = new BinaryReader(new MemoryStream(d)); FromHost(q); }); } return; }
            switch (m)
            {
                case Msg.Stat: world.money = r.ReadInt64(); world.earned = r.ReadInt64(); world.relics = r.ReadInt32(); world.eggs = r.ReadByte(); world.calm = r.ReadBoolean(); world.oasis = r.ReadSingle(); world.powerMade = r.ReadInt32(); world.powerUsed = r.ReadInt32(); for (int i = 0; i < world.up.Length; i++) world.up[i] = r.ReadByte(); for (int i = 0; i < world.sold.Length; i++) world.sold[i] = r.ReadInt32(); { float t = r.ReadSingle(); if (Mathf.Abs(t - world.time) > .5f) world.time = t; } world.storm = r.ReadSingle(); world.charge = r.ReadSingle(); world.rockets = r.ReadInt32(); world.ending = r.ReadByte(); world.seen = r.ReadSingle(); for (int k = 0; k < 5; k++) world.f.landLeft[k] = r.ReadUInt16() / 65535.0 * world.f.landAll[k]; world.done = r.ReadByte(); world.stormIn = r.ReadSingle(); world.ReadBig(r); world.ReadLife(r); world.ReadAir(r); world.ReadTrail(r); world.ReadHome(r, myId); hostId = r.ReadByte(); hostCode = r.ReadString(); hostDoor = r.ReadByte(); for (int n = r.ReadByte(); n > 0; n--) { int id = r.ReadByte(); string nm = r.ReadString(); int lk = r.ReadInt32(); byte ro = r.ReadByte(); if (world.players.TryGetValue(id, out var q)) { q.name = nm; if (id != myId) { q.look = lk; q.role = ro; } } } break;
                case Msg.Camp: world.CampIn(r); break;
                case Msg.Cars: { int n = r.ReadByte(); seen.Clear(); for (int i = 0; i < n; i++) { var c = World.ReadV(r); c.pitch = r.ReadSingle(); c.roll = r.ReadSingle(); c.steer = r.ReadSingle(); c.phys = r.ReadBoolean(); c.speed = r.ReadSingle(); c.driver = r.ReadInt32(); c.blade = r.ReadBoolean(); c.mate = r.ReadInt32(); c.busy = r.ReadByte(); seen.Add(c.id); int q = world.cars.FindIndex(o => o.id == c.id); if (q < 0) world.cars.Add(c); else if (c.driver == myId && Me.veh == c.id) { var o = world.cars[q]; o.driver = myId; o.mate = c.mate; o.busy = c.busy; for (int k = 0; k < c.box.Length; k++) o.box[k] = c.box[k]; } else world.cars[q] = c; } world.cars.RemoveAll(o => !seen.Contains(o.id)); break; }
                case Msg.Beasts: { int n = r.ReadByte(); seen.Clear(); for (int i = 0; i < n; i++) { var b = World.ReadBeast(r); seen.Add(b.id); int q = world.beasts.FindIndex(o => o.id == b.id); if (q < 0) world.beasts.Add(b); else world.beasts[q] = b; } world.beasts.RemoveAll(o => !seen.Contains(o.id)); break; } case Msg.Voice: { int id = r.ReadByte(); ushort sq = r.ReadUInt16(); var d = r.ReadBytes(Voice.Bytes); if (d.Length == Voice.Bytes) voice.Hear(id, sq, d, 0); break; }
                case Msg.Tiles: { int n = r.ReadByte(); for (int i = 0; i < n; i++) { int t = r.ReadUInt16(); World.ForTile(t, q => world.f.Show(q, Field.UQ(r.ReadUInt16()), Field.UG(r.ReadByte()))); } while (world.f.dirtyQ.Count > 0) world.f.dirty[world.f.dirtyQ.Dequeue()] = false; break; }
                case Msg.BAdd: { var b = World.ReadB(r); if (!world.byId.ContainsKey(b.id)) world.Add(b); break; }
                case Msg.BDel: if (world.byId.TryGetValue(r.ReadInt32(), out var x)) { if (x.kind == BKind.Station) world.DropTracks(x.id); if (World.Roped(x.kind)) world.Unhang(x.id); world.Drop(x); } break;
                case Msg.Track: { var t = World.ReadT(r); if (!world.tracks.Exists(q => q.id == t.id)) world.AddTrack(t); break; }
                case Msg.Rope: { var t = World.ReadR(r); if (!world.ropes.Exists(q => q.id == t.id)) world.ropes.Add(t); break; }
                case Msg.Ropes: { int id = r.ReadInt32(); float s = r.ReadSingle(); int ba = r.ReadUInt16(), bb = r.ReadUInt16(); var t = world.ropes.Find(q => q.id == id); if (t == null) break; t.s = s; System.Array.Clear(t.box[0], 0, 4); System.Array.Clear(t.box[1], 0, 4); t.box[0][1] = ba; t.box[1][1] = bb; World.ReadLoads(r, t); break; }
                case Msg.Trains: for (int n = r.ReadByte(); n > 0; n--) { int id = r.ReadInt32(); float s = r.ReadSingle(), v = r.ReadSingle(); int di = r.ReadSByte(), at = r.ReadSByte(); bool off = r.ReadBoolean(); int lo = r.ReadByte(), ki = r.ReadByte(), ba = r.ReadUInt16(), bb = r.ReadUInt16(); var t = world.tracks.Find(q => q.id == id); if (t == null) continue; t.s = s; t.v = v; t.dir = di; t.at = at; t.off = off; t.shown = lo; t.shownItem = ki; t.boxA = ba; t.boxB = bb; } break;
                case Msg.Bots: { if (r.ReadBoolean()) world.bots.RemoveAll(o => !world.byId.ContainsKey(o.hub)); while (r.BaseStream.Position < r.BaseStream.Length) { int id = r.ReadInt32(); var o = world.bots.Find(q => q.id == id); if (o == null) world.bots.Add(o = new Bot { id = id, hub = id / 4, n = id % 4 }); o.job = (BotJob)r.ReadByte(); o.x = r.ReadSingle(); o.z = r.ReadSingle(); o.item = (Item)r.ReadByte(); o.load = r.ReadByte(); o.t = r.ReadByte() / 20f; } break; }
                case Msg.Rates: { if (r.ReadBoolean()) foreach (var b in world.list) { b.rate = b.worth = 0; b.mix = 0; } while (r.BaseStream.Position < r.BaseStream.Length) { int id = r.ReadInt32(); float a = r.ReadSingle(), c = r.ReadSingle(); int mx = r.ReadUInt16(); if (world.byId.TryGetValue(id, out var b)) { b.rate = a; b.worth = c; b.mix = mx; } } break; }
                case Msg.BState: { var n = World.ReadB(r); if (world.byId.TryGetValue(n.id, out var b)) { int was = b.rot; world.Shift(b, n.x, n.z, n.rot); b.lv = n.lv; b.stock = n.stock; b.outItem = n.outItem; b.outCount = n.outCount; b.on = n.on; b.turn = n.turn; b.fed = n.fed; b.work = n.work; b.fly = n.fly; b.cargo = n.cargo; b.y = n.y; b.broken = n.broken; b.silt = n.silt; b.made = n.made; b.wash = n.wash; b.by = n.by; if (b.kind == BKind.Belt && was != n.rot) world.layout++; } break; }
                case Msg.Belts: beltAt = Time.time; foreach (var b in world.list) if (b.kind == BKind.Belt) b.moved = 0; while (r.BaseStream.Position < r.BaseStream.Length) { int id = r.ReadInt32(), s = r.ReadUInt16(); byte mv = r.ReadByte(); if (world.byId.TryGetValue(id, out var b) && b.slot != null) { for (int i = 0; i < 4; i++) b.slot[i] = (Item)(s >> i * 4 & 15); b.moved = mv; } } break;
                case Msg.Worms: { int n = r.ReadByte(); seen.Clear(); for (int i = 0; i < n; i++) { int id = r.ReadInt32(); seen.Add(id); var w = world.worms.Find(o => o.id == id); if (w == null) { w = new Worm { id = id }; world.worms.Add(w); } w.st = (WormState)r.ReadByte(); w.x = r.ReadSingle(); w.y = r.ReadSingle(); w.z = r.ReadSingle(); w.yaw = r.ReadSingle(); w.load = r.ReadUInt16(); w.dock = r.ReadInt32(); w.xp = r.ReadInt32(); w.wild = r.ReadBoolean(); w.hp = r.ReadUInt16(); w.rider = r.ReadByte(); w.name = r.ReadString(); } world.worms.RemoveAll(o => !seen.Contains(o.id)); break; }
                case Msg.Players: { int n = r.ReadByte(); seen.Clear(); for (int i = 0; i < n; i++) { int id = r.ReadByte(), sand = r.ReadUInt16(), ri = r.ReadByte(), veh = r.ReadInt32(), ride = r.ReadInt32(), hose = r.ReadInt32(); seen.Add(id); if (!world.players.TryGetValue(id, out var p)) world.players[id] = p = new Player { id = id, name = "Baron " + id }; p.hose = hose; p.sand = sand; p.rich = Field.UG((byte)ri); if (id != myId) { p.veh = veh; p.ride = ride; } else { if (veh != lastVeh) { lastVeh = veh; p.veh = veh; } if (ride != lastRide) { lastRide = ride; p.ride = ride; } } if (id == myId) GetP(r, tmpP); else { GetP(r, p); p.tool = (byte)world.Tool; } } foreach (int id in new List<int>(world.players.Keys)) if (!seen.Contains(id) && id != myId) world.players.Remove(id); break; }
                case Msg.Table: world.table.Read(r); break; case Msg.Decos: world.ReadDeco(r); break; case Msg.Note: { int id = r.ReadByte(), i = r.ReadByte(), n = r.ReadByte(); if (id != myId) views.Note(id, i, n); break; }
                case Msg.Boat: { var o = world.Boat; float bx = r.ReadSingle(), bz = r.ReadSingle(), y = r.ReadSingle(), s = r.ReadSingle(), st = r.ReadSingle(); int dr = r.ReadInt32(), ma = r.ReadInt32(); bool au = r.ReadBoolean(); if (o == null) break; o.mate = ma; o.auto = au; bool mine = dr == myId && o.driver == myId; o.driver = dr; if (mine) break; o.x = bx; o.z = bz; o.yaw = y; o.speed = s; o.steer = st; break; }
                case Msg.Chat: { int id = r.ReadByte(); string s = Tidy(r.ReadString()); hud.Heard(world.players.TryGetValue(id, out var q) ? q.name : "?", s, false); sfx.Play("find", .4f); break; } case Msg.Deeds: world.ReadDeeds(r); break;
                case Msg.Event: { var e = new Ev { k = (EvKind)r.ReadByte(), a = r.ReadInt32(), b = r.ReadInt32(), x = r.ReadSingle(), y = r.ReadSingle(), z = r.ReadSingle() }; OnEvent(e); break; }
            }
        }
        readonly Player tmpP = new Player(); readonly List<Action> early = new List<Action>();
    }
}
