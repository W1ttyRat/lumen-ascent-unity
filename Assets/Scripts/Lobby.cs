// The way into a game with friends: opening a lobby, the invite code, finding lobbies on the home network, opening the router on request, and who is in the party.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Net; using System.Net.NetworkInformation; using System.Net.Sockets; using System.Text; using System.Threading.Tasks; using Unity.Networking.Transport; using Unity.Networking.Transport.Utilities; using UnityEngine;

public static partial class Net
{
    const int Port = 7777, Call = 7776; static int port, key; static uint home, street; public static string code = "", status = ""; public static bool busy; public static int rev; static readonly List<NetworkEndpoint> doors = new(); static int wanted; static Task<uint> router; static Action close;
    /** Only this machine can connect: used by the checks, so no firewall or router is touched. */
    public static bool alone; /** Milliseconds every packet waits, for the checks: as if the friends lived far away. */ public static int lag; static NetworkPipeline loose; static void Say(string s) { status = s; rev++; }
    public static string Name { get => PlayerPrefs.GetString("name", "Traveller"); set { PlayerPrefs.SetString("name", Clean(value)); PlayerPrefs.Save(); } }
    static string Clean(string s) { s = new string((s ?? "").Where(c => !char.IsControl(c) && c is not ('<' or '>')).Take(16).ToArray()).Trim(); return s == "" ? "Traveller" : s; }

    // ---------------------------------------------------------------- the invite code: addresses, port and a key, in letters that are hard to mix up
    const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; static byte[] Bytes(uint ip) => new[] { (byte)(ip >> 24), (byte)(ip >> 16), (byte)(ip >> 8), (byte)ip };
    public static string Encode(uint home, uint street, int port, int key)
    {
        var b = new List<byte>(Bytes(home)) { (byte)(port >> 8), (byte)port, (byte)(key >> 16), (byte)(key >> 8), (byte)key }; if (street != 0) b.AddRange(Bytes(street)); b.Add((byte)b.Sum(x => x * 7 + 1)); var s = new StringBuilder(); int acc = 0, n = 0; foreach (var x in b) { acc = acc << 8 | x; n += 8; while (n >= 5) { n -= 5; s.Append(Letters[acc >> n & 31]); } acc &= (1 << n) - 1; } if (n > 0) s.Append(Letters[acc << 5 - n & 31]); for (int i = s.Length - 1; i > 0; i--) if (i % 4 == 0) s.Insert(i, '-'); return s.ToString();
    }
    public static bool Decode(string text, out uint home, out uint street, out int port, out int key)
    {
        home = street = 0; port = key = 0; var b = new List<byte>(); int acc = 0, n = 0; foreach (char c in (text ?? "").ToUpperInvariant()) { int v = Letters.IndexOf(c); if (v < 0) { if (c is '-' || char.IsWhiteSpace(c)) continue; return false; } acc = (acc << 5 | v) & 0xfff; n += 5; if (n >= 8) { n -= 8; b.Add((byte)(acc >> n)); } if (b.Count > 14) return false; }
        if (b.Count is not (10 or 14) || b[^1] != (byte)b.Take(b.Count - 1).Sum(x => x * 7 + 1)) return false; uint Ip(int i) => (uint)(b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3]); home = Ip(0); port = b[4] << 8 | b[5]; key = b[6] << 16 | b[7] << 8 | b[8]; if (b.Count == 14) street = Ip(9); return port > 0;
    }
    /** This machine's address on the home network: the card that has a way out. */
    static (uint ip, IPAddress gate) Card()
    {
        try { foreach (var c in NetworkInterface.GetAllNetworkInterfaces()) { if (c.OperationalStatus != OperationalStatus.Up || c.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue; var p = c.GetIPProperties(); var gate = p.GatewayAddresses.Select(g => g.Address).FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !a.Equals(IPAddress.Any)); var own = p.UnicastAddresses.FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork); if (gate != null && own != null) return (Num(own.Address), gate); } } catch (Exception e) when (e is NetworkInformationException or SocketException or NotSupportedException) { Debug.LogWarning(e.Message); } return (0x7f000001, null);
    }
    static uint Num(IPAddress a) { var b = a.GetAddressBytes(); return (uint)(b[0] << 24 | b[1] << 16 | b[2] << 8 | b[3]); } static string Dots(uint ip) => string.Join(".", Bytes(ip));

    // ---------------------------------------------------------------- opening, joining, leaving
    static void Start() { var set = new NetworkSettings(); set.WithNetworkConfigParameters(connectTimeoutMS: 500, maxConnectAttempts: 7, disconnectTimeoutMS: 30000); set.WithReliableStageParameters(windowSize: 64); if (lag > 0) set.WithSimulatorStageParameters(400, packetDelayMs: lag, packetJitterMs: lag / 5, packetDropPercentage: 1); net = NetworkDriver.Create(set); sure = lag > 0 ? net.CreatePipeline(typeof(ReliableSequencedPipelineStage), typeof(SimulatorPipelineStage)) : net.CreatePipeline(typeof(ReliableSequencedPipelineStage)); loose = lag > 0 ? net.CreatePipeline(typeof(SimulatorPipelineStage)) : default; }
    public static bool Create()
    {
        Leave(); Start(); bool ok = false; for (port = Port; port < Port + 10 && !ok; port++) ok = net.Bind((alone ? NetworkEndpoint.LoopbackIpv4 : NetworkEndpoint.AnyIpv4).WithPort((ushort)port)) == 0; port--; if (!ok || net.Listen() != 0) { Leave(); Say("The lobby could not be opened. Is another one running?"); return false; }
        Host = true; Me = 0; home = alone ? 0x7f000001 : Card().ip; street = 0; var r = new byte[3]; using (var g = System.Security.Cryptography.RandomNumberGenerator.Create()) g.GetBytes(r); key = r[0] << 16 | r[1] << 8 | r[2]; code = Encode(home, 0, port, key); epoch++; Say("Friends on your home network can join."); return true;
    }
    public static bool Join(string text)
    {
        Leave(); if (!Decode(text, out home, out street, out port, out key)) { Say("That is not an invite code."); return false; } doors.Clear(); doors.Add(NetworkEndpoint.Parse(Dots(home), (ushort)port)); if (street != 0) doors.Add(NetworkEndpoint.Parse(Dots(street), (ushort)port)); Start(); wanted = 0; busy = true; Say("Looking for the lobby..."); Knock(); return true;
    }
    static void Knock() { peers.Clear(); peers.Add(new Peer { line = net.Connect(doors[wanted]), wired = true }); }
    static void Greet(Peer p) { New(M.Hello).Write((byte)Version); w.Write(key); w.Write(Name); Send(); }
    /** Out of the party, whoever we were in it. */
    public static void Leave()
    {
        foreach (var p in peers) { Drop(p); if (net.IsCreated && p.wired) net.Disconnect(p.line); } if (net.IsCreated) { net.ScheduleUpdate().Complete(); net.Dispose(); } peers.Clear(); Fade(); Host = Client = busy = rec = false; Me = 0; code = status = ""; rev++; if (close != null) { Task.Run(close); close = null; } router = null;
    }
    static void Fade() { foreach (var g in ghosts.Values) if (g.fx.go) g.fx.Destroy(); ghosts.Clear(); warns.Clear(); mine.Clear(); }
    static void Drop(Peer p) { if (Host) votes.Remove(p.id); if (p.hero == null) return; Game.cinema.Left(p.hero); Game.heroes.Remove(p.hero); if (Game.state != "loading") p.hero.Destroy(); p.hero = null; if (Host) Game.foes.Party(); }
    static void Lost(Peer p)
    {
        if (Host) { Drop(p); peers.Remove(p); Count(-1); if (p.joined) { Game.ui.Toast(p.name + " left", "warn"); Roll(); } rev++; return; }
        if (busy) { if (++wanted < doors.Count && !p.joined) { Knock(); return; } string why = status.StartsWith("Looking") ? "Nobody answered. Check the code, and ask your friend to open the lobby to the internet if you are not on the same network." : status; Leave(); Say(why); return; }
        bool play = Game.state != "menu"; Leave(); Say("The lobby was closed."); if (play) { Game.rpg.Save(); Game.I.Menu(); }
    }

    // ---------------------------------------------------------------- who is here, and where we go
    public static IEnumerable<(string name, bool host)> Names() { if (Host) yield return (Name, true); foreach (var p in peers) if (p.joined) yield return (p.name, p.id == 0); if (Client) yield return (Name, false); }
    static void Roll() { var all = peers.Where(p => p.joined).ToList(); foreach (var to in all) { New(M.Players).Write((byte)(all.Count)); foreach (var p in all.Where(p => p != to)) { w.Write(p.id); w.Write(p.name); } w.Write((byte)0); w.Write(Name); Send(to); } rev++; }
    /** The messages that have nothing to do with a world. */
    static bool Lobby(Peer from, M m, BinaryReader r)
    {
        if (m > M.Ready) return false; if (Host != m is M.Hello or M.Ready) throw new InvalidDataException();
        switch (m)
        {
            case M.Hello:
                if (from.joined) break; int v = r.ReadByte(); int k = r.ReadInt32(); string no = v != Version ? "You and the host have different versions of the game." : k != key ? "That invite code is for another lobby." : peers.Count(p => p.joined) >= MaxPlayers - 1 ? "The lobby is full." : null; if (no != null) { New(M.Refuse).Write(no); Send(from); from.closing = .5f; break; }
                from.name = Clean(r.ReadString()); byte id = 1; while (peers.Exists(p => p.joined && p.id == id)) id++; from.id = id; from.joined = true; New(M.Welcome).Write(id); Send(from); Roll(); Game.ui.Toast(from.name + " joined", "good"); if (Game.state != "menu") Send(M.Travel, from); break;
            case M.Welcome: Me = r.ReadByte(); from.joined = true; from.id = 0; Client = true; busy = false; Say("Waiting for the host to start."); break;
            case M.Refuse: { string s = Clean(r.ReadString()); status = s.StartsWith("You") ? "You and the host have different versions of the game." : s.StartsWith("The") ? "The lobby is full." : "That invite code is for another lobby."; break; }
            case M.Players:
                { int n = Mathf.Min(r.ReadByte(), MaxPlayers); var have = new HashSet<byte>(); for (int i = 0; i < n; i++) { byte x = r.ReadByte(); string name = Clean(r.ReadString()); have.Add(x); var p = x == 0 ? from : peers.Find(q => q.id == x && q != from); if (p == null) peers.Add(p = new Peer { id = x, joined = true, ready = false }); p.name = name; } foreach (var p in peers.Where(p => !have.Contains(p.id)).ToList()) { Drop(p); peers.Remove(p); Game.ui.Toast(p.name + " left", "warn"); } rev++; break; }
            case M.Travel: epoch = r.ReadByte(); foreach (var p in peers) p.ready = false; { byte to = r.ReadByte(); Game.I.Go(Mathf.Clamp(to & 127, 1, Game.Worlds.Length), to > 127); } break;
            case M.Ready:
                if (r.ReadByte() != epoch || !from.joined) break; from.ready = true; New(M.Reset); Send(from); if (Versus.On) Versus.Joined(); else foreach (var e in Game.foes.list) if (e.alive) Foe(e, from); if (Game.depths != null) foreach (var (what, i) in Game.depths.Log) Deed(what, i, from); foreach (var (what, i) in Game.world.nests.Log) Deed(what, i, from); foreach (int i in Game.arena.Broken) { New(M.Rock).Write((byte)i); Send(from); } Game.world.Tell(from); Dress(from); foreach (var p in peers) if (p != from && p.look != null) Pass(p.look, from); break;
        }
        return true;
    }
    static void Send(M travel, Peer to) { New(travel).Write(epoch); w.Write((byte)(Game.level.world | (Versus.On ? 128 : 0))); Send(to); }
    /** The host takes everyone to a world. */
    public static void Travel(int world, bool duel) { if (!Host) return; epoch++; foreach (var p in peers) p.ready = false; New(M.Travel).Write(epoch); w.Write((byte)(world | (duel ? 128 : 0))); foreach (var p in peers) if (p.joined) Send(p); foreach (var p in peers) if (p.wired) Flush(p); if (net.IsCreated) net.ScheduleUpdate().Complete(); }
    /** The world stands: say so, and forget what belonged to the last one. */
    public static void Loaded() { rec = false; foreach (var p in peers) { p.hero = null; } ghosts.Clear(); warns.Clear(); mine.Clear(); if (!Client) return; Clock = 0; var h = peers.Find(p => p.id == 0 && p.wired); if (h == null) return; h.ready = true; New(M.Ready).Write(epoch); Send(h); Dress(h); }

    // ---------------------------------------------------------------- lobbies on the home network
    public class Found { public string code, name; public int players; public float seen; } public static readonly List<Found> found = new(); public static bool searching; static UdpClient ear, mouth; static float shout;
    static void Search(float dt)
    {
        if (router is { IsCompleted: true }) { var t = router; router = null; busy = false; if (Host) { street = t.Status == TaskStatus.RanToCompletion ? t.Result : 0; if (street != 0) { code = Encode(home, street, port, key); Say("Open to the internet. This code works from anywhere."); } else Say($"Your router did not open the door by itself. Forward UDP port {port} to this computer in the router's settings, or play on the same network."); } }
        try
        {
            if (Host && !alone && (shout -= dt) <= 0) { shout = 1; mouth ??= new UdpClient { EnableBroadcast = true }; var b = Encoding.UTF8.GetBytes($"LUMEN{Version}|{Encode(home, 0, port, key)}|{peers.Count(p => p.joined) + 1}|{Name}"); mouth.Send(b, b.Length, new IPEndPoint(IPAddress.Broadcast, Call)); }
            if (!searching) { if (ear != null) { ear.Close(); ear = null; found.Clear(); } return; } if (alone) return; if (ear == null) { ear = new UdpClient { ExclusiveAddressUse = false }; ear.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); ear.Client.Bind(new IPEndPoint(IPAddress.Any, Call)); }
            for (int i = 0; i < 20 && ear.Available > 0; i++) { var at = new IPEndPoint(IPAddress.Any, 0); var p = Encoding.UTF8.GetString(ear.Receive(ref at)).Split('|', 4); if (p.Length < 4 || p[0] != "LUMEN" + Version || !Decode(p[1], out uint h, out _, out _, out _) || h != Num(at.Address) || !int.TryParse(p[2], out int n)) continue; var f = found.Find(x => x.code == p[1]); if (f == null) { if (found.Count > 5) continue; found.Add(f = new Found { code = p[1] }); rev++; } if (f.players != n) rev++; f.name = Clean(p[3]); f.players = Mathf.Clamp(n, 1, MaxPlayers); f.seen = Time.unscaledTime; }
            if (found.RemoveAll(f => Time.unscaledTime - f.seen > 4) > 0) rev++;
        }
        catch (SocketException e) { Debug.LogWarning("home network: " + e.Message); shout = 5; searching = false; }
    }

    // ---------------------------------------------------------------- the router, only when the player asks for it
    public static void OpenDoor() { if (!Host || busy || street != 0 || alone) return; var (ip, gate) = Card(); if (gate == null) { Say("This computer has no way to the internet."); return; } busy = true; Say("Asking the router..."); int p = port; string own = Dots(ip); router = Task.Run(() => Upnp(gate, own, p)); }
    /** Asks the router (UPnP) to pass our port through. Returns the address the internet sees, or 0. The router forgets it after four hours, or when the lobby closes. */
    static uint Upnp(IPAddress gate, string own, int port)
    {
        string where = null; using (var u = new UdpClient(new IPEndPoint(IPAddress.Parse(own), 0)))
        {
            u.Client.ReceiveTimeout = 1500; foreach (var st in new[] { "WANIPConnection:1", "WANPPPConnection:1", "WANIPConnection:2" }) { var q = Encoding.ASCII.GetBytes($"M-SEARCH * HTTP/1.1\r\nHOST: 239.255.255.250:1900\r\nMAN: \"ssdp:discover\"\r\nMX: 1\r\nST: urn:schemas-upnp-org:service:{st}\r\n\r\n"); u.Send(q, q.Length, new IPEndPoint(IPAddress.Parse("239.255.255.250"), 1900)); }
            try { while (where == null) { var at = new IPEndPoint(IPAddress.Any, 0); var t = Encoding.ASCII.GetString(u.Receive(ref at)); var l = t.Split('\n').FirstOrDefault(x => x.StartsWith("location:", StringComparison.OrdinalIgnoreCase)); if (at.Address.Equals(gate) && l != null && Uri.TryCreate(l[9..].Trim(), UriKind.Absolute, out var x) && x.Host == gate.ToString()) where = x.ToString(); } } catch (SocketException) { return 0; } // only the router itself is believed
        }
        string Web(string url, string action, string type, string body) { var q = (HttpWebRequest)WebRequest.Create(url); q.Timeout = 4000; q.Proxy = null; if (action != null) { q.Method = "POST"; q.ContentType = "text/xml; charset=\"utf-8\""; q.Headers["SOAPAction"] = $"\"{type}#{action}\""; var b = Encoding.UTF8.GetBytes($"<?xml version=\"1.0\"?><s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\" s:encodingStyle=\"http://schemas.xmlsoap.org/soap/encoding/\"><s:Body><u:{action} xmlns:u=\"{type}\">{body}</u:{action}></s:Body></s:Envelope>"); using var o = q.GetRequestStream(); o.Write(b, 0, b.Length); } using var a = q.GetResponse(); using var r = new StreamReader(a.GetResponseStream()); return r.ReadToEnd(); }
        static string Tag(string s, string t) { int i = s.IndexOf("<" + t + ">", StringComparison.OrdinalIgnoreCase); if (i < 0) return null; i += t.Length + 2; int j = s.IndexOf("</", i, StringComparison.Ordinal); return j < 0 ? null : s[i..j].Trim(); }
        try
        {
            var d = Web(where, null, null, null); int k = d.IndexOf("WANIPConnection:", StringComparison.Ordinal); if (k < 0) k = d.IndexOf("WANPPPConnection:", StringComparison.Ordinal); if (k < 0) return 0; int from = d.LastIndexOf("<service>", k, StringComparison.OrdinalIgnoreCase); if (from < 0) return 0; var part = d[from..]; string type = Tag(part, "serviceType"); var url = new Uri(new Uri(where), Tag(part, "controlURL")); if (url.Host != gate.ToString()) return 0;
            var ip = IPAddress.Parse(Tag(Web(url.ToString(), "GetExternalIPAddress", type, ""), "NewExternalIPAddress") ?? "0.0.0.0"); var a = ip.GetAddressBytes(); if (a[0] is 0 or 10 or 127 || a[0] == 192 && a[1] == 168 || a[0] == 172 && a[1] is >= 16 and < 32 || a[0] == 100 && a[1] is >= 64 and < 128) return 0; // the provider shares one address between many homes: nobody can get in
            string Map(int lease) => $"<NewRemoteHost></NewRemoteHost><NewExternalPort>{port}</NewExternalPort><NewProtocol>UDP</NewProtocol><NewInternalPort>{port}</NewInternalPort><NewInternalClient>{own}</NewInternalClient><NewEnabled>1</NewEnabled><NewPortMappingDescription>Lumen Ascent</NewPortMappingDescription><NewLeaseDuration>{lease}</NewLeaseDuration>";
            try { Web(url.ToString(), "AddPortMapping", type, Map(14400)); } catch (WebException) { Web(url.ToString(), "AddPortMapping", type, Map(0)); } // shortcut: the lease is not renewed, do it when evenings get longer than four hours
            close = () => { try { Web(url.ToString(), "DeletePortMapping", type, $"<NewRemoteHost></NewRemoteHost><NewExternalPort>{port}</NewExternalPort><NewProtocol>UDP</NewProtocol>"); } catch (WebException) { } }; return Num(ip);
        }
        catch (Exception e) when (e is WebException or FormatException or IOException or UriFormatException or ArgumentException) { return 0; }
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Boot() { Application.quitting += () => { var c = close; close = null; Leave(); c?.Invoke(); ear?.Close(); mouth?.Close(); }; }
}
