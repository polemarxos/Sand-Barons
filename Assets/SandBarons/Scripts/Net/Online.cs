using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Text;
namespace SandBarons
{
    /// <summary>A game of one's own on the internet: the computer of whoever opens it runs everything, the list server shows it to others and hands the messages on. Nobody has to open a port.</summary>
    public class OnlineTransport : ITransport
    {
        public static string Server = "boardgamesagk.duckdns.org"; public static int Port = 1884; public const string Root = "bg/sandbarons/v1/"; public const string Letters = "ABCDEFGHJKLMNPRSTUVWXYZ";
        const byte KHello = 1, KWelcome = 2, KBye = 3, KBatch = 4, KLoose = 5, KPing = 6, KAgain = 7, KNo = 8; const int Window = 220000, Bite = 24000;
        class Peer { public int id; public string cid; public bool up; public double heard, pinged, asked, tried; public int next, got, sent; public readonly SortedDictionary<int, byte[]> keep = new SortedDictionary<int, byte[]>(); public int kept; public readonly Queue<byte[]> queue = new Queue<byte[]>(); public readonly MemoryStream loose = new MemoryStream(); public readonly SortedDictionary<int, byte[]> early = new SortedDictionary<int, byte[]>(); }
        readonly MqttLink link; readonly bool host; readonly int version; readonly string me; readonly List<Peer> peers = new List<Peer>(); readonly List<NetEvent> events = new List<NetEvent>(); readonly HashSet<string> away = new HashSet<string>(); readonly Stopwatch clock = Stopwatch.StartNew(); double toldAt = -99, flushAt; bool told, closed; int nextId = 1;
        public string Code { get; private set; } public bool IsHost => host; public string Status { get; private set; } = ""; public bool Online => link.Up;
        /// <summary>What the list shows of this game, or null when it is not to be listed.</summary>
        public Func<byte[]> Info; /// <summary>False: nobody new gets in, not even with the code.</summary>
        public Func<bool> Open;
        static string Name(int n) { var b = new StringBuilder(); var r = Guid.NewGuid().ToByteArray(); for (int i = 0; i < n; i++) b.Append(Letters[r[i] % Letters.Length]); return b.ToString(); }
        /// <summary>Small letters, blanks and dashes do not matter.</summary>
        public static string Clean(string s) { var b = new StringBuilder(); foreach (char c in (s ?? "").ToUpperInvariant()) if (Letters.IndexOf(c) >= 0) b.Append(c); return b.ToString(); }
        public static OnlineTransport Host(int version, string code = null) => new OnlineTransport(true, code ?? Name(5), version); /// <summary>The host has answered.</summary>
        public bool Reached => !host && peers.Count > 0 && peers[0].up; public static OnlineTransport Connect(string code, int version) => new OnlineTransport(false, Clean(code), version);
        OnlineTransport(bool h, string code, int v)
        {
            host = h; Code = code; version = v; me = Name(10); link = h ? new MqttLink(Server, Port, "sb-" + me, Root + "open/" + code, Root + "r/" + code + "/h") : new MqttLink(Server, Port, "sb-" + me, null, Root + "r/" + code + "/c/" + me); if (!h) peers.Add(new Peer { id = 0, cid = "", heard = 0 });
        }
        double Now => clock.Elapsed.TotalSeconds;
        void Raw(Peer p, byte kind, int n, byte[] d = null, int len = 0) { var m = new MemoryStream(); if (!host) { var b = Encoding.ASCII.GetBytes(me); m.Write(b, 0, 10); } m.WriteByte(kind); m.WriteByte((byte)n); m.WriteByte((byte)(n >> 8)); m.WriteByte((byte)(n >> 16)); if (len > 0) m.Write(d, 0, len); link.Publish(Root + "r/" + Code + (host ? "/c/" + p.cid : "/h"), m.GetBuffer(), (int)m.Length); }
        public void Send(int conn, byte[] data, int len, bool reliable)
        {
            var p = peers.Find(q => q.id == conn); if (p == null || !p.up || len > 60000) return; if (!reliable) { if (p.loose.Length > 60000 || link.Waiting > 90000) return; p.loose.WriteByte((byte)len); p.loose.WriteByte((byte)(len >> 8)); p.loose.Write(data, 0, len); return; }
            var c = new byte[len + 2]; c[0] = (byte)len; c[1] = (byte)(len >> 8); Buffer.BlockCopy(data, 0, c, 2, len); p.queue.Enqueue(c);
        }
        void Flush(Peer p)
        {
            while (p.queue.Count > 0 && p.kept < Window) { var m = new MemoryStream(); while (p.queue.Count > 0 && (m.Length == 0 || m.Length + p.queue.Peek().Length < Bite)) { var q = p.queue.Dequeue(); m.Write(q, 0, q.Length); } var b = m.ToArray(); p.keep[p.next] = b; p.kept += b.Length; Raw(p, KBatch, p.next++, b, b.Length); }
            if (p.loose.Length > 0) { Raw(p, KLoose, 0, p.loose.GetBuffer(), (int)p.loose.Length); p.loose.SetLength(0); }
        }
        void Unpack(Peer p, byte[] d, int at) { while (at + 2 <= d.Length) { int n = d[at] | d[at + 1] << 8; at += 2; if (at + n > d.Length) return; var c = new byte[n]; Buffer.BlockCopy(d, at, c, 0, n); at += n; events.Add(new NetEvent { type = NetEv.Data, conn = p.id, data = c, len = n }); } }
        void Drop(Peer p, bool say, int why = 0) { if (say) for (int i = 0; i < 2; i++) Raw(p, KBye, why); if (p.up || !host) events.Add(new NetEvent { type = NetEv.Disconnected, conn = p.id }); peers.Remove(p); }
        void Handle(byte[] d)
        {
            int at = 0; Peer p; if (host) { if (d.Length < 14) return; string cid = Encoding.ASCII.GetString(d, 0, 10); foreach (char c in cid) if (Letters.IndexOf(c) < 0) return; at = 10; p = peers.Find(q => q.cid == cid); int n0 = d[11] | d[12] << 8; if (p == null) { if (d[10] != KHello) return; p = new Peer { cid = cid }; if (n0 != version || away.Contains(cid) || Open != null && !Open()) { Raw(p, KNo, n0 != version ? 1 : 0); return; } p.id = nextId++; p.up = true; p.heard = Now; peers.Add(p); events.Add(new NetEvent { type = NetEv.Connected, conn = p.id }); } }
            else { if (d.Length < 4 || peers.Count == 0) return; p = peers[0]; }
            byte kind = d[at]; int n = d[at + 1] | d[at + 2] << 8 | d[at + 3] << 16; at += 4; p.heard = Now; switch (kind)
            {
                case KHello: if (host) Raw(p, KWelcome, 0); break; case KWelcome: if (!host && !p.up) { p.up = true; Status = "Connected"; events.Add(new NetEvent { type = NetEv.Connected, conn = 0 }); } break;
                case KNo: if (!host && !p.up) { Status = n == 1 ? "version" : "closed"; Drop(p, false); } break; case KBye: if (!host) Status = n == 1 ? "silent" : "bye"; Drop(p, false); break; case KLoose: if (p.up) Unpack(p, d, at); break;
                case KBatch:
                    if (!p.up || n < p.got) break; if (n > p.got) { if (p.early.Count < 200) { var c = new byte[d.Length - at]; Buffer.BlockCopy(d, at, c, 0, c.Length); p.early[n] = c; } Again(p); break; }
                    Unpack(p, d, at); p.got++; while (p.early.TryGetValue(p.got, out var e)) { p.early.Remove(p.got); Unpack(p, e, 0); p.got++; } break;
                // n: how far the other side has come; behind it: how far it has sent
                case KPing: Had(p, n); if (d.Length >= at + 3) { int his = d[at] | d[at + 1] << 8 | d[at + 2] << 16; if (his > p.got) Again(p); } break;
                case KAgain: Had(p, n); if (Now - p.tried < .25) break; p.tried = Now; int k = 0; foreach (var b in p.keep) { Raw(p, KBatch, b.Key, b.Value, b.Value.Length); if (++k >= 6) break; } break;
            }
        }
        void Had(Peer p, int n) { while (p.keep.Count > 0) { int f = 0; byte[] b = null; foreach (var q in p.keep) { f = q.Key; b = q.Value; break; } if (f >= n) break; p.keep.Remove(f); p.kept -= b.Length; } }
        void Again(Peer p) { if (Now - p.asked < .3) return; p.asked = Now; Raw(p, KAgain, p.got); }
        public void Poll(List<NetEvent> into)
        {
            while (link.In.TryDequeue(out var m)) if (m.data.Length > 0) Handle(m.data); double t = Now;
            if (!host && peers.Count > 0 && !peers[0].up) { var p = peers[0]; Status = link.Up ? "Waiting for the host" : link.Why != "" ? "server" : "Connecting"; if (link.Up && t - p.pinged > .7) { p.pinged = t; Raw(p, KHello, version); } if (t > 16) { Status = link.Ever ? "nobody" : "server"; Drop(p, false); } }
            if (t - flushAt > .022) { flushAt = t; for (int i = peers.Count - 1; i >= 0; i--) { var p = peers[i]; if (!p.up) continue; Flush(p); if (t - p.pinged > (p.kept > 0 || p.got != p.sent ? .35 : 1.5)) { p.pinged = t; p.sent = p.got; Raw(p, KPing, p.got, new[] { (byte)p.next, (byte)(p.next >> 8), (byte)(p.next >> 16) }, 3); } if (t - p.heard > 32) Drop(p, true, 1); /* 1 = you were silent for too long, come again; the host has not left. Longer than a hanging line needs to be laid anew */ } }
            if (host && t - toldAt > 8 && link.Up) { toldAt = t; Tell(); } into.AddRange(events); events.Clear();
        }
        /// <summary>The door has changed: put it in the list, or take it out, at once.</summary>
        public void Retell() => toldAt = -99;
        void Tell() { var d = Info?.Invoke(); if (d == null) { if (told) link.Publish(Root + "open/" + Code, new byte[0], 0, true); told = false; return; } told = true; var m = new MemoryStream(); using (var o = new BinaryWriter(m, Encoding.UTF8, true)) { o.Write((ushort)version); o.Write(DateTimeOffset.UtcNow.ToUnixTimeSeconds()); o.Write(d); } link.Publish(Root + "open/" + Code, m.GetBuffer(), (int)m.Length, true); }
        public void Kick(int conn) { var p = peers.Find(q => q.id == conn); if (p == null) return; Flush(p); away.Add(p.cid); Drop(p, true); }
        public void Close() { if (closed) return; closed = true; foreach (var p in peers) if (p.up) for (int i = 0; i < 2; i++) Raw(p, KBye, 0); if (host) link.Publish(Root + "open/" + Code, new byte[0], 0, true); link.Close(); }
    }

    /// <summary>The host listens on both ways at once: over the list server and on the network at home. To the game it is one.</summary>
    public class BothTransport : ITransport
    {
        public readonly OnlineTransport web; public readonly ITransport home; readonly List<NetEvent> t = new List<NetEvent>(); public BothTransport(OnlineTransport w, ITransport h) { web = w; home = h; } public bool IsHost => true; public string Status => web.Status;
        public void Send(int c, byte[] d, int n, bool r) { if ((c & 1) == 0) web.Send(c >> 1, d, n, r); else home?.Send(c >> 1, d, n, r); } public void Kick(int c) { if ((c & 1) == 0) web.Kick(c >> 1); else home?.Kick(c >> 1); } public void Close() { web.Close(); home?.Close(); }
        public void Poll(List<NetEvent> into) { t.Clear(); web.Poll(t); foreach (var e in t) { var q = e; q.conn = e.conn << 1; into.Add(q); } if (home == null) return; t.Clear(); home.Poll(t); foreach (var e in t) { var q = e; q.conn = e.conn << 1 | 1; into.Add(q); } }
    }

    /// <summary>Reads the list of open games from the server.</summary>
    public class OnlineList
    {
        public class Entry { public string code; public byte[] info; public double seen; } readonly MqttLink link; readonly int version; readonly Stopwatch clock = Stopwatch.StartNew(); public readonly Dictionary<string, Entry> All = new Dictionary<string, Entry>(); int turn; public bool Up => link.Up; public bool Failed => !link.Up && link.Why != "";
        public OnlineList(int v) { version = v; link = new MqttLink(OnlineTransport.Server, OnlineTransport.Port, "sbl-" + Guid.NewGuid().ToString("N").Substring(0, 12), null, OnlineTransport.Root + "open/+"); }
        public void Tick()
        {
            double t = clock.Elapsed.TotalSeconds; if (link.Turn != turn) { turn = link.Turn; All.Clear(); } while (link.In.TryDequeue(out var m)) { string c = m.topic.Substring(m.topic.LastIndexOf('/') + 1); if (c.Length != 5 || OnlineTransport.Clean(c) != c) continue; if (m.data.Length < 12) { All.Remove(c); continue; } int v = m.data[0] | m.data[1] << 8; if (v != version) continue; if (m.kept && Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - BitConverter.ToInt64(m.data, 2)) > 60) continue; if (All.Count > 300 && !All.ContainsKey(c)) continue; var i = new byte[m.data.Length - 10]; Buffer.BlockCopy(m.data, 10, i, 0, i.Length); All[c] = new Entry { code = c, info = i, seen = t }; }
            List<string> old = null; foreach (var e in All) if (t - e.Value.seen > 26) (old ??= new List<string>()).Add(e.Key); if (old != null) foreach (var k in old) All.Remove(k);
        }
        public void Close() => link.Close();
    }
}
