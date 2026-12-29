using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Steamworks;
using Steamworks.Data;
using UnityEngine;

namespace SandBarons
{
    /// <summary>Steam client, friends lobby and invites. Windows only; everything is skipped when Steam is missing.</summary>
    public static class SteamService
    {
        public const uint AppId = 480; // Spacewar test id until the game has its own
        public static bool Ready { get; private set; }
        public static string Error = "";
        public static Lobby? CurrentLobby;
        public static Action<SteamId> OnJoinHost;   // a lobby was joined: connect to its owner

        public static void Init()
        {
            if (Ready) return;
            if (Application.platform != RuntimePlatform.WindowsPlayer && Application.platform != RuntimePlatform.WindowsEditor)
            { Error = "Steam is only used on Windows"; return; }
            try
            {
                SteamClient.Init(AppId, true);
                Ready = SteamClient.IsValid;
                if (!Ready) { Error = "Steam not running"; return; }
                SteamNetworkingUtils.InitRelayNetworkAccess();
                SteamFriends.OnGameLobbyJoinRequested += (lobby, friend) => Join(lobby);
                SteamMatchmaking.OnLobbyEntered += lobby =>
                {
                    CurrentLobby = lobby;
                    if (lobby.Owner.Id != SteamClient.SteamId) OnJoinHost?.Invoke(lobby.Owner.Id);
                };
                Debug.Log("[Steam] ready as " + SteamClient.Name);
            }
            catch (Exception e) { Error = "Steam: " + e.Message; Ready = false; }
        }

        public static string Name => Ready ? SteamClient.Name : null;
        public static SteamId Me => Ready ? SteamClient.SteamId : default;

        public static void Tick()
        {
            if (!Ready) return;
            try { SteamClient.RunCallbacks(); } catch (Exception e) { Debug.LogWarning(e); }
        }

        public static async void CreateLobby(int max)
        {
            if (!Ready) return;
            var l = await SteamMatchmaking.CreateLobbyAsync(max);
            if (!l.HasValue) { Error = "Could not create a Steam lobby"; return; }
            var lobby = l.Value;
            Door(lobby);
            lobby.SetData("game", "sandbarons");
            lobby.SetData("proto", Proto.Version.ToString());
            CurrentLobby = lobby;
        }

        /// <summary>0 everybody sees the game in the list, 1 only friends, 2 nobody new gets in.</summary>
        public static int Mode = 0;
        static void Door(Lobby l) { if (Mode == 0) l.SetPublic(); else l.SetFriendsOnly(); l.SetJoinable(Mode < 2); }
        public static void SetMode(int m) { Mode = m; if (Ready && CurrentLobby.HasValue && CurrentLobby.Value.Owner.Id == SteamClient.SteamId) try { Door(CurrentLobby.Value); } catch (Exception e) { Debug.LogWarning(e); } }
        /// <summary>What stands next to the game in the list.</summary>
        public static void Tell(string host, int players, int licence, int left, int tier) { if (!Ready || !CurrentLobby.HasValue) return; try { var l = CurrentLobby.Value; l.SetData("host", host); l.SetData("n", players.ToString()); l.SetData("lic", licence.ToString()); l.SetData("left", left.ToString()); l.SetData("tier", tier.ToString()); } catch (Exception e) { Debug.LogWarning(e); } }
        static bool looking;
        /// <summary>Games that anybody can join, and those of friends.</summary>
        public static async void Find(List<OpenGame> into)
        {
            if (!Ready || looking) return; looking = true; try
            {
                var got = new List<Lobby>(); foreach (var f in SteamFriends.GetFriends()) { if (!f.IsPlayingThisGame) continue; var g = f.GameInfo; if (g.HasValue && g.Value.Lobby.HasValue) { var l = g.Value.Lobby.Value; l.Refresh(); if (l.GetData("game") == "sandbarons") got.Add(l); } } int friends = got.Count;
                var open = await SteamMatchmaking.LobbyList.FilterDistanceWorldwide().WithKeyValue("game", "sandbarons").WithKeyValue("proto", Proto.Version.ToString()).WithSlotsAvailable(1).WithMaxResults(40).RequestAsync(); if (open != null) foreach (var l in open) if (!got.Exists(o => o.Id == l.Id)) got.Add(l);
                into.RemoveAll(o => !o.lan); for (int i = 0; i < got.Count; i++) { var l = got[i]; if (l.GetData("proto") != Proto.Version.ToString()) continue; int V(string k) { int.TryParse(l.GetData(k), out int v); return v; } string n = l.GetData("host"); if (string.IsNullOrEmpty(n)) continue; var lobby = l; into.Add(new OpenGame { name = n.Length > 24 ? n.Substring(0, 24) : n, players = V("n"), licence = V("lic"), left = V("left"), tier = V("tier"), friend = i < friends, join = () => Join(lobby) }); }
            }
            catch (Exception e) { Debug.LogWarning("[Steam] list: " + e.Message); }
            looking = false;
        }

        public static void Invite()
        {
            if (Ready && CurrentLobby.HasValue) SteamFriends.OpenGameInviteOverlay(CurrentLobby.Value.Id);
        }

        static async void Join(Lobby lobby)
        {
            var r = await lobby.Join();
            if (r != RoomEnter.Success) Error = "Could not join lobby: " + r;
        }

        /// <summary>Started from an invite while the game was closed: "+connect_lobby &lt;id&gt;".</summary>
        public static void CheckLaunchInvite()
        {
            if (!Ready) return;
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++)
                if (a[i] == "+connect_lobby" && ulong.TryParse(a[i + 1], out var id))
                    JoinById(id);
        }

        static async void JoinById(ulong id)
        {
            var l = await SteamMatchmaking.JoinLobbyAsync(id);
            if (!l.HasValue) Error = "Could not join the invited lobby";
        }

        public static void LeaveLobby()
        {
            try { CurrentLobby?.Leave(); } catch { }
            CurrentLobby = null;
        }

        public static void Shutdown()
        {
            if (!Ready) return;
            LeaveLobby();
            try { SteamClient.Shutdown(); } catch { }
            Ready = false;
        }
    }

    /// <summary>Steam Datagram Relay P2P: host listens on a relay socket, clients connect to the host's SteamId.</summary>
    public class SteamTransport : ITransport
    {
        readonly bool host;
        HostSocket hostSock;
        ClientConn client;
        readonly List<NetEvent> queue = new List<NetEvent>();
        public bool IsHost => host;
        public string Status { get; private set; } = "";

        class HostSocket : SocketManager
        {
            public SteamTransport t;
            public readonly Dictionary<uint, int> ids = new Dictionary<uint, int>();
            public readonly Dictionary<int, Connection> conns = new Dictionary<int, Connection>();
            int next = 1; public readonly HashSet<ulong> away = new HashSet<ulong>(); public readonly Dictionary<int, ulong> who = new Dictionary<int, ulong>();
            public override void OnConnecting(Connection c, ConnectionInfo info) { if (away.Contains(info.Identity.SteamId.Value)) c.Close(); else c.Accept(); }
            public override void OnConnected(Connection c, ConnectionInfo info)
            {
                base.OnConnected(c, info);
                int id = next++;
                ids[c.Id] = id; conns[id] = c; who[id] = info.Identity.SteamId.Value;
                t.queue.Add(new NetEvent { type = NetEv.Connected, conn = id });
            }
            public override void OnDisconnected(Connection c, ConnectionInfo info)
            {
                base.OnDisconnected(c, info);
                if (ids.TryGetValue(c.Id, out int id)) { ids.Remove(c.Id); conns.Remove(id); t.queue.Add(new NetEvent { type = NetEv.Disconnected, conn = id }); }
            }
            public override void OnMessage(Connection c, NetIdentity identity, IntPtr data, int size, long messageNum, long recvTime, int channel)
            {
                if (!ids.TryGetValue(c.Id, out int id)) return;
                var b = new byte[size];
                Marshal.Copy(data, b, 0, size);
                t.queue.Add(new NetEvent { type = NetEv.Data, conn = id, data = b, len = size });
            }
        }

        class ClientConn : ConnectionManager
        {
            public SteamTransport t;
            public override void OnConnected(ConnectionInfo info) { base.OnConnected(info); t.Status = "Connected"; t.queue.Add(new NetEvent { type = NetEv.Connected, conn = 0 }); }
            public override void OnDisconnected(ConnectionInfo info) { base.OnDisconnected(info); t.Status = "Disconnected: " + info.EndReason; t.queue.Add(new NetEvent { type = NetEv.Disconnected, conn = 0 }); }
            public override void OnMessage(IntPtr data, int size, long messageNum, long recvTime, int channel)
            {
                var b = new byte[size];
                Marshal.Copy(data, b, 0, size);
                t.queue.Add(new NetEvent { type = NetEv.Data, conn = 0, data = b, len = size });
            }
        }

        public static SteamTransport Host()
        {
            var t = new SteamTransport(true);
            t.hostSock = SteamNetworkingSockets.CreateRelaySocket<HostSocket>(0);
            t.hostSock.t = t;
            t.Status = "Hosting via Steam";
            return t;
        }

        public static SteamTransport Connect(SteamId hostId)
        {
            var t = new SteamTransport(false);
            t.client = SteamNetworkingSockets.ConnectRelay<ClientConn>(hostId, 0);
            t.client.t = t;
            t.Status = "Connecting via Steam";
            return t;
        }

        SteamTransport(bool h) { host = h; }
        public void Kick(int conn) { if (hostSock == null || !hostSock.conns.TryGetValue(conn, out var c)) return; if (hostSock.who.TryGetValue(conn, out var id) && id != 0) hostSock.away.Add(id); hostSock.ids.Remove(c.Id); hostSock.conns.Remove(conn); c.Close(); queue.Add(new NetEvent { type = NetEv.Disconnected, conn = conn }); }

        public void Send(int conn, byte[] data, int len, bool reliable)
        {
            var type = reliable ? SendType.Reliable : SendType.Unreliable | SendType.NoNagle;
            if (host)
            {
                if (hostSock != null && hostSock.conns.TryGetValue(conn, out var c)) c.SendMessage(data, 0, len, type);
            }
            else if (client != null && client.Connected) client.Connection.SendMessage(data, 0, len, type);
        }

        public void Poll(List<NetEvent> into)
        {
            try
            {
                hostSock?.Receive(256);
                client?.Receive(256);
            }
            catch (Exception e) { Debug.LogWarning(e); }
            into.AddRange(queue);
            queue.Clear();
        }

        public void Close()
        {
            try { hostSock?.Close(); } catch { }
            try { client?.Close(); } catch { }
        }
    }
}
