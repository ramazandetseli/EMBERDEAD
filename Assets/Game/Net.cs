using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

public enum Role { Off, Host, Guest }

[DefaultExecutionOrder(-300)]
public class Net : MonoBehaviour
{
    enum M : byte { Hello = 1, Welcome, Lobby, Pick, Start, State, Crowd, Spawn, Died, Struck, Cut, Hit, Scorch, Shove, Hurt, Push, Fire, Used, Throw, Boom, Revive, Say, Cue, End, Talk, Restart, Refuse, Spit, Hook, Dust, Bots }

    public const int Port = 27850, Beacon = 27851, Version = 3;
    public class Seat { public int owner = -1; public string name = ""; }
    public struct Room { public string name, address; public int players; public float seen; }

    class Peer
    {
        public int id;
        public string name = "?";
        public TcpClient link;
        public NetworkStream stream;
        public readonly BlockingCollection<byte[]> send = new BlockingCollection<byte[]>();
        public volatile bool dead;
        public bool ready;
    }

    struct Packet { public Peer from; public byte[] data; }

    public static Role role { get; private set; }
    public static bool On => role != Role.Off;
    public static bool Host => role == Role.Host;
    public static bool Guest => role == Role.Guest;
    public static bool Playing;
    public static bool Bots;
    public static int Me;
    public static string Status = "";
    public static string Nick = "";
    public static readonly Seat[] Seats = { new Seat(), new Seat(), new Seat(), new Seat() };
    public static readonly List<Room> Rooms = new List<Room>();
    public static readonly Dictionary<int, Zombie> Crowd = new Dictionary<int, Zombie>();
    static readonly List<Peer> peers = new List<Peer>();
    static readonly ConcurrentQueue<Packet> inbox = new ConcurrentQueue<Packet>();
    static readonly ConcurrentQueue<Peer> joined = new ConcurrentQueue<Peer>();
    static readonly ConcurrentQueue<string> notes = new ConcurrentQueue<string>();
    static readonly List<Usable> things = new List<Usable>();
    static readonly List<FuelBarrel> barrels = new List<FuelBarrel>();
    static TcpListener door;
    static UdpClient shout, ear;
    static Net I;
    static int nextPeer, count, era;
    static bool applying;
    static readonly WeaponDef[] Arms = { WeaponDef.Pistol, WeaponDef.Shotgun, WeaponDef.Rifle, WeaponDef.Arbalet, WeaponDef.Tufek, WeaponDef.Civi, WeaponDef.Alev, WeaponDef.Matkap, WeaponDef.Bicak, WeaponDef.Pala, WeaponDef.Katana, WeaponDef.Balta };
    float stateT, crowdT, beaconT;

    static int Index(WeaponDef d) => d == null ? 255 : Array.IndexOf(Arms, d);
    static WeaponDef Arm(int i) => i >= 0 && i < Arms.Length ? Arms[i] : null;

    public static void Boot()
    {
        if (I == null)
        {
            var g = new GameObject("ag");
            I = g.AddComponent<Net>();
            DontDestroyOnLoad(g);
            Application.quitting += Leave;
            Application.runInBackground = true;
            Nick = PlayerPrefs.GetString("nick", Environment.UserName);
        }
        Crowd.Clear();
        things.Clear();
        barrels.Clear();
        Playing = false;
    }

    static byte[] Pack(M type, Action<BinaryWriter> fill)
    {
        using (var ms = new MemoryStream())
        using (var w = new BinaryWriter(ms, Encoding.UTF8))
        {
            w.Write((ushort)0);
            w.Write((byte)type);
            fill?.Invoke(w);
            w.Flush();
            var b = ms.ToArray();
            int n = b.Length - 2;
            b[0] = (byte)n;
            b[1] = (byte)(n >> 8);
            return b;
        }
    }

    static void Put(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
    static Vector3 Vec(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    static void All(byte[] b, Peer except = null, bool stale = false)
    {
        foreach (var p in peers)
            if (p != except && !p.dead && p.ready && !(stale && p.send.Count > 12)) p.send.Add(b);
    }

    static void Tell(M type, Action<BinaryWriter> fill) => All(Pack(type, fill));

    static void To(int owner, byte[] b)
    {
        foreach (var p in peers) if (p.id == owner && !p.dead) p.send.Add(b);
    }

    public static List<string> Addresses()
    {
        var l = new List<string>();
        try
        {
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (var a in n.GetIPProperties().UnicastAddresses)
                    if (a.Address.AddressFamily == AddressFamily.InterNetwork && !a.Address.ToString().StartsWith("169.254")) l.Add(a.Address + "  (" + n.Name + ")");
            }
        }
        catch (Exception) { }
        return l;
    }

    public static void Open()
    {
        Leave();
        try
        {
            door = new TcpListener(IPAddress.Any, Port);
            door.Start();
        }
        catch (Exception e)
        {
            door = null;
            Status = "Oda açılamadı: " + e.Message;
            return;
        }
        role = Role.Host;
        Me = 0;
        nextPeer = 0;
        Bots = PlayerPrefs.GetInt("bots", 1) == 1;
        foreach (var s in Seats) { s.owner = -1; s.name = ""; }
        Seats[Game.Chosen].owner = 0;
        Seats[Game.Chosen].name = Nick;
        Status = "";
        int mine = era;
        var d = door;
        Run(() =>
        {
            while (mine == era)
            {
                TcpClient c;
                try { c = d.AcceptTcpClient(); } catch (Exception) { return; }
                Begin(c, mine);
            }
        });
        try { shout = new UdpClient { EnableBroadcast = true }; } catch (Exception) { shout = null; }
    }

    public static void Join(string address)
    {
        Leave();
        address = (address ?? "").Trim();
        if (address.Length == 0) { Status = "Önce adres yaz"; return; }
        PlayerPrefs.SetString("adres", address);
        role = Role.Guest;
        Me = -1;
        Status = "Bağlanıyor...";
        int mine = era;
        Run(() =>
        {
            try
            {
                var c = new TcpClient();
                if (!c.ConnectAsync(address, Port).Wait(7000)) throw new TimeoutException();
                if (mine != era) { c.Close(); return; }
                Begin(c, mine);
            }
            catch (Exception) { if (mine == era) notes.Enqueue("Bağlanılamadı"); }
        });
    }

    static void Begin(TcpClient c, int mine)
    {
        c.NoDelay = true;
        var p = new Peer { link = c, stream = c.GetStream() };
        joined.Enqueue(p);
        Run(() =>
        {
            try { foreach (var b in p.send.GetConsumingEnumerable()) p.stream.Write(b, 0, b.Length); }
            catch (Exception) { }
            p.dead = true;
        });
        Run(() =>
        {
            var head = new byte[2];
            try
            {
                while (mine == era)
                {
                    Fill(p.stream, head, 2);
                    var b = new byte[head[0] | head[1] << 8];
                    Fill(p.stream, b, b.Length);
                    inbox.Enqueue(new Packet { from = p, data = b });
                }
            }
            catch (Exception) { }
            p.dead = true;
        });
    }

    static void Fill(NetworkStream s, byte[] b, int n)
    {
        for (int at = 0; at < n;)
        {
            int k = s.Read(b, at, n - at);
            if (k <= 0) throw new IOException();
            at += k;
        }
    }

    static void Run(ThreadStart f) => new Thread(f) { IsBackground = true }.Start();

    public static void Leave()
    {
        era++;
        foreach (var p in peers) { p.dead = true; p.send.CompleteAdding(); try { p.link.Close(); } catch (Exception) { } }
        peers.Clear();
        try { door?.Stop(); } catch (Exception) { }
        try { shout?.Close(); } catch (Exception) { }
        door = null;
        shout = null;
        while (inbox.TryDequeue(out _)) { }
        while (joined.TryDequeue(out var j)) try { j.link.Close(); } catch (Exception) { }
        role = Role.Off;
        Playing = false;
        Status = "";
        Crowd.Clear();
    }

    public static void Listen(bool on)
    {
        if (!on) { try { ear?.Close(); } catch (Exception) { } ear = null; Rooms.Clear(); return; }
        if (ear != null) return;
        try
        {
            ear = new UdpClient();
            ear.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            ear.Client.Bind(new IPEndPoint(IPAddress.Any, Beacon));
        }
        catch (Exception) { ear = null; }
    }

    static void Hear()
    {
        if (ear == null) return;
        try
        {
            while (ear.Available > 0)
            {
                var from = new IPEndPoint(IPAddress.Any, 0);
                var t = Encoding.UTF8.GetString(ear.Receive(ref from)).Split('|');
                if (t.Length != 4 || t[0] != "EMBERDEAD" || t[1] != Version.ToString()) continue;
                string a = from.Address.ToString();
                Rooms.RemoveAll(q => q.address == a);
                int.TryParse(t[3], out int n);
                Rooms.Add(new Room { name = t[2], address = a, players = n, seen = Time.unscaledTime });
            }
        }
        catch (Exception) { }
        Rooms.RemoveAll(q => Time.unscaledTime - q.seen > 4);
    }

    void Update()
    {
        Hear();
        while (notes.TryDequeue(out var n)) { Leave(); Status = n; }
        if (!On) return;
        while (joined.TryDequeue(out var p))
        {
            if (Host) { p.id = ++nextPeer; peers.Add(p); }
            else
            {
                p.ready = true;
                peers.Add(p);
                p.send.Add(Pack(M.Hello, w => { w.Write(Version); w.Write(Nick); }));
                Status = "Odaya giriliyor...";
            }
        }
        for (int i = 0; i < 4000 && inbox.TryDequeue(out var q); i++)
        {
            if (!peers.Contains(q.from)) continue;
            applying = true;
            try { using (var r = new BinaryReader(new MemoryStream(q.data), Encoding.UTF8)) Take(q.from, (M)r.ReadByte(), r, q.data); }
            catch (Exception e) { Debug.LogException(e); }
            applying = false;
            if (!On) return;
        }
        for (int i = peers.Count - 1; i >= 0; i--)
        {
            var p = peers[i];
            if (!p.dead) continue;
            peers.RemoveAt(i);
            p.send.CompleteAdding();
            try { p.link.Close(); } catch (Exception) { }
            if (Guest) { bool was = Playing; Leave(); Status = "Bağlantı koptu"; if (was) Game.Restart(); return; }
            Lost(p);
        }
        float dt = Time.unscaledDeltaTime;
        if (Host && !Playing && shout != null && (beaconT -= dt) <= 0)
        {
            beaconT = 1;
            int used = 0;
            foreach (var s in Seats) if (s.owner >= 0) used++;
            var b = Encoding.UTF8.GetBytes("EMBERDEAD|" + Version + "|" + Nick.Replace("|", "") + "|" + used);
            try { shout.Send(b, b.Length, new IPEndPoint(IPAddress.Broadcast, Beacon)); } catch (Exception) { }
        }
        if (!Playing) return;
        if ((stateT -= dt) <= 0)
        {
            stateT = 0.05f;
            foreach (var s in Survivor.All) if (!s.remote) All(Pack(M.State, w => s.Write(w)), null, true);
        }
        if (Host && (crowdT -= dt) <= 0)
        {
            crowdT = 0.066f;
            All(Pack(M.Crowd, w =>
            {
                int c = 0;
                foreach (var z in Zombie.All) if (!z.dead) c++;
                w.Write((ushort)c);
                foreach (var z in Zombie.All) if (!z.dead) z.Write(w);
            }), null, true);
        }
    }

    static void Lost(Peer p)
    {
        for (int i = 0; i < 4; i++)
        {
            if (Seats[i].owner != p.id) continue;
            Seats[i].owner = -1;
            Seats[i].name = "";
            var s = Survivor.All.Find(q => q.id == i);
            if (Playing && s != null) { s.Free(); Director.Say(Lang.F("{0} oyundan çıktı", p.name)); }
        }
        SendLobby();
    }

    static void SendLobby()
    {
        if (!Host) return;
        All(Pack(M.Lobby, w =>
        {
            w.Write(Bots);
            foreach (var s in Seats) { w.Write(s.owner); w.Write(s.name); }
        }));
    }

    public static void Choose(int seat)
    {
        if (Host) { if (Seat_(0, Nick, seat)) { Game.Chosen = seat; SendLobby(); } }
        else if (Guest) Tell(M.Pick, w => w.Write((byte)seat));
    }

    static bool Seat_(int owner, string name, int seat)
    {
        if (seat < 0 || seat > 3 || Seats[seat].owner >= 0) return false;
        foreach (var s in Seats) if (s.owner == owner) { s.owner = -1; s.name = ""; }
        Seats[seat].owner = owner;
        Seats[seat].name = name;
        return true;
    }

    public static void SetBots(bool on)
    {
        Bots = on;
        PlayerPrefs.SetInt("bots", on ? 1 : 0);
        SendLobby();
    }

    public static void StartGame()
    {
        if (!Host || Playing) return;
        Tell(M.Start, w => w.Write(Bots));
        Launch();
    }

    static void Launch()
    {
        Playing = true;
        count = 0;
        Crowd.Clear();
        Sort();
        for (int i = 0; i < 4; i++) if (Seats[i].owner == Me) Game.Chosen = i;
        Game.Begin();
    }

    static void Sort()
    {
        string Key(Component c) { var p = c.transform.position; return c.GetType().Name + (p.x + 500).ToString("000.0") + (p.z + 500).ToString("000.0") + (p.y + 50).ToString("000.0"); }
        things.Clear();
        foreach (var u in Usable.All) if (!(u is Arrow)) things.Add(u);
        things.Sort((a, b) => string.CompareOrdinal(Key(a), Key(b)));
        barrels.Clear();
        barrels.AddRange(FuelBarrel.All);
        barrels.Sort((a, b) => string.CompareOrdinal(Key(a), Key(b)));
    }

    public static bool Human(int seat) => On && Seats[seat].owner >= 0;
    public static bool Mine(int seat) => !On ? seat == Game.Chosen : Seats[seat].owner == Me;
    static Survivor Man(int id) => Survivor.All.Find(s => s.id == id);
    static Zombie Dead(int id) => Crowd.TryGetValue(id, out var z) && z != null ? z : null;

    void OnApplicationQuit() => Leave();

    // --- oyundan gelen olaylar

    public static void Spawned(Zombie z, float yaw, bool awake)
    {
        if (!Host || !Playing) return;
        z.nid = ++count & 0xffff;
        Crowd[z.nid] = z;
        Vector3 at = z.transform.position;
        Tell(M.Spawn, w => { w.Write((ushort)z.nid); w.Write((byte)z.born); w.Write(z.roll); Put(w, at); w.Write(yaw); w.Write(awake); });
    }

    public static void Died(Zombie z, Vector3 dir, Vector3 at, float dmg, B part, Survivor by, WeaponDef edge)
    {
        if (!Host || !Playing) return;
        float cal = Zombie.Caliber;
        Tell(M.Died, w => { w.Write((ushort)z.nid); Put(w, dir); Put(w, at); w.Write(dmg); w.Write((byte)part); w.Write((byte)(by == null ? 255 : by.id)); w.Write((byte)Index(edge)); w.Write(cal); });
    }

    public static void Struck(Zombie z, Vector3 at, Vector3 dir, float dmg, float push, B part, bool head, Survivor by, WeaponDef edge)
    {
        if (!Host || !Playing) return;
        var b = Pack(M.Struck, w => { w.Write((ushort)z.nid); Put(w, at); Put(w, dir); w.Write(dmg); w.Write(push); w.Write((byte)part); w.Write(head); w.Write(edge != null); });
        Peer skip = by != null && by.remote ? peers.Find(p => p.id == Seats[by.id].owner) : null;
        All(b, skip, true);
    }

    public static void Cut(Zombie z, B bone, Vector3 dir, int chunks, bool clean)
    {
        if (!Host || !Playing || z.nid == 0) return;
        Tell(M.Cut, w => { w.Write((ushort)z.nid); w.Write((byte)bone); Put(w, dir); w.Write((byte)chunks); w.Write(clean); });
    }

    public static void Hit(Zombie z, float dmg, Vector3 at, Vector3 dir, bool head, WeaponDef edge)
    {
        if (!Guest) return;
        float cal = Zombie.Caliber;
        Tell(M.Hit, w => { w.Write((ushort)z.nid); w.Write(dmg); Put(w, at); Put(w, dir); w.Write(head); w.Write((byte)Index(edge)); w.Write(cal); w.Write((byte)Game.Chosen); });
    }

    public static void Scorch(Zombie z, float dmg, Vector3 dir) { if (Guest) Tell(M.Scorch, w => { w.Write((ushort)z.nid); w.Write(dmg); Put(w, dir); w.Write((byte)Game.Chosen); }); }
    public static void Shove(Zombie z, Vector3 dir) { if (Guest) Tell(M.Shove, w => { w.Write((ushort)z.nid); Put(w, dir); }); }
    public static void Hurt(Survivor s, float dmg, Vector3 from) { if (Host) To(Seats[s.id].owner, Pack(M.Hurt, w => { w.Write((byte)s.id); w.Write(dmg); Put(w, from); })); }
    public static void Push(Survivor s, Vector3 v) { if (Host) To(Seats[s.id].owner, Pack(M.Push, w => { w.Write((byte)s.id); Put(w, v); })); }

    public static void Fire(Survivor s, Weapon a, Vector3 muzzle)
    {
        if (!Playing || s.remote) return;
        Vector3 dir = s.AimDir;
        Tell(M.Fire, w => { w.Write((byte)s.id); w.Write((byte)Index(a.def)); Put(w, muzzle); Put(w, dir); w.Write(a.quiet); });
    }

    public static void Used(Usable u, Survivor s, Weapon old)
    {
        if (!Playing || applying || u is Arrow) return;
        int i = things.IndexOf(u);
        if (i < 0) return;
        Tell(M.Used, w => { w.Write((ushort)i); w.Write((byte)s.id); w.Write((byte)(old == null ? 255 : Index(old.def))); w.Write((ushort)(old == null ? 0 : old.ammo)); w.Write((ushort)(old == null ? 0 : old.reserve)); });
    }

    public static void Throw(Survivor s, Vector3 at, Vector3 v) { if (Playing && !applying) Tell(M.Throw, w => { w.Write((byte)s.id); Put(w, at); Put(w, v); }); }
    public static void Boom(FuelBarrel b) { int i = barrels.IndexOf(b); if (Playing && !applying && i >= 0) Tell(M.Boom, w => w.Write((byte)i)); }
    public static void Revive(int id) { if (Playing) Tell(M.Revive, w => w.Write((byte)id)); }
    public static void Say(string s) { if (Host && Playing && !applying) Tell(M.Say, w => w.Write(s ?? "")); }
    public static void Cue(string cue, string sound, Vector3 at) { if (Host && Playing) Tell(M.Cue, w => { w.Write(cue ?? ""); w.Write(sound ?? ""); Put(w, at); }); }
    public static void End(GameState s) { if (Host && Playing) Tell(M.End, w => w.Write((byte)s)); }
    public static void Talk(int who, string what) { if (Playing && !applying) Tell(M.Talk, w => { w.Write((byte)who); w.Write(what); }); }
    public static void Restart() { if (Host && !applying) Tell(M.Restart, null); }
    public static void Spit(Zombie z, Vector3 from, Vector3 to) { if (Host && Playing) Tell(M.Spit, w => { w.Write((ushort)z.nid); Put(w, from); Put(w, to); }); }
    public static void Hook(Zombie z, Vector3 from, Vector3 dir) { if (Host && Playing) Tell(M.Hook, w => { w.Write((ushort)z.nid); Put(w, from); Put(w, dir); }); }
    public static void Dust(Vector3 at, float r, float life) { if (Host && Playing) Tell(M.Dust, w => { Put(w, at); w.Write(r); w.Write(life); }); }

    // --- gelen paketler

    static void Take(Peer from, M type, BinaryReader r, byte[] raw)
    {
        void Relay()
        {
            if (!Host) return;
            var b = new byte[raw.Length + 2];
            b[0] = (byte)raw.Length;
            b[1] = (byte)(raw.Length >> 8);
            Buffer.BlockCopy(raw, 0, b, 2, raw.Length);
            All(b, from, type == M.State);
        }

        switch (type)
        {
            case M.Hello:
                {
                    if (!Host || from.ready) return;
                    int v = r.ReadInt32();
                    from.name = r.ReadString();
                    if (from.name.Length > 18) from.name = from.name.Substring(0, 18);
                    int free = Array.FindIndex(Seats, s => s.owner < 0);
                    string no = v != Version ? "Oyun sürümleri farklı" : Playing ? "Oyun başlamış, bitmesini bekle" : free < 0 ? "Oda dolu" : null;
                    if (no != null) { from.send.Add(Pack(M.Refuse, w => w.Write(no))); return; }
                    from.ready = true;
                    from.send.Add(Pack(M.Welcome, w => w.Write(from.id)));
                    Seat_(from.id, from.name, free);
                    SendLobby();
                    return;
                }
            case M.Refuse: { string why = r.ReadString(); Leave(); Status = why; return; }
            case M.Welcome: Me = r.ReadInt32(); Status = ""; return;
            case M.Lobby:
                Bots = r.ReadBoolean();
                foreach (var s in Seats) { s.owner = r.ReadInt32(); s.name = r.ReadString(); }
                for (int i = 0; i < 4; i++) if (Seats[i].owner == Me && !Playing) Game.Chosen = i;
                return;
            case M.Pick: if (Host && !Playing) { Seat_(from.id, from.name, r.ReadByte()); SendLobby(); } return;
            case M.Start: Bots = r.ReadBoolean(); Launch(); return;
            case M.Restart: Game.Restart(); return;
        }
        if (!Playing) return;
        switch (type)
        {
            case M.State:
                {
                    int id = r.ReadByte();
                    var s = Man(id);
                    if (s == null || !s.remote || Host && Seats[id].owner != from.id) return;
                    s.Read(r);
                    Relay();
                    return;
                }
            case M.Crowd:
                for (int n = r.ReadUInt16(); n > 0; n--)
                {
                    int id = r.ReadUInt16();
                    Crowd.TryGetValue(id, out var z);
                    Zombie.Read(z, r);
                }
                return;
            case M.Spawn:
                {
                    int id = r.ReadUInt16();
                    var k = (Kind)r.ReadByte();
                    int roll = r.ReadInt32();
                    Vector3 at = Vec(r);
                    float yaw = r.ReadSingle();
                    Crowd[id] = Zombie.Puppet(k, at, yaw, r.ReadBoolean(), roll, id);
                    return;
                }
            case M.Died:
                {
                    var z = Dead(r.ReadUInt16());
                    Vector3 dir = Vec(r), at = Vec(r);
                    float dmg = r.ReadSingle();
                    var part = (B)r.ReadByte();
                    int by = r.ReadByte();
                    var edge = Arm(r.ReadByte());
                    float cal = r.ReadSingle();
                    if (z == null || z.dead) return;
                    Zombie.Caliber = cal;
                    z.Fall(dir, at, dmg, part, by == 255 ? null : Man(by), edge);
                    Zombie.Caliber = 0;
                    return;
                }
            case M.Struck:
                {
                    var z = Dead(r.ReadUInt16());
                    Vector3 at = Vec(r), dir = Vec(r);
                    float dmg = r.ReadSingle(), push = r.ReadSingle();
                    var part = (B)r.ReadByte();
                    bool head = r.ReadBoolean(), blade = r.ReadBoolean();
                    if (z != null) z.Struck(at, dir, dmg, push, part, head, blade);
                    return;
                }
            case M.Cut:
                {
                    var z = Dead(r.ReadUInt16());
                    var bone = (B)r.ReadByte();
                    Vector3 dir = Vec(r);
                    int chunks = r.ReadByte();
                    if (z != null) z.Lose(bone, dir, chunks, r.ReadBoolean());
                    return;
                }
            case M.Hit:
                {
                    var z = Dead(r.ReadUInt16());
                    float dmg = Mathf.Clamp(r.ReadSingle(), 0, 1500);
                    Vector3 at = Vec(r), dir = Vec(r);
                    bool head = r.ReadBoolean();
                    var edge = Arm(r.ReadByte());
                    float cal = r.ReadSingle();
                    var by = Man(r.ReadByte());
                    if (z == null || by == null || z.dead) return;
                    Zombie.Caliber = cal;
                    z.Hurt(dmg, z.transform.position + Vector3.ClampMagnitude(at - z.transform.position, 2.6f), dir, by, head, edge);
                    Zombie.Caliber = 0;
                    return;
                }
            case M.Scorch: { var z = Dead(r.ReadUInt16()); float d = r.ReadSingle(); Vector3 dir = Vec(r); var by = Man(r.ReadByte()); if (z != null && by != null) z.Scorch(d, dir, by); return; }
            case M.Shove: { var z = Dead(r.ReadUInt16()); Vector3 dir = Vec(r); if (z != null) z.Stagger(dir); return; }
            case M.Hurt: { var s = Man(r.ReadByte()); float d = r.ReadSingle(); Vector3 a = Vec(r); if (s != null && !s.remote) s.Hurt(d, a); return; }
            case M.Push: { var s = Man(r.ReadByte()); Vector3 v = Vec(r); if (s != null && !s.remote) s.Knock(v); return; }
            case M.Fire:
                {
                    var s = Man(r.ReadByte());
                    var d = Arm(r.ReadByte());
                    Vector3 at = Vec(r), dir = Vec(r);
                    bool quiet = r.ReadBoolean();
                    Relay();
                    if (s != null && s.remote && d != null) s.Fired(d, at, dir, quiet);
                    return;
                }
            case M.Used:
                {
                    int i = r.ReadUInt16();
                    var s = Man(r.ReadByte());
                    var old = Arm(r.ReadByte());
                    int ammo = r.ReadUInt16(), reserve = r.ReadUInt16();
                    Relay();
                    if (i >= things.Count || things[i] == null || s == null) return;
                    if (things[i] is Pickup p) p.Taken(old == null ? null : new Weapon(old) { ammo = ammo, reserve = reserve });
                    else things[i].Use(s);
                    return;
                }
            case M.Throw: { var s = Man(r.ReadByte()); Vector3 a = Vec(r), v = Vec(r); Relay(); if (s != null) Dynamite.Throw(a, v, s); return; }
            case M.Boom: { int i = r.ReadByte(); Relay(); if (i < barrels.Count && barrels[i] != null) barrels[i].Hurt(999); return; }
            case M.Revive: { var s = Man(r.ReadByte()); Relay(); if (s != null && !s.remote && s.life == Life.Down) s.GetUp(); return; }
            case M.Say: Director.Say(Lang.T(r.ReadString())); return;
            case M.Cue: { string c = r.ReadString(), q = r.ReadString(); Director.Echo(c, q, Vec(r)); return; }
            case M.End: Game.Finish((GameState)r.ReadByte()); return;
            case M.Talk: { var s = Man(r.ReadByte()); string what = r.ReadString(); Relay(); if (s != null) global::Talk.Say(s, what); return; }
            case M.Spit: { var z = Dead(r.ReadUInt16()); Vector3 a = Vec(r), b = Vec(r); if (z != null) global::Spit.Launch(z, a, b); return; }
            case M.Hook: { var z = Dead(r.ReadUInt16()); Vector3 a = Vec(r), b = Vec(r); if (z != null) z.Fling(a, b); return; }
            case M.Dust: { Vector3 a = Vec(r); float q = r.ReadSingle(); DustCloud.Make(a, q, r.ReadSingle()); return; }
        }
    }
}
