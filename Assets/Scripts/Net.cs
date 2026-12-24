// Playing together. One player hosts and decides what the enemies do; every machine moves its own hero, says what it saw and did, and shows the others. This file: connections, messages and snapshots. The way into a lobby is in Lobby.cs.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using Unity.Collections; using Unity.Networking.Transport; using UnityEngine;

public static partial class Net
{
    enum M : byte { Hello, Welcome, Refuse, Players, Travel, Ready, Burst, Sound, Warn, WarnOff, Shot, ShotEnd, Shake, Text, Bolt, Move, Look, Quest, Boon, Blade, Parry, Raise, Reset, Round, Foe, Gone, Act, Killed, Spike, Spill, Wave, Judge, Spare, Arm, Rush, Rock, Scene, Votes, Cut, Mimics, Taken, Lay, Gift, Hit, Status, Taunt, Finish, Struck, Vote, Claim, Drop, Give }
    /** One player of the party. The host has a line to everyone, the others only to the host. */
    public class Peer { public byte id; public string name = "Traveller"; public NetworkConnection line; public bool wired, joined, ready; public float age, closing; public readonly Queue<byte[]> queue = new(); public Friend hero; public byte[] look; }
    const int Version = 8, Packet = 1100; public const int MaxPlayers = 4; const float Beat = 1 / 30f; public const float Glide = .045f; // Glide: how long a friend's screen takes to reach the newest place

    public static bool Host, Client; public static bool On => Host || Client; public static float Clock; public static byte Me; public static readonly List<Peer> peers = new();
    /** While true, everything seen and heard on this machine is passed on to the friends. */
    public static bool rec; static NetworkDriver net; static NetworkPipeline sure; static byte epoch; static float beat, sent; static int ids, asleep;
    static readonly MemoryStream ms = new(); static readonly BinaryWriter w = new(ms); static M kind; static bool Party => peers.Exists(p => p.ready);

    // ---------------------------------------------------------------- sending
    static BinaryWriter New(M m) { kind = m; ms.SetLength(0); w.Write((byte)m); w.Write(Me); return w; }
    static void Send(Peer only = null, Peer except = null) { w.Flush(); Pass(ms.ToArray(), only, except); }
    static void Pass(byte[] b, Peer only = null, Peer except = null) { foreach (var p in peers) if (p.wired && p != except && (only == null || p == only) && (p.ready || b[0] <= (byte)M.Ready)) p.queue.Enqueue(b); }
    static void Put(this BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
    static void Put(this BinaryWriter w, Color c) { w.Write(c.r); w.Write(c.g); w.Write(c.b); }
    static float F(this BinaryReader r, float max = 1e5f) { float f = r.ReadSingle(); if (float.IsNaN(f) || Mathf.Abs(f) > max) throw new InvalidDataException(); return f; } // nothing a friend sends may break the game
    static Vector3 V(this BinaryReader r) => new(r.F(), r.F(), r.F()); static Color C(this BinaryReader r) => new(r.F(99), r.F(99), r.F(99));

    static bool Raw(Peer p, NetworkPipeline pipe, byte[] b, int n) { if (net.BeginSend(pipe, p.line, out var o) != 0) return false; using var a = new NativeArray<byte>(b, Allocator.Temp); o.WriteBytes(a.GetSubArray(0, n)); return net.EndSend(o) >= 0; }
    static readonly byte[] pack = new byte[Packet + 300];
    /** Packs waiting messages together; what does not fit through stays in the queue. */
    static void Flush(Peer p)
    {
        while (p.queue.Count > 0) { int n = 0, k = 0; foreach (var b in p.queue) { if (n > 0 && n + b.Length + 2 > Packet) break; pack[n++] = (byte)b.Length; pack[n++] = (byte)(b.Length >> 8); Array.Copy(b, 0, pack, n, b.Length); n += b.Length; k++; } if (!Raw(p, sure, pack, n)) break; while (k-- > 0) p.queue.Dequeue(); }
    }

    // ---------------------------------------------------------------- every frame
    public static void Update(float dt)
    {
        Search(dt); if (!net.IsCreated || Game.state == "loading") return; net.ScheduleUpdate().Complete();
        if (Host) for (NetworkConnection c; (c = net.Accept()).IsCreated;) { if (peers.Count > 8) net.Disconnect(c); else peers.Add(new Peer { line = c, wired = true }); }
        foreach (var p in peers.ToArray())
        {
            if (!p.wired) continue; p.age += dt; NetworkEvent.Type e; while (net.IsCreated && peers.Contains(p) && (e = net.PopEventForConnection(p.line, out var r, out var pipe)) != NetworkEvent.Type.Empty)
            {
                if (e == NetworkEvent.Type.Connect) { p.age = 0; Greet(p); } else if (e == NetworkEvent.Type.Disconnect) { Lost(p); break; } else if (e == NetworkEvent.Type.Data) { using var a = new NativeArray<byte>(r.Length, Allocator.Temp); r.ReadBytes(a); try { Take(p, a.ToArray(), pipe == sure); } catch (Exception x) { rec = false; Debug.LogWarning("bad message: " + x.Message); if (Host) { net.Disconnect(p.line); Lost(p); break; } } }
                if (Game.state == "loading") { if (net.IsCreated) net.ScheduleFlushSend(default).Complete(); return; }
            }
            if (net.IsCreated && Host && (!p.joined && p.age > 8 || p.closing > 0 && (p.closing -= dt) <= 0)) { net.Disconnect(p.line); Lost(p); }
        }
        if (!net.IsCreated) return; Clock += dt; foreach (var p in peers) p.hero?.Update(dt); foreach (var (id, g) in ghosts.ToArray()) g.Update(id, dt); if ((beat -= dt) <= 0) { beat = Beat; if (Party && Game.state != "menu") Snapshot(); } if ((sent -= dt) <= 0) { sent = 1 / 60f; foreach (var p in peers) if (p.wired) Flush(p); } net.ScheduleFlushSend(default).Complete();
    }
    static void Take(Peer p, byte[] b, bool certain)
    {
        if (!certain) { Mirror(p, new BinaryReader(new MemoryStream(b))); return; }
        for (int i = 0; i + 2 <= b.Length && net.IsCreated && Game.state != "loading";) { int n = b[i] | b[i + 1] << 8; i += 2; if (n < 2 || i + n > b.Length) throw new InvalidDataException(); var one = new byte[n]; Array.Copy(b, i, one, 0, n); i += n; if (Host) one[1] = p.id; Read(p, one); } // the sender's number is written by the host, nobody can speak for another
    }

    // ---------------------------------------------------------------- what came in
    /** How many seconds later than usual this message came: a lost packet holds up all that follow it, but what it started has to end on time. */
    static float Late(BinaryReader r) { float s = Game.clock - r.F(1e6f); return s > .03f ? Mathf.Min(s, 1) : 0; }
    static Foe FoeOf(BinaryReader r) { int id = r.ReadUInt16(); return Game.foes.list.Find(x => x.id == id); }
    static void Read(Peer from, byte[] b)
    {
        var r = new BinaryReader(new MemoryStream(b)); var m = (M)r.ReadByte(); byte who = r.ReadByte(); if (Lobby(from, m, r)) return; if (!from.ready || !from.joined) return; // still loading: about a world that is gone
        if (m is >= M.Burst and <= M.Raise) { if (Host) Pass(b, null, from); } else if (Host != m >= M.Hit) throw new InvalidDataException();
        var P = Game.player; var F = Game.foes; bool was = rec; rec = false;
        switch (m)
        {
            case M.Burst: { string k = r.ReadString(); var p = r.V(); Color? c = r.ReadBoolean() ? r.C() : null; Fx.Burst(k, p, c, r.F(9), r.V(), Mathf.Min(r.F(), 80)); break; }
            case M.Sound: { string k = r.ReadString(); float v = r.F(9); var p = r.V(); Game.sound.Play(k, v, p, r.F(9)); break; }
            case M.Warn: { int id = r.ReadInt32(), k = r.ReadByte(); var p = r.V(); float R = r.F(99), sec = r.F(99); var c = r.C(); warns[id] = Fx.Warn(k, p, R, sec, c, r.F(99), r.F(99), r.F(1e4f), Mathf.Min(Late(r), sec * .8f)); break; }
            case M.WarnOff: { if (warns.Remove(r.ReadInt32(), out var x)) x.Cancel(); break; }
            case M.Shot: { int id = r.ReadInt32(); string k = r.ReadString(); var p = r.V(); Color? c = r.ReadBoolean() ? r.C() : null; if (ghosts.Count < 400 && !ghosts.ContainsKey(id)) ghosts[id] = new Ghost { fx = new Fx.Shot(k, p, c, r.F(9)), from = p, to = p, at = p }; break; }
            case M.ShotEnd: { int id = r.ReadInt32(); var p = r.V(); if (ghosts.Remove(id, out var g)) { g.Touch(id, g.at, p); g.fx.Destroy(); } break; }
            case M.Shake: { float a = r.F(9), s = r.F(9); var p = r.V(); Fx.Shake(a * Mathf.Clamp01(1.4f - Vector3.Distance(p, P.pos) / 35), s); break; }
            case M.Text: { var p = r.V(); string t = r.ReadString(); if (t.Length > 12) break; Fx.Text(p, t, r.C()); break; }
            case M.Bolt: { var p = r.V(); F.Bolt(p, r.V()); break; }
            case M.Move: { string k = r.ReadString(); Of(who)?.hero?.Move(k, r.F(99)); break; }
            case M.Look: { var x = Of(who); if (x != null) { x.look = b; x.hero?.Look(r); } break; }
            case M.Quest: { byte k = r.ReadByte(), i = r.ReadByte(); if (k == Nests.Deed) Game.world.nests.Shatter(i, false); else Game.depths?.Heard(k, i); break; }
            case M.Blade: { byte to = r.ReadByte(); float a = Mathf.Clamp(r.F(1e6f), 0, 12), kb = Mathf.Clamp(r.F(99), -12, 16); var d = r.V(); bool hv = r.ReadBoolean(), th = r.ReadBoolean(); string mark = r.ReadString(); if (to == Me && Hero(who) is { } h) { rec = true; Versus.Struck(h, a, kb, d, hv, th, mark); } break; }
            case M.Parry: if (r.ReadByte() == Me && Versus.On) { rec = true; P.Rebuffed(); } break;
            case M.Round: { byte st = r.ReadByte(), n = r.ReadByte(), by = r.ReadByte(); var score = new List<(byte, byte)>(); for (int i = Mathf.Min(r.ReadByte(), MaxPlayers); i > 0; i--) score.Add((r.ReadByte(), r.ReadByte())); if (Versus.On) Versus.Heard(st, n, by, score); break; }
            case M.Boon: { if (Versus.On) break; int k = r.ReadByte(); var p = r.V(); float R = Mathf.Clamp(r.F(), 0, 40), a = Mathf.Clamp01(r.F(99)), sec = Mathf.Clamp(r.F(99), 0, 30); int rank = Mathf.Min(r.ReadByte(), 12); if (k < Boons.Length) P.Gift(Boons[k], p, R, a, sec, rank); break; }
            case M.Raise: if (r.ReadByte() == Me) P.Revive(.4f); break;
            case M.Reset: F.Clear(); break;
            case M.Foe: { int id = r.ReadUInt16(); string t = r.ReadString(); int l = r.ReadByte(); var p = r.V(); float y = r.F(9); int s = r.ReadInt16(); F.Welcome(id, t, l, p, y, s, r.ReadBoolean()); break; }
            case M.Gone: { var e = FoeOf(r); if (e is { alive: true }) F.Remove(e); break; }
            case M.Act: { var e = FoeOf(r); string a = r.ReadString(); if (e == null) break; e.ram = null; e.model.Play(a, r.F(99), Late(r)); break; }
            case M.Killed: { var e = FoeOf(r); bool silent = r.ReadBoolean(); if (e == null) break; e.xp = r.ReadInt32(); e.gold = r.ReadInt32(); e.drops = r.ReadByte(); F.Die(e, silent); break; }
            case M.Spike: { var p = r.V(); float h = r.F(99); F.Spike(p, h, r.ReadString()); break; }
            case M.Spill: { var e = FoeOf(r); var p = r.V(); if (e != null) F.Spill(e, p, r.F(9)); break; }
            case M.Wave: { var e = FoeOf(r); var p = r.V(); if (e != null) { float max = r.F(200), mult = r.F(99); F.Wave(e, p, max, mult, r.F(99)); } break; }
            case M.Judge:
                {
                    var e = FoeOf(r); var v = new Foes.Verdict { e = e, id = r.ReadInt32(), delay = r.F(99), shape = Shapes[r.ReadByte() % Shapes.Length], pos = r.V(), radius = r.F(200), angle = r.F(9), length = r.F(200), yaw = r.F(1e4f), mult = r.F(99), knock = r.F(99), root = r.F(9), heavy = r.ReadBoolean(), status = r.ReadString() }; if (v.status == "") v.status = null;
                    int n = r.ReadByte(); if (n > 0) { v.safe = new List<Vector3>(); while (n-- > 0) v.safe.Add(r.V()); } float late = Late(r); if (v.delay > 0) v.delay = Mathf.Max(.01f, v.delay - Mathf.Min(late, v.delay * .8f)); if (e != null) F.Judged(v); break;
                }
            case M.Spare: F.Spared(r.ReadInt32()); break;
            case M.Arm: { int id = r.ReadInt32(); var e = FoeOf(r); float mult = r.F(99), R = r.F(9), knock = r.F(99); string status = r.ReadString(); if (ghosts.TryGetValue(id, out var g)) { g.e = e; g.mult = mult; g.r = R; g.knock = knock; g.status = status == "" ? null : status; } break; }
            case M.Rush: { var e = FoeOf(r); if (e != null) e.ram = (r.F(99), r.F(99), r.ReadBoolean(), r.F(99)); break; }
            case M.Rock: Game.arena.Break(r.ReadByte()); break;
            case M.Scene: { int k = r.ReadByte(); var e = FoeOf(r); var h = FoeOf(r); Game.I.Watch(k, e, h, r.ReadByte(), Mathf.Min(r.ReadByte(), Cinema.Last)); break; }
            case M.Votes: Game.ui.Skip(r.ReadByte(), r.ReadByte()); break;
            case M.Cut: if (Game.state == "cutscene" && Cinema.Shared) Game.cinema.Cut(); break;
            case M.Mimics: Game.world.Mimics(r.ReadUInt64()); break;
            case M.Taken: { int k = r.ReadByte(), i = r.ReadUInt16(); byte by = r.ReadByte(); Game.world.Taken(k, i, by == Me, r.ReadBoolean(), by == 255); break; }
            case M.Lay: { int i = r.ReadUInt16(); var p = r.V(); var it = Game.rpg.Parse(r.ReadString()); if (it != null) Game.world.Put(i, it, p); break; }
            case M.Gift: { string name = Of(r.ReadByte())?.name ?? "A friend"; var it = Game.rpg.Parse(r.ReadString()); if (it != null) Receive(name, it); break; }
            // the host decides what these do
            case M.Hit: { var e = FoeOf(r); float a = Mathf.Clamp(r.F(1e7f), 0, 1e6f), poise = r.F(9999); var o = new Blow { knock = r.F(99), dir = r.V() }; bool bl = r.ReadBoolean(); if (r.ReadBoolean()) o.kind = "heavy"; if (e == null || from.hero == null) break; rec = true; e.model.Flash(); e.model.motion.Jolt(o.dir, .8f); F.Take(e, a, poise, o, bl, Rpg.Holder(from.hero.Kind)); break; }
            case M.Status: { var e = FoeOf(r); bool fire = r.ReadBoolean(); float a = Mathf.Clamp(r.F(1e7f), 0, 1e6f); rec = true; if (e != null) F.Status(e, fire, a, r.ReadBoolean()); break; }
            case M.Taunt: { float R = Mathf.Clamp(r.F(99), 0, 20), sec = Mathf.Clamp(r.F(99), 0, 12); if (from.hero != null) F.Taunt(from.hero, R, sec); break; }
            case M.Claim: { int k = r.ReadByte(), i = r.ReadUInt16(); Game.world.Grant(k, i, who, Mathf.Clamp(r.ReadByte(), 1, 60)); break; }
            case M.Drop: { var p = r.V(); var it = Game.rpg.Parse(r.ReadString()); if (it != null) Game.world.Lay(it, p); break; }
            case M.Give: { byte to = r.ReadByte(); var it = Game.rpg.Parse(r.ReadString()); if (it == null) break; if (to == 0) Receive(from.name, it); else if (Of(to) is { ready: true } x) Gift(x, who, it); else Game.world.Lay(it, from.hero?.pos ?? P.pos); break; }
            case M.Vote: Count(who); break;
            case M.Finish: { rec = true; if (F.boss != null) Game.I.Finished(F.boss, r.ReadBoolean(), who); break; }
            case M.Struck: { int k = r.ReadByte(), id = r.ReadInt32(), how = r.ReadByte(); if (from.hero == null || how >= Ends.Length) break; rec = true; F.Heard(k, id, Ends[how], from.hero); break; }
            default: throw new InvalidDataException();
        }
        rec = was;
    }
    public static Friend Hero(byte id) => Of(id)?.hero;
    // ---------------------------------------------------------------- scenes for everyone, things only one can have, and gifts
    static readonly HashSet<byte> votes = new();
    public static void Scene(int kind, Foe b, Foe h, byte by, int style) { votes.Clear(); if (!Party) return; New(M.Scene).Write((byte)kind); w.Write((ushort)b.id); w.Write((ushort)(h?.id ?? 0)); w.Write(by); w.Write((byte)style); Send(); }
    public static void Cut() { if (!Party) return; New(M.Cut); Send(); }
    /** This player has seen enough. */
    public static void Vote() { if (Host) Count(0); else { New(M.Vote); Send(); } }
    static void Count(int who) { if (Game.state != "cutscene" || !Cinema.Shared) return; if (who >= 0) votes.Add((byte)who); int all = peers.Count(p => p.ready) + 1; if (votes.Count >= all) { Game.cinema.Cut(); return; } if (votes.Count == 0) return; New(M.Votes).Write((byte)votes.Count); w.Write((byte)all); Send(); Game.ui.Skip(votes.Count, all); }
    /** Guests ask the host for what they found; whoever asks first gets it. */
    public static void Claim(int kind, int i) { New(M.Claim).Write((byte)kind); w.Write((ushort)i); w.Write((byte)Game.rpg.level); Send(); }
    public static void Taken(int kind, int i, byte by, bool mimic, Peer to = null) { if (!Host || !Party) return; New(M.Taken).Write((byte)kind); w.Write((ushort)i); w.Write(by); w.Write(mimic); Send(to); }
    public static void Mimics(ulong mask, Peer to) { New(M.Mimics).Write(mask); Send(to); }
    public static void Lay(int id, Item it, Vector3 p, Peer to = null) { if (!Host || !Party) return; New(M.Lay).Write((ushort)id); w.Put(p); w.Write(JsonUtility.ToJson(it)); Send(to); }
    public static void Drop(Item it, Vector3 p) { New(M.Drop).Put(p); w.Write(JsonUtility.ToJson(it)); Send(); }
    static void Gift(Peer to, byte from, Item it) { New(M.Gift).Write(from); w.Write(JsonUtility.ToJson(it)); Send(to); }
    /** Friends in this world, to give things to. */
    public static IEnumerable<Peer> Near => peers.Where(p => p.joined && p.hero != null);
    public static void Give(Peer to, Item it) { if (Host) Gift(to, 0, it); else { New(M.Give).Write(to.id); w.Write(JsonUtility.ToJson(it)); Send(); } }
    static void Receive(string name, Item it) { if (Game.rpg.pack.Count >= Rpg.MaxPack) { Game.world.Drop(it); Game.ui.Toast($"{name} gave you {it.name}. Your pack is full, so it lies at your feet.", "warn"); return; } Game.rpg.Add(it); Game.ui.Toast($"A gift from {name}", "good"); }

    static Peer Of(byte id) => peers.Find(p => p.id == id && p.joined);

    // ---------------------------------------------------------------- what others should see and hear
    class Ghost
    {
        public Fx.Shot fx; public Vector3 from, to, at; public float k = 1, mult, r, knock; public Foe e; public string status; // e: whoever shot it, while it can hurt
        public void Update(int id, float dt) { if (k >= 1) return; k = Mathf.Min(1, k + dt / Glide); var was = at; at = Vector3.Lerp(from, to, k); fx.MoveTo(at); Touch(id, was, at); }
        public void Touch(int id, Vector3 a, Vector3 b) { if (e == null || !Client) return; var how = Game.foes.Graze(e, a, b, mult, r, knock, status); if (how == null) return; e = null; if (how != "dodged") Struck(1, id, how); }
    }
    static readonly Dictionary<int, Ghost> ghosts = new(); static readonly Dictionary<int, Fx.Warning> warns = new(); static readonly Dictionary<int, Fx.Shot> mine = new(); static int NewId() => Me << 24 | ++ids & 0xffffff;
    static void Maybe(Color? c) { w.Write(c != null); if (c is { } x) w.Put(x); }
    public static void Burst(string k, Vector3 p, Color? c, float scale, Vector3 along, float count) { if (!Party) return; New(M.Burst).Write(k); w.Put(p); Maybe(c); w.Write(scale); w.Put(along); w.Write(count); Send(); }
    public static void Sound(string k, float v, Vector3? p, float rate) { if (!Party || p == null && (k.StartsWith("ui") || k.StartsWith("loot") || k is "gold" or "levelup" or "skill_learn")) return; New(M.Sound).Write(k); w.Write(v); w.Put(p ?? Game.player.pos); w.Write(rate); Send(); }
    public static int Warn(int k, Vector3 p, float R, float sec, Color c, float length, float angle, float yaw) { if (!Party) return 0; int id = NewId(); New(M.Warn).Write(id); w.Write((byte)k); w.Put(p); w.Write(R); w.Write(sec); w.Put(c); w.Write(length); w.Write(angle); w.Write(yaw); w.Write(Game.clock); Send(); return id; }
    public static void WarnOff(int id) { New(M.WarnOff).Write(id); Send(); }
    public static int Shot(Fx.Shot s, string k, Vector3 p, Color? c, float scale) { if (!Party) return 0; int id = NewId(); mine[id] = s; New(M.Shot).Write(id); w.Write(k); w.Put(p); Maybe(c); w.Write(scale); Send(); return id; }
    public static void ShotEnd(int id) { if (!mine.Remove(id, out var x)) return; New(M.ShotEnd).Write(id); w.Put(x.go.transform.position); Send(); }
    public static void Shake(float a, float sec) { if (!Host || !Party || !Game.foes.busy) return; New(M.Shake).Write(a); w.Write(sec); w.Put(Game.foes.at); Send(); }
    public static void Text(Vector3 p, string t, Color c) { if (!Party || !Game.foes.busy) return; New(M.Text).Put(p); w.Write(t); w.Put(c); Send(); }
    public static void Bolt(Vector3 a, Vector3 b) { if (!Party) return; New(M.Bolt).Put(a); w.Put(b); Send(); }
    public static void Move(string k, float dur) { if (!Party) return; New(M.Move).Write(k); w.Write(dur); Send(); }
    static (int tier, string kind, string element, int armor, string skin)? looks; public static void Look(int tier, string k, string element, int armor, string skin) { looks = (tier, k, element, armor, skin); if (Party) Dress(); }
    static void Dress(Peer to = null) { if (looks is not { } l) return; New(M.Look).Write((byte)l.tier); w.Write(l.kind); w.Write(l.element ?? ""); w.Write((byte)l.armor); w.Write(l.skin); Send(to); }
    static readonly string[] Boons = { "mend", "glow", "shield", "ward", "rise", "dome", "sanctuary", "fire" };
    /** Healing, shields and circles that reach friends too; each machine gives them to its own hero. */
    public static void Boon(string what, Vector3 p, float r, float amount, float sec, int rank) { if (!Party) return; New(M.Boon).Write((byte)Array.IndexOf(Boons, what)); w.Put(p); w.Write(r); w.Write(amount); w.Write(sec); w.Write((byte)rank); Send(); }
    /** This friend is helped up. */
    public static void Raise(byte id) { New(M.Raise).Write(id); Send(); }
    /** Duels: a blow against one friend, a blow of theirs turned aside, and what the host says about the round. */
    public static void Strike(byte to, float share, float knock, Vector3 dir, bool heavy, bool thorn, string mark) { if (!Party) return; New(M.Blade).Write(to); w.Write(share); w.Write(knock); w.Put(dir); w.Write(heavy); w.Write(thorn); w.Write(mark); Send(); }
    public static void Parried(byte to) { New(M.Parry).Write(to); Send(); }
    public static void Round(byte step, byte round, byte who, Dictionary<byte, int> wins) { if (!Host || !Party) return; New(M.Round).Write(step); w.Write(round); w.Write(who); w.Write((byte)wins.Count); foreach (var (id, n) in wins) { w.Write(id); w.Write((byte)n); } Send(); }
    /** Has everyone in the party arrived? */ public static bool Whole => peers.TrueForAll(p => !p.joined || p.ready && p.hero != null);
    /** Something happened in the world that everybody has to know: what kind, and where. */ public static void Deed(byte kind, byte i, Peer to = null) { if (!Party) return; New(M.Quest).Write(kind); w.Write(i); Send(to); }

    // host only
    public static void Foe(Foe e, Peer to = null) { if (!Host || !Party) return; New(M.Foe).Write((ushort)e.id); w.Write(e.type); w.Write((byte)e.level); w.Put(e.pos); w.Write(e.yaw); w.Write((short)e.spawn); w.Write(e.summoned); Send(to); }
    static bool About(Foe e, M m) { if (!Host || !Party) return false; New(m).Write((ushort)e.id); return true; }
    public static void Gone(Foe e) { if (About(e, M.Gone)) Send(); }
    public static void Act(Foe e, string a, float d) { if (!About(e, M.Act)) return; w.Write(a); w.Write(d); w.Write(Game.clock); Send(); }
    public static void Killed(Foe e, bool silent) { if (!About(e, M.Killed)) return; w.Write(silent); w.Write(e.xp); w.Write(e.gold); w.Write((byte)e.drops); Send(); }
    public static void Spill(Foe e, Vector3 p, float r) { if (!About(e, M.Spill)) return; w.Put(p); w.Write(r); Send(); }
    public static void Wave(Foe e, Vector3 p, float max, float mult, float speed) { if (!About(e, M.Wave)) return; w.Put(p); w.Write(max); w.Write(mult); w.Write(speed); Send(); }
    public static void Spike(Vector3 p, float h, string fx) { if (!Host || !Party) return; New(M.Spike).Put(p); w.Write(h); w.Write(fx); Send(); }
    public static void Rock(int i) { if (!Host || !Party) return; New(M.Rock).Write((byte)i); Send(); }
    public static void Judge(Foes.Verdict v, Friend spare) { if (!About(v.e, M.Judge)) return; w.Write(v.id); w.Write(v.delay); w.Write((byte)Array.IndexOf(Shapes, v.shape)); w.Put(v.pos); foreach (float f in new[] { v.radius, v.angle, v.length, v.yaw, v.mult, v.knock, v.root }) w.Write(f); w.Write(v.heavy); w.Write(v.status ?? ""); w.Write((byte)(v.safe?.Count ?? 0)); if (v.safe != null) foreach (var p in v.safe) w.Put(p); w.Write(Game.clock); Send(null, spare?.peer); }
    /** A warned blow does not come after all. */
    public static void Spare(int id) { if (!Host || !Party) return; New(M.Spare).Write(id); Send(); }
    /** From now on this projectile hurts whoever it meets; without an enemy it no longer does. */
    public static void Arm(int id, Foe e, float mult = 0, float r = 0, float knock = 0, string status = null) { if (!Host || !Party || id == 0) return; New(M.Arm).Write(id); w.Write((ushort)(e?.id ?? 0)); w.Write(mult); w.Write(r); w.Write(knock); w.Write(status ?? ""); Send(); }
    /** This enemy runs down whoever stands in its way. */
    public static void Rush(Foe e, float half, float mult, bool heavy, float knock) { if (!About(e, M.Rush)) return; w.Write(half); w.Write(mult); w.Write(heavy); w.Write(knock); Send(); }
    // guests only
    public static void Hit(Foe e, float amount, float poise, Blow o, bool blocked) { New(M.Hit).Write((ushort)e.id); w.Write(amount); w.Write(poise); w.Write(o.knock); w.Put(o.dir); w.Write(blocked); w.Write(o.kind == "heavy"); Send(); }
    public static void Taunt(float r, float sec) { New(M.Taunt).Write(r); w.Write(sec); Send(); }
    public static void Status(Foe e, bool fire, float amount, bool fin) { New(M.Status).Write((ushort)e.id); w.Write(fire); w.Write(amount); w.Write(fin); Send(); }
    /** What came of a blow against this machine's hero, see Foes.Heard. */
    public static void Struck(int kind, int id, string how) { New(M.Struck).Write((byte)kind); w.Write(id); w.Write((byte)Array.IndexOf(Ends, how)); Send(); }
    public static void Finish(bool hit) { New(M.Finish).Write(hit); Send(); }

    // ---------------------------------------------------------------- where everything is, twenty times a second; a lost packet does not matter
    static readonly string[] Ends = { "hit", "parried", "blocked" }, Shapes = { "circle", "cone", "line", "arc", "ball" }; static readonly string[] States = { "idle", "spawning", "notice", "chase", "circle", "attack", "recover", "stagger", "return", "dormant", "intro", "fight", "phase", "downed", "dead", "doomed" };
    static readonly MemoryStream snap = new(); static readonly BinaryWriter s = new(snap); static void Open() { snap.SetLength(0); s.Write(epoch); s.Write(Game.clock); }
    static void Out(bool last = false) { if (!last && snap.Length < Packet - 90) return; s.Flush(); foreach (var p in peers) if (p.wired && p.ready) Raw(p, loose, snap.GetBuffer(), (int)snap.Length); if (!last) Open(); }
    static void Snapshot()
    {
        Open(); s.Write((byte)'h'); s.Write(Me); Game.player.Write(s); if (Host) foreach (var p in peers) if (p.hero != null) { Out(); s.Write((byte)'h'); s.Write(p.id); p.hero.Write(s); }
        foreach (var (id, x) in mine) { Out(); s.Write((byte)'s'); s.Write(id); s.Put(x.go.transform.position); }
        if (Host)
        {
            foreach (var p in Game.foes.props) if (p.on) { Out(); s.Write((byte)'b'); p.Write(s); } foreach (var (id, g) in ghosts) { Out(); s.Write((byte)'s'); s.Write(id); s.Put(g.to); } int i = 0; asleep++; if (!Versus.On) foreach (var e in Game.foes.list) // sleeping enemies take turns
            {
                i++; if (!e.alive || e.asleep && (i + asleep) % 20 != 0) continue; Out(); s.Write((byte)'f'); s.Write((ushort)e.id); s.Put(e.pos); s.Write((short)(U.Wrap(e.yaw) * 10000)); s.Write(e.hp); s.Write(e.maxHp); s.Write((byte)Array.IndexOf(States, e.state)); s.Write((byte)e.phase); s.Write((byte)(e.vulnerable * 50)); s.Write((byte)(Mathf.Clamp01(e.atk?.wind ?? 0) * 200)); var a = e.atk;
                s.Write((ushort)((e.guard ? 1 : 0) | (e.guarding ? 2 : 0) | (e.active ? 4 : 0) | (e.hidden ? 8 : 0) | (a != null ? 16 : 0) | (a is { rush: true } ? 32 : 0) | (a is { air: true } ? 64 : 0) | (e.champion ? 128 : 0) | (e.chillT > 0 ? 256 : 0))); s.Write(Mathf.FloatToHalf(e.sink));
            }
        }
        Out(true);
    }
    static void Mirror(Peer from, BinaryReader r)
    {
        if (r.ReadByte() != epoch || !from.ready || !from.joined || Game.state == "menu") return; float c = r.F(1e6f); if (Client) { if (Mathf.Abs(c - Clock) > .4f) Clock = c; else Clock += (c - Clock) * .1f; }
        while (r.BaseStream.Position < r.BaseStream.Length)
        {
            char k = (char)r.ReadByte();
            if (k == 'h') { byte id = r.ReadByte(); if (Host) id = from.id; var h = Friend.Read(r); var p = id == Me ? null : Of(id); if (p == null) continue; if (p.hero == null) { p.hero = new Friend(p, h.pos); Game.heroes.Add(p.hero); if (p.look != null) { var l = new BinaryReader(new MemoryStream(p.look)); l.ReadUInt16(); p.hero.Look(l); } if (Host) Game.foes.Party(); Game.ui.Toast(p.name + " is here", "good"); } p.hero.Set(h); }
            else if (k == 's') { int id = r.ReadInt32(); var p = r.V(); if (ghosts.TryGetValue(id, out var g)) { g.from = g.at; g.to = p; g.k = 0; } }
            else if (k == 'b' && Client) Game.foes.Seen(Prop.Read(r));
            else if (k == 'f' && Client)
            {
                var e = FoeOf(r); var n = new Puppet { pos = r.V(), yaw = r.ReadInt16() / 10000f, hp = r.F(1e8f), maxHp = r.F(1e8f), state = States[Mathf.Min(r.ReadByte(), States.Length - 1)], phase = r.ReadByte(), vulnerable = r.ReadByte() / 50f, wind = r.ReadByte() / 200f, flags = r.ReadUInt16(), sink = Mathf.Clamp(Mathf.HalfToFloat(r.ReadUInt16()), -50, 50) }; if (e is { alive: true }) Game.foes.Follow(e, n);
            }
            else throw new InvalidDataException();
        }
    }
    public struct Puppet { public Vector3 pos; public float yaw, hp, maxHp, vulnerable, wind, sink; public string state; public int phase, flags; }
}

/** A friend's hero: looks and moves as their machine says. On the host the enemies fight it like any other hero, and its owner hears about every blow. */
public class Friend : IHero
{
    public struct State { public Vector3 pos, vel; public float yaw, phase, hp, max; public int flags; }
    public readonly Net.Peer peer; readonly HeroModel model = new(); Prop shell; State now; bool acted; public HeroModel Model => model; public bool Swinging => swing && moveT / moveDur < .55f && moveT / moveDur > .25f; public string Kind { get; private set; } = "sword"; public Color Tint { get; private set; } = U.Hex(0x3fe0d0); Vector3 from; float k = 1, yaw, moveT = 9, moveDur = 1; bool swing; Fx.Trail trail; public Vector3 pos { get; private set; }
    bool Is(int f) => (now.flags & f) != 0; public Vector3 vel => now.vel; public bool alive => Is(1); public bool onGround => Is(2); public bool Climbing => Is(4); public bool Down => Is(32); public bool Helping => Is(64); public float Left => now.hp; public float Health => now.max > 0 ? now.hp / now.max : 0; // Left: seconds, while they are down
    public Friend(Net.Peer p, Vector3 at) { peer = p; pos = from = at; model.SetWeapon(0, "sword", null); model.SetArmor(0); trail = new Fx.Trail(model.weaponBase, model.weaponTip, U.Hex(0x3fe0d0), .18f); model.Show(true); }
    public static State Read(BinaryReader r) { float F() { float f = r.ReadSingle(); if (float.IsNaN(f) || Mathf.Abs(f) > 1e6f) throw new InvalidDataException(); return f; } return new State { pos = new(F(), F(), F()), vel = new(F(), F(), F()), yaw = F(), phase = F(), hp = F(), max = F(), flags = r.ReadUInt16() }; }
    public static void Write(BinaryWriter w, State s) { foreach (float f in new[] { s.pos.x, s.pos.y, s.pos.z, s.vel.x, s.vel.y, s.vel.z, s.yaw, s.phase, s.hp, s.max }) w.Write(f); w.Write((ushort)s.flags); }
    public void Write(BinaryWriter w) => Write(w, now);
    public void Set(State s) { bool back = !alive && (s.flags & 1) != 0; now = s; from = (s.pos - pos).sqrMagnitude > 16 ? s.pos : pos; k = 0; if (back) { model.Stop(); model.Dissolve(0); model.ResetCape(); } }
    public void Move(string name, float dur) { model.Play(name, dur); if (name == "hit") model.motion.Jolt(-U.Dir(yaw), 1); moveT = 0; moveDur = Mathf.Max(.05f, dur); swing = name.StartsWith("attack") || name.StartsWith("heavy"); }
    public void Look(BinaryReader r) { int tier = Mathf.Clamp(r.ReadByte(), 0, 4); string kind = r.ReadString(), el = r.ReadString(); int armor = Mathf.Clamp(r.ReadByte(), 0, 4); string skin = r.ReadString(); if (!Rpg.Weapons.ContainsKey(kind)) return; if (!Rpg.Elements.ContainsKey(el)) el = null; model.SetWeapon(tier, kind, el); model.SetArmor(armor); model.SetSkin(skin); Kind = kind; trail.SetColor(Tint = el != null ? Rpg.Elements[el].color : Rpg.Shade(kind, skin)); }
    /** While a scene moves this hero, what their machine says about the place does not count. */
    public void Puppet(float dt, Vector3 at, float y) { acted = true; pos = at; yaw = y; trail.Stop(); model.root.SetPositionAndRotation(at, Quaternion.Euler(0, y * Mathf.Rad2Deg, 0)); model.grounded = true; model.vy = 0; model.climbing = model.blocking = model.sprinting = false; model.Show(true); model.Locomotion(0); model.Update(dt); }
    public void Release() { acted = false; pos = from = now.pos; k = 1; }
    public void Update(float dt)
    {
        if (acted) return; k = Mathf.Min(1, k + dt / Net.Glide); pos = Vector3.Lerp(from, now.pos, k); yaw = U.DampAngle(yaw, now.yaw, 18, dt); model.root.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0)); model.Show((pos - Game.player.pos).sqrMagnitude < 150 * 150); moveT += dt; float q = moveT / moveDur; if (swing && q > .24f && q < .8f && alive) trail.Start(); else trail.Stop();
        model.grounded = onGround || !alive; model.vy = now.vel.y; model.climbing = Climbing; model.climbPhase = now.phase; model.blocking = Is(8); model.sprinting = Is(16); float v = alive && onGround && !Climbing ? now.vel.Y(0).magnitude : 0; model.Locomotion(v, v > .3f ? U.Wrap(U.Yaw(now.vel) - yaw) : 0); model.Update(dt); int h = now.flags >> 7 & 3; if (h < 1 || !alive) shell?.Hide(); else { shell ??= new Prop("cocoon", 0, 0); shell.Look(Player.Holds[h - 1]); shell.on = true; shell.pos = pos; shell.yaw = yaw; shell.Draw(dt); }
    }
    public void Destroy() { shell?.Destroy(); trail.Destroy(); UnityEngine.Object.Destroy(model.root.gameObject); model.Show(false); }
}
