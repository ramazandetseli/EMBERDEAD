using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum Kind { Common, Ciglik, Ciger, Kanca, Katran, Grizu, Kazici, Kosucu, Zirhli, Surungen, Kor }
public enum Mind { Idle, Alert, Investigate, Chase, Search }

public class Zombie : MonoBehaviour
{
    public static readonly List<Zombie> All = new List<Zombie>();
    public static float Caliber;
    public static Zombie Speaker;
    public static string Words = "";
    public static float WordsTime;
    static List<string[]> lines;
    static int lastLine;
    static readonly string[] Commons = { "inf_miner", "inf_plaid", "inf_heavy", "inf_woman", "inf_suit" };

    public Kind kind;
    public Mind mind;
    public bool dead, hunter, fake, puppet;
    public int nid, roll;
    public Kind born;
    Vector3 netAt, netV;
    float netYaw, netT;
    public bool awake => mind == Mind.Chase;
    public Survivor prey;
    public Vector3 spot;
    public float notice, seen = 99, mindTime;
    public float hp, maxHp;
    NavMeshAgent agent;
    Rig rig;
    GameObject model;
    CapsuleCollider torso;
    Transform headZone;
    float reach, damage, topSpeed, attack = -1, attackLen = 0.72f, attackCd, stagger, think, gait, voice, special, casting, deadTime, seed, lean, charge, wanderT;
    float rage, limp, react, scent, painT, hitSum, voicePitch = 1, lastPhase, searchLeft, shout;
    int voiceId;
    public bool Basic => kind == Kind.Common || kind > Kind.Kazici;
    class Wound { public B bone; public Vector3 at, dir; public float life, full, power; }
    readonly List<Wound> wounds = new List<Wound>();
    Ragdoll doll;
    Flesh flesh;
    Wounds marks;
    List<SkinnedMeshRenderer> bodies;
    Mesh[] own;
    readonly List<KeyValuePair<B, float>> cuts = new List<KeyValuePair<B, float>>();
    float twitch, life;
    Transform held;
    Hook hook;
    public Rig Bones => rig;
    public bool Holding => hook != null && hook.Taut;
    public Vector3 Grip => rig.World(B.hand_r) + model.transform.rotation * rig.acc[(int)B.hand_r] * new Vector3(0, -0.07f, 0.03f);
    Transform helmet;
    Light fire;
    AudioSource sizzle;
    Stride stride;
    readonly Jolt jolt = new Jolt();
    Vector3 knock, nick;
    B nickBone = B.spine_03;
    float numb, gazeY, gazeX, fold, helm, legHp, leap = -1, leapCd, burning, burnTick, thud = -9, corpseT;
    bool pooled, oneArm;
    float scorched, curl;
    bool seated, talker;
    MaterialPropertyBlock tint;
    Vector3 leapDir;
    float prone;
    int falls;
    bool both, seeing;
    bool hit, leftHand;
    int act;
    float actB, buckle;
    Vector3 chargeDir;

    public Vector3 AimPoint => rig != null && !dead ? rig.World(Basic ? B.neck_01 : B.spine_03) : transform.position + Vector3.up * 1.3f;
    public Vector3 Nick => rig.World(nickBone) + model.transform.rotation * rig.acc[(int)nickBone] * nick;
    public Vector3 HeadPoint => rig.World(B.head) + Vector3.up * 0.08f;

    public static Zombie Spawn(Kind k, Vector3 at, float yaw, bool awake, bool fake = false)
    {
        var g = new GameObject(k.ToString());
        g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
        var z = g.AddComponent<Zombie>();
        z.kind = z.born = k;
        z.hunter = awake;
        z.fake = fake;
        if (!Net.On || fake) { z.Setup(awake); return z; }
        z.roll = Random.Range(1, int.MaxValue);
        z.Rolled(awake);
        Net.Spawned(z, yaw, awake);
        return z;
    }

    void Rolled(bool now)
    {
        var keep = Random.state;
        Random.InitState(roll);
        Setup(now);
        Random.state = keep;
    }

    public static Zombie Puppet(Kind k, Vector3 at, float yaw, bool awake, int roll, int id)
    {
        var g = new GameObject(k.ToString());
        g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
        var z = g.AddComponent<Zombie>();
        z.kind = z.born = k;
        z.hunter = awake;
        z.puppet = true;
        z.roll = roll;
        z.nid = id;
        z.Rolled(awake);
        z.netAt = at;
        z.netYaw = yaw;
        z.agent.enabled = false;
        return z;
    }

    static byte Tiny(float v, float k) => (byte)Mathf.Clamp(Mathf.RoundToInt(v * k), 0, 255);

    public void Write(System.IO.BinaryWriter w)
    {
        Vector3 p = transform.position;
        w.Write((ushort)nid);
        w.Write((short)Mathf.RoundToInt(p.x * 100));
        w.Write((short)Mathf.RoundToInt(p.y * 100));
        w.Write((short)Mathf.RoundToInt(p.z * 100));
        w.Write((byte)Mathf.RoundToInt(Mathf.Repeat(transform.eulerAngles.y, 360) / 360 * 255));
        w.Write((byte)((int)mind | (both ? 8 : 0) | (leftHand ? 16 : 0) | (kind == Kind.Surungen ? 32 : 0) | (burning > 0 ? 64 : 0) | (react > 0 ? 128 : 0)));
        w.Write((sbyte)(prey != null ? prey.id : -1));
        w.Write(attack < 0 ? (byte)255 : Tiny(attack, 200));
        w.Write(Tiny(attackLen, 100));
        w.Write(Tiny(casting, 60));
        w.Write(leap < 0 ? (byte)255 : Tiny(leap, 200));
        w.Write(Tiny(charge, 100));
        w.Write((byte)(act | Mathf.RoundToInt(Mathf.Clamp01(actB) * 15) << 4));
        w.Write(Tiny(limp, 200));
    }

    public static void Read(Zombie z, System.IO.BinaryReader r)
    {
        var at = new Vector3(r.ReadInt16() / 100f, r.ReadInt16() / 100f, r.ReadInt16() / 100f);
        float turn = r.ReadByte() / 255f * 360;
        int f = r.ReadByte(), who = r.ReadSByte();
        byte hit = r.ReadByte(), len = r.ReadByte(), cast = r.ReadByte(), jump = r.ReadByte(), rush = r.ReadByte(), pose = r.ReadByte(), lame = r.ReadByte();
        if (z == null || z.dead) return;
        z.netV = z.netT > 0.02f && z.netT < 0.5f ? Vector3.ClampMagnitude((at - z.netAt) / z.netT, 11) : Vector3.zero;
        z.netAt = at;
        z.netYaw = turn;
        z.netT = 0;
        z.mind = (Mind)(f & 7);
        z.both = (f & 8) != 0;
        if (hit != 255) z.leftHand = (f & 16) != 0;
        if ((f & 32) != 0 && z.kind != Kind.Surungen) { z.kind = Kind.Surungen; z.Crawl(); }
        z.burning = (f & 64) != 0 ? 0.5f : 0;
        z.react = (f & 128) != 0 ? 0.2f : 0;
        z.prey = who < 0 ? null : Survivor.All.Find(s => s.id == who);
        float strike = hit == 255 ? -1 : hit / 200f;
        if (strike >= 0 && z.attack < 0) z.Voice(z.Call("z_attack", "zs_attack", "zc_wheeze", "zk_roar"), 0.9f, 40, 2);
        z.attack = strike;
        z.attackLen = Mathf.Max(0.3f, len / 100f);
        float cs = cast / 60f;
        if (cs > 0 && z.casting <= 0) z.Voice(z.kind == Kind.Ciglik ? "zs_scream" : z.kind == Kind.Ciger ? "zc_wheeze" : z.kind == Kind.Kanca ? "zn_roam" : z.kind == Kind.Katran ? "zt_spit" : z.kind == Kind.Grizu ? "zg_swell" : "zk_roar", 1, z.kind == Kind.Ciglik ? 150 : 70, 3);
        z.casting = cs;
        z.leap = jump == 255 ? -1 : jump / 200f;
        z.charge = rush / 100f;
        z.chargeDir = Quaternion.Euler(0, turn, 0) * Vector3.forward;
        z.act = pose & 15;
        z.actB = (pose >> 4) / 15f;
        z.limp = lame / 200f;
        z.seen = z.mind == Mind.Chase ? 0 : 99;
    }

    void Shadow(float dt)
    {
        netT += dt;
        Vector3 want = netAt + netV * Mathf.Min(netT, 0.16f);
        transform.position = (want - transform.position).sqrMagnitude > 16 ? want : Vector3.Lerp(transform.position, want, 1 - Mathf.Exp(-13 * dt));
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, netYaw, 0), 1 - Mathf.Exp(-12 * dt));
        stagger -= dt;
        react -= dt;
        numb = Mathf.MoveTowards(numb, 0, dt * 1.5f);
        buckle = Mathf.MoveTowards(buckle, 0, dt * 1.3f);
        if (attack >= 0 && (attack += dt / attackLen) > 1) attack = -1;
        if (casting > 0) casting -= dt;
        if (leap >= 0)
        {
            leap += dt;
            float k = Mathf.Clamp01((leap - 0.24f) / 0.5f);
            model.transform.localPosition = Vector3.up * (4 * k * (1 - k) * 0.75f);
        }
        else if (kind != Kind.Surungen) model.transform.localPosition = Vector3.zero;
        mindTime += dt;
        Speak(dt);
    }

    public void Fall(Vector3 dir, Vector3 at, float dmg, B part, Survivor by, WeaponDef edge)
    {
        if (Caliber > 0) Pierce(at, dir, part, true);
        else if (by == null || !by.isPlayer) Fx.Blood(at, dir, part == B.head, Mathf.Min(60, dmg));
        Die(dir, at, dmg, part, by, edge);
    }

    public void Struck(Vector3 at, Vector3 dir, float dmg, float push, B part, bool head, bool blade)
    {
        if (dead) return;
        Fx.Blood(at, dir, head, dmg);
        Sfx.Play(blade ? "blade_hit" : "hit_flesh", at, 0.8f, 40, 1, 1);
        nickBone = part;
        nick = Quaternion.Inverse(model.transform.rotation * rig.acc[(int)part]) * (at - rig.World(part));
        stagger = Mathf.Max(stagger, blade ? 0.5f : 0.17f);
        if (Leg(part)) { buckle = 1; stride.knee = part == B.thigh_l || part == B.calf_l ? 0 : 1; }
        Shake(at, dir, push, part, 1);
    }

    public void Lose(B bone, Vector3 dir, int chunks, bool clean) => Chop(bone, dir, chunks, clean);

    public void Fling(Vector3 from, Vector3 dir)
    {
        if (hook != null) Destroy(hook.gameObject);
        hook = Hook.Throw(this, from, dir);
    }

    static float Height(string m) => m == "inf_suit" ? 0.93f : m == "inf_kosucu" ? 0.91f : m == "inf_zirhli" ? 0.94f : m == "inf_heavy" ? 1.03f : m == "sp_ciglik" ? 0.86f : m == "sp_kazici" ? 0.95f : 1;

    void Setup(bool now)
    {
        seed = Random.value * 100;
        string m = kind == Kind.Ciglik ? "sp_ciglik" : kind == Kind.Ciger ? "sp_ciger" : kind == Kind.Kazici ? "sp_kazici" : Commons[Random.Range(0, Commons.Length)];
        string own = kind == Kind.Kosucu ? "inf_kosucu" : kind == Kind.Zirhli ? "inf_zirhli" : kind == Kind.Kor ? "inf_kor" : null;
        if (kind == Kind.Kanca) own = "sp_kancaci";
        if (kind == Kind.Katran) own = "sp_katranci";
        if (kind == Kind.Grizu) own = "sp_grizu";
        if (own != null) { if (Bank.Has(own)) m = own; else kind = Kind.Common; }
        model = Bank.Make(m, transform);
        rig = new Rig(model.transform);
        stride = new Stride(rig, seed);
        flesh = Flesh.Of(m, rig, model);
        if (flesh != null)
        {
            rig.whole = true;
            bodies = Flesh.Bodies(model);
            marks = new Wounds(flesh, model.transform, bodies[0]);
        }
        hp = maxHp = kind == Kind.Ciglik ? 560 : kind == Kind.Ciger ? 800 : kind == Kind.Kanca ? 420 : kind == Kind.Katran ? 320 : kind == Kind.Grizu ? 230 : kind == Kind.Kazici ? 5200 : kind == Kind.Zirhli ? 185 : kind == Kind.Kosucu ? 115 : kind == Kind.Kor ? 175 : kind == Kind.Surungen ? 100 : m == "inf_heavy" ? 215 : Random.Range(140f, 185f);
        legHp = maxHp * 0.6f;
        damage = kind == Kind.Kazici ? 34 : kind == Kind.Ciger || kind == Kind.Zirhli ? 18 : kind == Kind.Ciglik || kind == Kind.Kor ? 15 : m == "inf_heavy" ? 16 : 12.5f;
        reach = kind == Kind.Kazici ? 2.3f : 1.35f;
        float r = Random.value;
        topSpeed = kind == Kind.Kazici ? 3.9f : kind == Kind.Ciger ? 2.1f : kind == Kind.Ciglik ? 2.9f : now ? Random.Range(3.7f, 5.1f) : r < 0.16f ? Random.Range(1.3f, 2) : r < 0.7f ? Random.Range(2.7f, 3.8f) : Random.Range(3.9f, 4.9f);
        if (kind == Kind.Kosucu) topSpeed = Random.Range(5.2f, 5.8f);
        if (kind == Kind.Zirhli) topSpeed = Random.Range(2.4f, 2.9f);
        if (kind == Kind.Kor) topSpeed = Random.Range(2.7f, 3.3f);
        if (kind == Kind.Surungen) topSpeed = Random.Range(1.1f, 1.6f);
        if (kind == Kind.Kanca) topSpeed = 2.7f;
        if (kind == Kind.Katran) topSpeed = 3.3f;
        if (kind == Kind.Grizu) topSpeed = 3.5f;
        model.transform.localScale = Vector3.one * (Height(m) * (Basic ? Random.Range(0.96f, 1.04f) : 1));
        rig.bulk = kind == Kind.Kazici ? 1.12f : kind == Kind.Kosucu ? 1.05f : m == "inf_heavy" ? Random.Range(1.12f, 1.2f) : m == "inf_woman" ? Random.Range(1.03f, 1.1f) : Random.Range(1.07f, 1.17f);
        rage = Random.Range(0.9f, 1.45f);
        voicePitch = (m == "inf_woman" ? 1.17f : m == "inf_heavy" || kind == Kind.Zirhli ? 0.86f : kind == Kind.Kor ? 0.8f : kind == Kind.Kosucu ? 1.1f : 1) * Random.Range(0.92f, 1.08f);
        spot = transform.position;
        gait = Random.Range(0.86f, 1.12f) * (kind == Kind.Kazici ? 1.12f : 1);
        stride.loose = kind == Kind.Kosucu ? 0.6f : kind == Kind.Kazici ? 1.1f : Random.Range(0.8f, 1.6f);
        stride.width = kind == Kind.Kazici ? 1.5f : Random.Range(0.75f, 1.25f);
        lean = Random.Range(8f, 24f);
        agent = gameObject.AddComponent<NavMeshAgent>();
        agent.radius = kind == Kind.Kazici ? 0.6f : 0.3f;
        agent.height = kind == Kind.Kazici ? 2.4f : 1.8f;
        agent.acceleration = kind == Kind.Kosucu ? 15 : 11;
        agent.angularSpeed = 0;
        agent.updateRotation = false;
        agent.stoppingDistance = reach * 0.6f;
        agent.avoidancePriority = Random.Range(20, 80);
        agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
        Layers.Set(gameObject, Layers.Body);
        torso = gameObject.AddComponent<CapsuleCollider>();
        torso.isTrigger = true;
        torso.radius = kind == Kind.Kazici ? 0.52f : 0.29f;
        torso.height = 1.5f * rig.scale;
        torso.center = new Vector3(0, 0.76f * rig.scale, 0);
        var b = gameObject.AddComponent<HitZone>();
        b.owner = this;
        headZone = new GameObject("headzone").transform;
        headZone.gameObject.layer = Layers.Body;
        headZone.SetParent(transform, false);
        var h = headZone.gameObject.AddComponent<SphereCollider>();
        h.isTrigger = true;
        h.radius = 0.17f * rig.scale;
        var hz = headZone.gameObject.AddComponent<HitZone>();
        hz.owner = this;
        hz.mult = Basic ? 4 : 2;
        if (kind == Kind.Zirhli && Bank.Has("helmet"))
        {
            helm = 95;
            helmet = Bank.Make("helmet", transform).transform;
            Layers.Set(helmet.gameObject, Layers.Body);
        }
        if (kind == Kind.Kor)
        {
            fire = new GameObject("kor").AddComponent<Light>();
            fire.transform.SetParent(transform, false);
            fire.transform.localPosition = Vector3.up * 1.2f;
            fire.range = 5.5f;
            fire.color = new Color(1, 0.42f, 0.12f);
        }
        if (kind == Kind.Surungen) { rig.Begin(Vector3.zero, Quaternion.identity); rig.Spine(); Remove(B.calf_l, 0.25f); if (Random.value < 0.6f) Remove(B.calf_r, 0.4f); Crawl(); prone = 1; }
        if (kind == Kind.Grizu)
        {
            fire = new GameObject("grizu").AddComponent<Light>();
            fire.transform.SetParent(transform, false);
            fire.transform.localPosition = new Vector3(0, 1.15f, 0.3f);
            fire.range = 4.5f;
            fire.color = new Color(1, 0.5f, 0.16f);
        }
        if (kind == Kind.Kanca && Bank.Has("kanca")) held = Bank.Make("kanca", transform).transform;
        voice = Random.Range(0.5f, 5);
        talker = Basic && !fake && kind != Kind.Surungen && Random.value < 0.14f;
        special = Random.Range(1.5f, 3);
        if (kind == Kind.Kanca || kind == Kind.Katran) special = Random.Range(0.3f, 0.9f);
        if (fake)
        {
            Vision.Ghosts.Add(this);
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            agent.radius = 0.05f;
            agent.avoidancePriority = 99;
            prey = Game.Player;
            foreach (var q in GetComponentsInChildren<Renderer>()) q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        else All.Add(this);
        if (now) Hunt(null, false);
        else if (Basic && kind != Kind.Surungen && kind != Kind.Kor) Daze();
        Pose(0.01f);
    }

    public void Sleep()
    {
        act = 1;
        actB = 1;
        talker = Random.value < 0.4f;
    }

    void Daze()
    {
        float r = Random.value;
        act = r < 0.17f ? 1 : r < 0.31f ? 2 : r < 0.5f ? 3 : 0;
        if (act == 3)
        {
            act = 0;
            for (int i = 0; i < 8; i++)
            {
                Vector3 d = Quaternion.Euler(0, seed * 40 + i * 45, 0) * Vector3.forward;
                if (!Physics.Raycast(transform.position + Vector3.up * 1.5f, d, out var h, 4.5f, Layers.WorldMask, QueryTriggerInteraction.Ignore) || Mathf.Abs(h.normal.y) > 0.2f) continue;
                if (!NavMesh.SamplePosition(h.point + h.normal * 0.45f + Vector3.down * 1.5f, out var n, 0.8f, NavMesh.AllAreas)) continue;
                transform.SetPositionAndRotation(n.position, Quaternion.LookRotation(new Vector3(-h.normal.x, 0, -h.normal.z)));
                act = 3;
                break;
            }
        }
        actB = act > 0 ? 1 : 0;
        if (act == 2 && Random.value < 0.7f) Fx.Pool(transform.position + transform.forward * 0.5f, Random.Range(0.8f, 1.4f));
    }

    void OnDestroy()
    {
        All.Remove(this);
        Vision.Ghosts.Remove(this);
        Sfx.End(sizzle);
        marks?.Free();
        if (own != null) foreach (var m in own) Destroy(m);
    }

    void Go(Mind m)
    {
        if (mind == m) return;
        mind = m;
        mindTime = 0;
        wanderT = 0;
    }

    public void Vanish()
    {
        if (!fake || dead) return;
        dead = true;
        Vision.Ghosts.Remove(this);
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        for (int i = 0; i < 4; i++) Fx.Wisp(transform.position + Vector3.up * (0.3f + i * 0.42f));
        Destroy(gameObject);
    }

    void Voice(string what, float vol, float range, int priority)
    {
        if (fake) return;
        if (Sfx.Speaking() > (priority < 2 ? 4 : 7) && priority < 3) return;
        Sfx.Stop(voiceId, 9);
        voiceId = Sfx.Speak(what, transform, HeadPoint, vol, range, voicePitch, priority);
        voice = Random.Range(1.6f, 4.6f) / rage;
    }

    string Call(string common, string scream, string lung, string giant) => kind == Kind.Kanca || kind == Kind.Katran || kind == Kind.Grizu ? common == "z_die" || common == "z_pain" || common == "z_attack" ? common : kind == Kind.Kanca ? "zn_roam" : kind == Kind.Katran ? "zt_roam" : "zg_roam" : Basic ? common : kind == Kind.Ciglik ? scream : kind == Kind.Ciger ? lung : giant;

    public void Hunt(Survivor who, bool loud)
    {
        if (dead) return;
        if (who != null) { prey = who; spot = who.Position; seen = 0; }
        if (mind == Mind.Chase) return;
        bool fresh = mind != Mind.Search;
        Go(Mind.Chase);
        react = loud && fresh && Basic ? Random.Range(0.18f, 0.55f) / rage : 0;
        scent = 0;
        if (who == null) seen = 0;
        if (loud) Voice(Call("z_alert", "zs_chase", "zc_wheeze", "zk_roar"), 0.95f, 60, 2);
    }

    public void Listen(Vector3 at, float distance, float clarity, Survivor by)
    {
        if (dead) return;
        bool near = by != null && distance < 3.5f && clarity > 0.45f;
        if (mind == Mind.Chase)
        {
            if (seen > 1.5f) { spot = at; seen = Mathf.Min(seen, 2); if (by != null && clarity > 0.5f) prey = by; }
            return;
        }
        if (near && mind != Mind.Idle) { Hunt(by, true); return; }
        float will = clarity * (1.1f + 0.5f * rage) + (mind != Mind.Idle ? 0.35f : 0);
        notice = Mathf.Min(0.75f, notice + clarity * 0.4f);
        Vector2 off = Random.insideUnitCircle * Senses.Error(distance, clarity);
        spot = at + new Vector3(off.x, 0, off.y);
        if (will > Random.Range(0.25f, 0.9f))
        {
            if (mind == Mind.Investigate) return;
            if (mind != Mind.Search) react = Random.Range(0.15f, 1.1f) / rage;
            Go(Mind.Investigate);
        }
        else if (mind == Mind.Idle) Go(Mind.Alert);
        if (shout <= 0 && Random.value < 0.45f) { shout = 6; Voice(Call("z_search", "zs_chase", "zc_roam", "zk_roar"), 0.6f, 40, 1); }
    }

    public void Stagger(Vector3 dir)
    {
        if (dead || kind == Kind.Kazici) return;
        stagger = Basic ? 1.1f : 0.9f;
        if (puppet)
        {
            Net.Shove(this, dir);
            if (hook != null) hook.Release();
            Shake(AimPoint, dir, 1.9f, B.spine_03, 1);
            Sfx.Play("body_flesh", AimPoint, 0.8f, 26, 1, 1);
            return;
        }
        if (hook != null) hook.Release();
        if (kind == Kind.Kanca || kind == Kind.Katran) casting = 0;
        attack = -1;
        Shake(AimPoint, dir, 1.9f, B.spine_03, 1);
        knock = dir * 3.6f;
        Sfx.Play("body_flesh", AimPoint, 0.8f, 26, 1, 1);
        Hurt(Basic ? 9 : 4, AimPoint, dir, null, false);
        if (!dead) Hunt(prey, false);
    }

    B Struck(Vector3 at)
    {
        B best = B.spine_03;
        float d = 9;
        foreach (B b in Parts)
        {
            if (rig.Gone(b)) continue;
            float m = (rig.World(b) - at).sqrMagnitude;
            if (m < d) { d = m; best = b; }
        }
        return best;
    }

    static readonly B[] Parts = { B.spine_01, B.spine_02, B.spine_03, B.upperarm_l, B.upperarm_r, B.lowerarm_l, B.lowerarm_r, B.thigh_l, B.thigh_r, B.calf_l, B.calf_r };

    static bool Arm(B b) => b == B.upperarm_l || b == B.upperarm_r || b == B.lowerarm_l || b == B.lowerarm_r;
    static bool Leg(B b) => b == B.thigh_l || b == B.thigh_r || b == B.calf_l || b == B.calf_r;

    void Bleed(B bone, Vector3 at, Vector3 dir, float life, float power)
    {
        if (wounds.Count > 5) wounds.RemoveAt(0);
        var inv = Quaternion.Inverse(model.transform.rotation * rig.acc[(int)bone]);
        wounds.Add(new Wound { bone = bone, at = inv * (at - rig.World(bone)), dir = inv * dir, life = life, full = life, power = power });
    }

    static float Point(ref B bone)
    {
        bool deep = Random.value < 0.5f;
        if (bone == B.head) { bone = B.neck_01; return 0.6f; }
        if (Arm(bone)) { if (deep) bone--; return deep ? 0.5f : 0.3f; }
        if (deep) bone--;
        return deep ? 0.62f : 0.25f;
    }

    Transform Remove(B bone, float t)
    {
        rig.Sever(bone);
        if (flesh == null)
        {
            if (!Bank.Has("stump")) return null;
            var g = Bank.Make("stump", rig.bones[Mathf.Max(0, (int)bone - 1)]).transform;
            g.position = rig.World(bone);
            g.localScale = Vector3.one * 0.8f / Mathf.Max(0.01f, g.parent.lossyScale.x);
            return g;
        }
        cuts.Add(new KeyValuePair<B, float>(bone, t));
        if (own == null)
        {
            own = new Mesh[bodies.Count];
            for (int i = 0; i < own.Length; i++) bodies[i].sharedMesh = own[i] = Instantiate(flesh.skins[i].mesh);
        }
        for (int i = 0; i < own.Length; i++) flesh.Strip(i, own[i], cuts);
        marks.Trim(i => flesh.Lost(i, bone, t));
        if (!Bank.Has("kesik")) return null;
        var p = flesh.Cut(bone, t, bodies[0].sharedMaterials);
        var c = Bank.Make("kesik", rig.bones[(int)bone]).transform;
        c.SetPositionAndRotation(Place(p, bone), model.transform.rotation * rig.acc[(int)bone] * Quaternion.Inverse(p.turn) * Quaternion.Euler(0, Random.Range(0, 360), 0));
        c.localScale = Vector3.one * (p.radius * model.transform.lossyScale.x / Mathf.Max(0.0001f, c.parent.lossyScale.x));
        Layers.Set(c.gameObject, Layers.Body);
        return c;
    }

    Vector3 Place(Flesh.Piece p, B bone) => model.transform.TransformPoint(rig.pos[(int)bone] + rig.acc[(int)bone] * (p.cut - rig.Bind(bone)));

    void Chop(B bone, Vector3 dir, int chunks, bool clean = false)
    {
        if (rig.Gone(bone)) return;
        if (!dead) Net.Cut(this, bone, dir, chunks, clean);
        bool head = bone == B.head;
        float t = Point(ref bone);
        if (rig.Gone(bone)) return;
        Vector3 at = rig.World(bone), along = (rig.World(bone + 1) - at).normalized;
        if (flesh != null)
        {
            var p = flesh.Cut(bone, t, bodies[0].sharedMaterials);
            at = Place(p, bone);
            if (!head || clean)
            {
                Vector3 v = agent.enabled ? agent.velocity * 0.5f : Vector3.zero;
                v += head ? Vector3.up * Random.Range(2.4f, 3.8f) + dir * Random.Range(0.8f, 2) : dir * Random.Range(1.6f, 3.6f) + Vector3.up * Random.Range(1.2f, 2.8f);
                Limb.Throw(p, at + along * 0.02f, model.transform.rotation * rig.acc[(int)bone] * Quaternion.Inverse(p.turn), model.transform.lossyScale.x, v, Random.insideUnitSphere * (head ? 9 : 14));
            }
        }
        Remove(bone, t);
        Fx.Burst(at, dir, chunks, head ? 1.3f : 0.95f, head && !clean ? 1 : 0);
        Bleed(bone, at, along, head ? 4.2f : 3.2f, 1);
        Sfx.Play("body_gore", at, 1, 42, head ? 1 : 0.9f, 2);
    }

    void Crawl()
    {
        torso.direction = 2;
        torso.height = 1.3f;
        torso.radius = 0.24f;
        torso.center = new Vector3(0, 0.26f, 0.1f);
        reach = 1.25f;
        damage = Mathf.Min(damage, 4);
        limp = 0;
    }

    void LoseLegs(Vector3 dir)
    {
        kind = Kind.Surungen;
        topSpeed = Random.Range(1, 1.5f);
        stagger = 0.9f;
        knock = dir * 1.6f;
        attack = leap = -1;
        if (helmet != null) Drop(dir);
        Crawl();
        Sfx.Play("body_fall", transform.position, 0.8f, 28, 1, 1);
        Voice("z_pain", 0.9f, 45, 2);
    }

    void Drop(Vector3 dir)
    {
        helm = 0;
        var g = helmet.gameObject;
        helmet = null;
        g.transform.SetParent(null, true);
        g.layer = Layers.Item;
        var c = g.AddComponent<SphereCollider>();
        c.radius = 0.13f;
        var r = g.AddComponent<Rigidbody>();
        r.mass = 1.2f;
        r.AddForce(dir * 2.4f + Vector3.up * 3.2f, ForceMode.VelocityChange);
        r.AddTorque(Random.insideUnitSphere * 9, ForceMode.VelocityChange);
        Destroy(g, 14);
    }

    public void Ignite(float time)
    {
        if (kind != Kind.Kor) burning = Mathf.Max(burning, time);
    }

    public void Hurt(float dmg, Vector3 at, Vector3 dir, Survivor by, bool head, WeaponDef edge = null)
    {
        if (fake) { Vanish(); return; }
        if (puppet && !dead)
        {
            if (by == null || !by.isPlayer) return;
            Net.Hit(this, dmg, at, dir, head, edge);
        }
        if (by != null && !by.isPlayer && !Net.Human(by.id)) dmg *= 0.85f;
        if (dead)
        {
            hitSum += dmg;
            if (hitSum > 170 && corpseT < 0.1f && Basic && !oneArm)
            {
                oneArm = true;
                Chop(Random.value < 0.5f ? B.lowerarm_l : B.lowerarm_r, dir, 3);
                Fx.Burst(at, dir, 3, 1.1f);
                doll.Push(at, dir * 3 + Vector3.up * 2.4f, 0.55f);
            }
            if (corpseT < 0.7f && by != null) { doll.Push(at, dir * Mathf.Min(4, dmg * 0.09f), 0.1f); if (Random.value < 0.6f) Fx.Blood(at, dir, false, dmg * 0.6f); }
            return;
        }
        bool mine = by != null && by.isPlayer, armor = false;
        int skin = -1;
        if (by != null && flesh != null && (at - PlayerView.Cam.transform.position).sqrMagnitude < 700)
        {
            var inv = Quaternion.Inverse(model.transform.rotation);
            Vector3 d = inv * dir;
            if (flesh.Touch(rig, model.transform.InverseTransformPoint(at) - d * 0.35f, d, out var on, out skin)) at = model.transform.TransformPoint(on);
        }
        if (kind == Kind.Zirhli && by != null)
        {
            if (head && helm > 0)
            {
                helm -= dmg * (edge == null ? 1 : 0.6f + edge.armor);
                armor = true;
                dmg *= edge == null ? 0.08f : Mathf.Lerp(0.05f, 0.45f, edge.armor);
                if (helm <= 0) { Drop(dir); Sfx.Play("ricochet", at, 0.9f, 50, 1, 2); }
            }
            else if (!head && transform.InverseTransformPoint(at).y > 0.95f) { armor = edge == null || edge.armor < 0.9f; dmg *= edge == null ? 0.42f : Mathf.Lerp(0.3f, 1, edge.armor); }
        }
        if (!puppet) hp -= dmg;
        Vector3 rel = transform.InverseTransformPoint(at);
        var part = head ? B.head : Struck(at);
        if (edge != null && !head && hp <= 0 && helmet == null && (part == B.spine_03 || part == B.upperarm_l || part == B.upperarm_r) && rel.y > 1.2f && Random.value < edge.sever) part = B.head;
        if (by != null)
        {
            if (prey == null || Random.value < 0.35f) prey = by;
            if (armor)
            {
                Fx.Clang(at, -dir);
                Sfx.Play("hit_metal", at, 0.9f, 45, 1.1f, 2);
            }
            else
            {
                Fx.Blood(at, dir, head, dmg);
                if (skin >= 0) marks.Add(skin, edge != null ? (edge.stab ? 0.075f : 0.17f) : dmg > 40 ? 0.12f : 0.095f, edge == null ? Random.Range(0, 3) : edge.stab ? 2 : 3, edge != null && !edge.stab ? edge.roll + Random.Range(-14f, 14f) : Random.Range(-16f, 16f));
                if (edge != null)
                {
                    Fx.Slash(at, dir, dmg);
                    Sfx.Play(edge.hit, at, 1, 26, 1, 2);
                }
                else Sfx.Play(head ? "body_gore" : "hit_flesh", at, head ? 1 : 0.9f, 45, 1, mine ? 2 : 1);
                if (mine && edge == null && Random.value < 0.4f) Sfx.Play("body_flesh", at, 0.5f, 30, 0.85f, 1);
                if (dmg > 24 && Random.value < 0.4f) Bleed(part, at, -dir + Vector3.up * 0.25f, Random.Range(0.5f, 1.3f), 0.4f);
            }
        }
        float push = Mathf.Clamp(dmg / 34, 0.35f, 2.2f) * (kind == Kind.Kazici ? 0.12f : !Basic ? 0.45f : armor ? 0.5f : 1);
        if (edge != null) push = Mathf.Clamp(push * (edge.stab ? 0.8f : 1.15f + edge.weight * 0.35f), 0.4f, 2.4f);
        nickBone = part;
        nick = Quaternion.Inverse(model.transform.rotation * rig.acc[(int)part]) * (at - rig.World(part));
        if (edge == null && Caliber > 0 && by != null && !puppet) Pierce(at, dir, part, skin >= 0);
        if (puppet)
        {
            Shake(at, dir, push, part, 1);
            stagger = Mathf.Max(stagger, edge != null ? 0.5f : 0.17f);
            if (Leg(part)) { buckle = 1; stride.knee = part == B.thigh_l || part == B.calf_l ? 0 : 1; }
            return;
        }
        if (hp > 0 && by != null) Net.Struck(this, at, dir, dmg, push, part, head, by, edge);
        if (hp <= 0) { Die(dir, at, dmg, part, by, edge); return; }
        Shake(at, dir, push, part, edge != null ? 1.25f : 1);
        Hunt(by, false);
        spot = by != null ? by.Position : spot;
        foreach (var z in All)
            if (z != this && !z.dead && z.mind < Mind.Chase && Vector3.SqrMagnitude(z.transform.position - transform.position) < (edge != null ? 14 : 49)) z.Listen(transform.position, 4, 0.75f, null);
        float heavy = Basic ? armor ? 0.35f : 1 : kind == Kind.Kazici ? 0 : 0.4f;
        hitSum += dmg * heavy;
        if (Basic && kind != Kind.Surungen && Leg(part))
        {
            legHp -= dmg * (edge != null ? 0.8f : 1);
            limp = Mathf.Min(0.75f, limp + 0.3f);
            if (legHp <= 0)
            {
                B shin = part == B.thigh_l || part == B.calf_l ? B.calf_l : B.calf_r;
                Chop(shin, dir, 3);
                LoseLegs(dir);
                return;
            }
        }
        if (Basic && Arm(part) && hitSum > (edge != null ? 42 : 60) && !oneArm && kind != Kind.Zirhli)
        {
            oneArm = true;
            Chop(part == B.upperarm_l || part == B.lowerarm_l ? B.lowerarm_l : B.lowerarm_r, dir, 2);
        }
        if (heavy > 0 && dmg > 8)
        {
            bool legs = Leg(part);
            stagger = Mathf.Max(stagger, legs ? 0.55f : head ? 0.3f : 0.17f);
            if (legs) { buckle = 1; stride.knee = part == B.thigh_l || part == B.calf_l ? 0 : 1; }
            if (hitSum > 62) { stagger = Mathf.Max(stagger, 0.65f * heavy + 0.1f); knock += dir * 1.5f * heavy; attack = -1; }
            if (edge != null)
            {
                stagger = Mathf.Max(stagger, (0.55f + 0.3f * edge.weight) * heavy);
                attack = -1;
                if (dir.y < -0.35f && edge.weight > 0.7f) { buckle = 1; stride.knee = rel.x < 0 ? 0 : 1; }
            }
            knock = Vector3.ClampMagnitude(knock, 4.6f);
        }
        if (Time.time - painT > 0.7f / rage) { painT = Time.time; Voice(Call("z_pain", "zs_attack", "zc_roam", "zk_roar"), 0.8f, 42, 2); }
    }

    void Shake(Vector3 at, Vector3 dir, float push, B part, float carry)
    {
        var inv = Quaternion.Inverse(model.transform.rotation);
        Vector3 f = inv * dir * push, p = model.transform.InverseTransformPoint(at);
        jolt.Hit(rig, p, f, part);
        Vector3 flat = new Vector3(dir.x, 0, dir.z);
        knock = Vector3.ClampMagnitude(knock + flat * ((Leg(part) ? 0.35f : part == B.head ? 0.7f : 1.15f) * push * carry), 4.6f);
        numb = Mathf.Min(1, numb + 0.3f * push);
        for (int i = 0; i < 2; i++)
        {
            bool mine = part == (i == 0 ? B.upperarm_l : B.upperarm_r) || part == (i == 0 ? B.lowerarm_l : B.lowerarm_r);
            Vector3 out3 = model.transform.right * (i == 0 ? -1 : 1);
            jolt.Lash(i, mine ? dir * (4.4f * push) + Vector3.up * push : (dir * -0.5f + out3 * 0.9f + Vector3.up * Random.Range(0.5f, 1.3f)) * push * 1.15f);
        }
        if (Leg(part)) stride.Slip(part == B.thigh_l || part == B.calf_l, flat * (0.07f * push));
    }

    public void Tug(Vector3 v)
    {
        if (dead) { doll.Push(Nick, v * 1.3f, 0.1f); return; }
        if (kind == Kind.Kazici) v *= 0.1f;
        jolt.Hit(rig, model.transform.InverseTransformPoint(Nick), Quaternion.Inverse(model.transform.rotation) * v * 0.55f, nickBone);
        knock += new Vector3(v.x, 0, v.z);
    }

    public Transform NickBone => rig.bones[(int)nickBone] != null ? rig.bones[(int)nickBone] : model.transform;

    public void Nail(float time)
    {
        if (dead || !Basic || kind == Kind.Surungen) return;
        numb = 1;
        if (!Leg(nickBone)) return;
        stagger = Mathf.Max(stagger, time);
        knock = Vector3.zero;
    }

    public void Scorch(float dmg, Vector3 dir, Survivor by)
    {
        if (fake) { Vanish(); return; }
        if (kind == Kind.Kor) return;
        Ignite(4.5f);
        if (dead) return;
        if (puppet) { Net.Scorch(this, dmg, dir); return; }
        if (by != null && !by.isPlayer && !Net.Human(by.id)) dmg *= 0.85f;
        hp -= dmg;
        prey = by != null ? by : prey;
        numb = Mathf.Min(1, numb + 0.12f);
        if (hp <= 0) { Die(dir, AimPoint, 20, B.spine_02, by, null); return; }
        Hunt(by, false);
    }

    void Char(float k)
    {
        scorched = Mathf.Min(1, scorched + k);
        if (tint == null) tint = new MaterialPropertyBlock();
        tint.SetColor("_BaseColor", Color.Lerp(Color.white, new Color(0.13f, 0.115f, 0.105f), scorched));
        foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>()) r.SetPropertyBlock(tint);
    }

    public void Pin(float time)
    {
        if (dead || kind == Kind.Kazici) return;
        stagger = Mathf.Max(stagger, time);
        knock *= 0.35f;
    }

    void Pierce(Vector3 at, Vector3 dir, B part, bool near)
    {
        Vector3 exit = at + dir * (part == B.head ? 0.2f : Arm(part) || Leg(part) ? 0.12f : 0.3f);
        Fx.Through(exit, dir, Caliber);
        Bleed(part, exit, dir + Vector3.up * 0.1f, 2.6f, 0.9f);
        if (flesh == null) return;
        var inv = Quaternion.Inverse(model.transform.rotation);
        for (int i = 0; i < 2; i++)
        {
            Vector3 d = inv * (i == 0 ? dir : -dir);
            Vector3 from = model.transform.InverseTransformPoint(i == 0 ? at - dir * 0.4f : exit + dir * 0.4f);
            if (flesh.Touch(rig, from, d, out _, out int v)) marks.Add(v, i == 0 ? 0.1f : 0.2f, i == 0 ? Random.Range(0, 2) : 3, Random.Range(0, 360));
        }
    }

    void Die(Vector3 dir, Vector3 at, float dmg, B part, Survivor by, WeaponDef edge)
    {
        dead = true;
        Net.Died(this, dir, at, dmg, part, by, edge);
        Vector3 carry = agent.enabled ? agent.velocity : puppet ? netV : Vector3.zero;
        agent.enabled = false;
        headZone.gameObject.SetActive(false);
        bool blast = edge == null && hitSum + dmg > 150;
        Sfx.Stop(voiceId, 25);
        Sfx.End(sizzle);
        doll = new Ragdoll(rig, model.transform, Vector3.ClampMagnitude(carry, 5) * 0.8f);
        if (Basic && Random.value < 0.45f) twitch = Random.Range(0.9f, 2.6f);
        float hitK = Mathf.Clamp(dmg / (edge != null ? 60 : 30), 0.8f, 5);
        doll.Push(at, (dir + Vector3.up * 0.12f) * (1.5f + hitK * 1.15f), Mathf.Clamp(hitK * 0.07f, 0.05f, 0.32f));
        if (blast) doll.Push(at, Vector3.up * 2.6f, 0.6f);
        if (Basic || kind == Kind.Ciglik || kind == Kind.Kanca || kind == Kind.Katran)
        {
            if (part == B.head && helmet == null && (edge != null ? Random.value < edge.sever * 1.4f : Caliber > 0 || dmg > 60 || Random.value < 0.6f)) Chop(B.head, dir, edge != null ? 1 : 5, edge != null);
            else if (Caliber > 0 && edge == null && part != B.head && !Leg(part) && Random.value < 0.75f)
            {
                bool left = transform.InverseTransformPoint(at).x < 0;
                Chop(left ? B.upperarm_l : B.upperarm_r, (dir + (left ? -transform.right : transform.right) * 0.4f).normalized, 4);
                if (Caliber > 1.2f && Random.value < 0.6f) Chop(left ? B.lowerarm_r : B.lowerarm_l, dir, 2);
                Fx.Burst(rig.World(B.spine_02), dir, 4, 0.8f, 2);
            }
            else if (Arm(part) && dmg > 30) Chop(part == B.upperarm_l || part == B.lowerarm_l ? B.lowerarm_l : B.lowerarm_r, dir, 2);
            else if (Leg(part) && dmg > 40) Chop(part == B.thigh_l || part == B.calf_l ? B.calf_l : B.calf_r, dir, 2);
        }
        if (blast && Basic)
        {
            Fx.Burst(rig.World(B.spine_02), dir + Vector3.up * 0.4f, 6, 1.6f, 2);
            for (int i = Random.Range(1, 4); i > 0; i--) Chop(Random.value < 0.5f ? Random.value < 0.5f ? B.lowerarm_l : B.lowerarm_r : Random.value < 0.5f ? B.calf_l : B.calf_r, (dir + Random.insideUnitSphere * 0.7f).normalized, 1);
        }
        if (part != B.head) Bleed(part, at, -dir * 0.6f + Vector3.up * 0.5f, Random.Range(1.6f, 2.8f), 0.75f);
        if (part != B.head || !rig.Gone(B.head)) Voice(Call("z_die", "zs_die", "z_die", "zk_roar"), 0.85f, 45, 2);
        if (helmet != null) Drop(dir);
        if (by != null) Game.Kills[by.id]++;
        if (kind == Kind.Ciger)
        {
            DustCloud.Make(AimPoint, 4.5f, 6);
            Fx.Burst(at, Vector3.up, 7, 1.8f);
            Sfx.Play("zc_burst", at, 1, 60, 1, 2);
            Sfx.Play("body_gore", at, 0.9f, 45, 0.8f, 2);
        }
        if (kind == Kind.Kor) Combust(by);
        if (kind == Kind.Grizu) Blow(dir, by);
        if (kind == Kind.Katran) { Fx.Tar(at, Vector3.up * 1.6f, 34, 0.03f, 0.14f); Fx.TarPool(transform.position, 1.5f); }
        if (held != null) Destroy(held.gameObject);
        if (kind == Kind.Kazici)
        {
            Fx.Embers(AimPoint, 60);
            Sfx.Music(null);
            Bark.Any("kill", 1, 1.6f);
        }
        if (Basic) foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Blow(Vector3 dir, Survivor by)
    {
        Vector3 c = transform.position + Vector3.up;
        fire.enabled = false;
        foreach (var b in new[] { B.head, B.lowerarm_l, B.lowerarm_r, B.calf_l, B.calf_r }) if (Random.value < 0.85f) Chop(b, (dir + Random.insideUnitSphere).normalized, 2, b == B.head && Random.value < 0.5f);
        Fx.Burst(c, Vector3.up, 9, 2.4f, 2);
        Fx.Burst(c, dir, 5, 2, 2);
        Sfx.Play("zc_burst", c, 1, 70, 0.85f, 3);
        Blast.Make(transform.position + Vector3.up * 0.4f, 5, 230, by);
        doll.Push(c, Vector3.up * 5, 0.8f);
    }

    void Combust(Survivor by)
    {
        Vector3 c = transform.position + Vector3.up;
        Fx.Flame(c, 26, 3.2f);
        Fx.Embers(c, 26);
        Sfx.Play("blast_room", c, 0.55f, 90, 1.35f, 2);
        if (fire != null) fire.enabled = false;
        Director.Quake(c, 0.35f);
        for (int i = Net.Guest ? -1 : All.Count - 1; i >= 0; i--)
        {
            var z = All[i];
            float d = Vector3.Distance(z.transform.position, transform.position);
            if (z == this || z.dead || d > 4) continue;
            z.Ignite(4);
            z.Hurt(55 * (1 - d / 6), z.AimPoint, (z.transform.position - transform.position).normalized, null, false);
        }
        foreach (var s in Survivor.All)
        {
            float d = Vector3.Distance(s.Position, transform.position);
            if (s.Alive && !s.remote && d < 2.8f) s.Hurt(9 * (1 - d / 4), transform.position);
        }
    }

    void Drip(float dt)
    {
        for (int i = wounds.Count - 1; i >= 0; i--)
        {
            var w = wounds[i];
            w.life -= dt;
            if (w.life <= 0) { wounds.RemoveAt(i); continue; }
            float k = w.life / w.full, beat = Mathf.Max(0, Mathf.Sin((w.full - w.life) * 13));
            var q = model.transform.rotation * rig.acc[(int)w.bone];
            Fx.Jet(rig.World(w.bone) + q * w.at, q * w.dir, w.power * k * (0.25f + 0.75f * beat), dt);
        }
    }

    void Burn(float dt)
    {
        if (kind == Kind.Kor && !dead)
        {
            fire.intensity = 2.2f + Mathf.PerlinNoise(Time.time * 9, seed) * 2.6f;
            if ((PlayerView.Cam.transform.position - transform.position).sqrMagnitude < 900 && Random.value < dt * 22) Fx.Flame(rig.World(Random.value < 0.5f ? B.spine_03 : Random.value < 0.5f ? B.head : B.upperarm_l), 1, 0.9f);
            bool near = (PlayerView.Cam.transform.position - transform.position).sqrMagnitude < 250;
            if (near && sizzle == null) sizzle = Sfx.Loop("loop_fuse", transform.position, 0.4f, 13, Bus.Voice, transform);
            else if (!near && sizzle != null) { Sfx.End(sizzle); sizzle = null; }
        }
        if (kind == Kind.Grizu && !dead)
        {
            float swell = casting > 0 ? 1 - casting / 1.05f : 0;
            fire.intensity = 0.6f + Mathf.Sin(Time.time * 4 + seed) * 0.25f + swell * (1.8f + 1.5f * Mathf.Sin(Time.time * 42));
            rig.puff = 1 + swell * 0.28f + Mathf.Sin(Time.time * 3.1f) * 0.02f;
        }
        if (burning <= 0) return;
        burning -= dt;
        if (Random.value < dt * 26) Fx.Flame(rig.World(B.spine_02), 1, 1.1f);
        if ((burnTick -= dt) > 0) return;
        burnTick = 0.4f;
        if (scorched < 1 && kind != Kind.Kor) Char(0.11f);
        if (dead) return;
        for (int i = 0; i < 2; i++) jolt.Lash(i, (Random.insideUnitSphere + Vector3.up * 0.7f) * 3.2f);
        if (puppet) return;
        Hurt(11, AimPoint, Vector3.up * 0.1f, null, false);
    }

    void Corpse(float dt)
    {
        corpseT += dt;
        deadTime += dt;
        if (deadTime < 5) Drip(dt);
        if (twitch > 0 && corpseT > 0.8f)
        {
            twitch -= dt;
            if (Random.value < dt * 5) doll.Push(doll.p[Random.Range(Ragdoll.ElbL, Ragdoll.N)], new Vector3(Random.Range(-1f, 1f), Random.Range(0.5f, 1.6f), Random.Range(-1f, 1f)) * twitch, 0.01f);
        }
        if (burning > 0) Burn(dt);
        if (!doll.asleep)
        {
            doll.Tick(dt);
            doll.Apply(rig, model.transform);
            if (torso.enabled) { if (corpseT > 0.7f) torso.enabled = false; else torso.center = transform.InverseTransformPoint((doll.p[Ragdoll.Chest] + doll.p[Ragdoll.Pelvis]) * 0.5f); }
            if (doll.slam > 1.2f)
            {
                if (Time.time - thud > 0.28f && falls < 3)
                {
                    thud = Time.time;
                    falls++;
                    float v = Mathf.InverseLerp(1, 6, doll.slam);
                    Sfx.Play("body_fall", doll.slamAt, 0.45f + 0.55f * v, 30, 1, 1);
                    if (kind == Kind.Kazici) Director.Quake(doll.slamAt, 0.6f);
                    if (falls == 1) Sfx.Play(Surface.Step(Surface.Under(doll.slamAt)), doll.slamAt, 0.5f, 24, 0.8f, 0);
                }
                doll.slam = 0;
            }
        }
        if (!pooled && deadTime > 1.1f && kind != Kind.Kor)
        {
            pooled = true;
            Fx.Pool(doll.p[rig.Gone(B.head) ? Ragdoll.Chest : Ragdoll.Pelvis], (Random.Range(1.1f, 1.8f) + cuts.Count * 0.3f) * (kind == Kind.Kazici ? 1.8f : 1));
        }
        if (deadTime > 16) { transform.position += Vector3.down * dt * 0.3f; if (deadTime > 18) Destroy(gameObject); }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (Game.State != GameState.Playing || dt <= 0) return;
        if (fake && (dead || (life += dt) > 14)) { Vanish(); return; }
        if (dead) { Corpse(dt); return; }
        Drip(dt);
        Burn(dt);
        if (dead) return;
        if (puppet) Shadow(dt);
        else Think(dt);
        if (fake && dead) return;
        Pose(dt);
        Feet();
        headZone.position = HeadPoint;
        if (held != null)
        {
            if (held.gameObject.activeSelf != (hook == null)) held.gameObject.SetActive(hook == null);
            held.SetPositionAndRotation(Grip, model.transform.rotation * rig.acc[(int)B.hand_r] * Quaternion.Euler(60, 0, 0));
        }
        if (helmet != null) helmet.SetPositionAndRotation(rig.World(B.head) + model.transform.rotation * rig.acc[(int)B.head] * new Vector3(0, 0.085f, 0.012f) * rig.scale, model.transform.rotation * rig.acc[(int)B.head]);
    }

    void Feet()
    {
        if (fake) return;
        bool crawl = kind == Kind.Surungen;
        float half = crawl ? Mathf.Floor(rig.phase * 2) : stride.landed;
        if (crawl ? half == lastPhase : half < 0) return;
        lastPhase = half;
        float speed = charge > 0 ? 9 : crawl ? agent.velocity.magnitude : Mathf.Max(0.5f, stride.speed);
        if (speed < 0.35f || leap >= 0) return;
        if (kind == Kind.Surungen) { Sfx.Play(Random.value < 0.5f ? "step_cloth" : "slide", transform.position, 0.45f, 13, 0.9f, 0); return; }
        Vector3 at = rig.World(half > 0 ? B.foot_r : B.foot_l);
        if (Vector3.SqrMagnitude(at - PlayerView.Cam.transform.position) > (kind == Kind.Kazici ? 1200 : 190)) return;
        Steps.Foot(at, speed, false, false, kind == Kind.Kazici ? 2 : kind == Kind.Ciger ? 1.35f : 1);
        if (stride.limp > 0.35f && half == stride.weak && speed < 3) Sfx.Play("slide", at, 0.22f, 11, 0.9f, 0);
        if (kind == Kind.Kazici) { Sfx.Play("land", at, 0.9f, 60, 0.62f, 1); Director.Quake(at, 0.16f); }
    }

    void Speak(float dt)
    {
        voice -= dt;
        shout -= dt;
        if (voice > 0 || casting > 0 || attack >= 0) return;
        float near = Vector3.Distance(transform.position, PlayerView.Cam.transform.position);
        if (near > 70) { voice = 2; return; }
        if (talker && near < 16 && Time.time > WordsTime + 7 && !Talk.Busy) { Mutter(); return; }
        switch (mind)
        {
            case Mind.Chase:
                Voice(near < 9 && Basic && Random.value < 0.3f ? "z_alert" : Call("z_chase", "zs_chase", "zc_wheeze", "zk_roar"), 0.8f, kind == Kind.Kazici ? 90 : 48, 1);
                break;
            case Mind.Search:
            case Mind.Investigate:
                Voice(Call("z_search", "zs_chase", "zc_roam", "zk_roar"), 0.7f, 38, 1);
                voice = Random.Range(3f, 6f);
                break;
            default:
                if (near < 8 && Basic && Random.value < 0.6f) { Voice("z_breath", 0.7f, 12, 0); voice = Random.Range(1.6f, 3f); }
                else { Voice(Call("z_roam", "breath_hurt_out", "zc_roam", "zk_roar"), 0.6f, Basic ? 34 : 48, 0); voice = Random.Range(5f, 14f); }
                break;
        }
    }

    void Mutter()
    {
        if (lines == null) lines = Lang.Rows("zombi", 2);
        if (lines.Count == 0) { talker = false; return; }
        int i = Random.Range(0, lines.Count);
        if (i == lastLine) i = (i + 1) % lines.Count;
        lastLine = i;
        string set = Lang.Code + "_zsoz_" + (char)('a' + i);
        Sfx.Stop(voiceId, 9);
        voiceId = Sfx.Speak(set, transform, HeadPoint, 1, 38, Random.Range(0.94f, 1.03f), 3);
        Speaker = this;
        Words = lines[i][Lang.En ? 1 : 0];
        WordsTime = Time.time + 3.4f;
        voice = Random.Range(7f, 14f);
    }

    void Think(float dt)
    {
        mindTime += dt;
        Speak(dt);
        numb = Mathf.MoveTowards(numb, 0, dt * 1.5f);
        hitSum = Mathf.MoveTowards(hitSum, 0, dt * 60);
        think -= dt;
        bool tick = think <= 0;
        if (tick) { think = Random.Range(0.16f, 0.28f); Sense(0.22f); }
        stagger -= dt;
        attackCd -= dt;
        react -= dt;
        if (!agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out var h, 4, NavMesh.AllAreas)) agent.Warp(h.position);
            return;
        }
        if (knock.sqrMagnitude > 0.01f)
        {
            agent.Move(knock * dt);
            knock *= Mathf.Exp(-5.2f * dt);
        }
        if (stagger > 0) { agent.isStopped = true; return; }
        if (mind != Mind.Idle || hitSum > 0) { if (actB > 0) actB = Mathf.MoveTowards(actB, 0, dt * (act == 3 ? 3 : hitSum > 0 ? 2.4f : 1.25f)); else act = 0; }
        buckle = Mathf.MoveTowards(buckle, 0, dt * 1.3f);
        if (actB > 0.2f && act != 3) { agent.isStopped = true; if (mind != Mind.Idle) Face(spot - transform.position, dt, 2); return; }
        if (react > 0) { agent.isStopped = true; Face(spot - transform.position, dt, 5); return; }
        if (mind != Mind.Chase) { Roam(dt, tick); return; }
        if (!Basic && Special(dt)) return;

        var lure = Dynamite.Lure(transform.position);
        if (lure != null && kind != Kind.Kazici)
        {
            agent.isStopped = false;
            agent.speed = topSpeed * 1.1f;
            if (tick) agent.SetDestination(lure.Value);
            Face(agent.velocity, dt, 9);
            return;
        }
        if (prey == null || !prey.Alive) { agent.isStopped = true; return; }
        if (leap >= 0) { Leap(dt); return; }
        leapCd -= dt;
        Vector3 to = prey.Position - transform.position;
        float up = Mathf.Abs(to.y);
        to.y = 0;
        float d = to.magnitude;
        if (attack >= 0) { Strike(dt, to, d, up); return; }
        if (kind == Kind.Kosucu && leapCd <= 0 && attack < 0 && d > 3.2f && d < 7 && up < 1.2f && seen < 0.4f && Layers.Clear(transform.position + Vector3.up * 0.7f, prey.Chest))
        {
            leap = 0;
            hit = false;
            leapCd = Random.Range(4f, 7f);
            leapDir = to.normalized * Mathf.Min(d + 0.6f, 6.5f);
            Voice("z_attack", 1, 50, 2);
            return;
        }
        if (d < reach && up < 1.8f && seen < 1)
        {
            Face(to, dt, 10);
            agent.isStopped = true;
            if (attackCd <= 0)
            {
                attack = 0;
                hit = false;
                both = Basic && !oneArm && Random.value < 0.25f;
                attackLen = kind == Kind.Kazici ? 1.35f : Random.Range(0.88f, 1.15f) / Mathf.Lerp(0.9f, 1.1f, rage - 0.5f);
                leftHand = rig.Gone(B.lowerarm_l) ? false : rig.Gone(B.lowerarm_r) || !leftHand;
                Voice(Call("z_attack", "zs_attack", "zc_wheeze", "zk_roar"), 0.9f, 40, 2);
            }
            return;
        }
        if (seen > 1.6f && (Flat(spot - transform.position) < 1.6f || mindTime > 3 && seen > 14)) { Lose(); return; }
        agent.isStopped = false;
        float pace = Mathf.PerlinNoise(Time.time * 0.45f, seed) * 0.28f + 0.86f;
        agent.speed = topSpeed * pace * Mathf.Clamp(rage, 0.88f, 1.12f) * (1 - limp * 0.6f) * (hp < maxHp * 0.5f && Basic ? 0.85f : 1) * (1 - 0.7f * numb);
        if (tick)
        {
            Vector3 goal = seen < 0.6f ? prey.Position : spot;
            float weave = Basic && d > 4 ? (Mathf.PerlinNoise(seed, Time.time * 0.35f) - 0.5f) * Mathf.Min(6, d * 0.4f) : 0;
            agent.SetDestination(goal + Vector3.Cross(Vector3.up, to.normalized) * weave);
        }
        Face(d < 3 && seen < 1 ? to : agent.velocity, dt, 9);
    }

    void Leap(float dt)
    {
        leap += dt;
        agent.isStopped = true;
        Face(leapDir, dt, 14);
        float k = Mathf.Clamp01((leap - 0.24f) / 0.5f);
        if (k > 0 && k < 1)
        {
            agent.Move(leapDir * (dt / 0.5f));
            if (!hit && Vector3.Distance(transform.position, prey.Position) < 1.25f)
            {
                hit = true;
                prey.Hurt(9, transform.position);
                prey.Knock(leapDir.normalized * 5 + Vector3.up * 1.5f);
                Sfx.Play("body_flesh", prey.Chest, 1, 30, 0.9f, 2);
                Sfx.Play("shove", prey.Chest, 0.7f, 30, 1, 2);
            }
        }
        model.transform.localPosition = Vector3.up * (4 * k * (1 - k) * 0.75f);
        if (leap < 0.95f) return;
        leap = -1;
        model.transform.localPosition = Vector3.zero;
        attackCd = hit ? 0.25f : 0.7f;
        if (!hit) { Sfx.Play("land", transform.position, 0.8f, 26, 1, 1); stagger = 0.3f; }
    }

    void Drag(float dt)
    {
        float s = rig.scale, t = Time.time + seed, speed = agent.enabled ? agent.velocity.magnitude : 0;
        jolt.Tick(dt);
        rig.phase = Mathf.Repeat(rig.phase + dt * (0.12f + speed * 0.62f), 1);
        float ph = rig.phase * Mathf.PI * 2, roll = Mathf.Sin(ph) * 11, att = attack >= 0 ? Mathf.Sin(Mathf.Clamp01(attack) * Mathf.PI) : 0;
        prone = Mathf.MoveTowards(prone, 1, dt * 2.8f);
        float fall = prone * prone * (3 - 2 * prone);
        rig.Begin(new Vector3(0, 0.17f * s - rig.hip, -0.35f * s) * fall, Quaternion.Euler((80 - att * 12) * fall, roll * 0.6f, roll));
        rig.Turn(B.spine_01, jolt.Of(B.spine_01) * Quaternion.Euler(-9 - att * 12, 0, -roll * 0.6f));
        rig.Turn(B.spine_02, jolt.Of(B.spine_02) * Quaternion.Euler(-9 - att * 10, 0, -roll * 0.8f));
        rig.Turn(B.spine_03, Quaternion.Euler(-9 - att * 8, 0, -roll * 0.6f));
        rig.Turn(B.neck_01, jolt.Of(B.neck_01) * Quaternion.Euler(-26, Mathf.Sin(t * 0.8f) * 9, 0));
        rig.Turn(B.head, jolt.Of(B.head) * Quaternion.Euler(-26, Mathf.Sin(t * 1.1f) * 8, Mathf.Sin(seed) * 12));
        rig.Spine();
        for (int i = 0; i < 2; i++)
        {
            bool left = i == 0;
            float x = left ? -1 : 1, q = Mathf.Repeat(rig.phase + (left ? 0 : 0.5f), 1);
            Vector3 sh = rig.pos[(int)(left ? B.upperarm_l : B.upperarm_r)];
            float z = q < 0.5f ? Mathf.Lerp(0.52f, -0.02f, q * 2) : Mathf.Lerp(-0.02f, 0.52f, (q - 0.5f) * 2), lift = q < 0.5f ? 0 : Mathf.Sin((q - 0.5f) * 2 * Mathf.PI) * 0.16f;
            Vector3 hand = new Vector3(sh.x + x * 0.1f * s, (0.05f + lift) * s, sh.z + z * s);
            if (attack >= 0 && (both || left == leftHand)) hand = Vector3.Lerp(hand, sh + new Vector3(x * -0.05f, attack < 0.4f ? 0.36f : 0.02f, attack < 0.4f ? 0.12f : 0.56f) * s, Mathf.Clamp01(att * 1.6f));
            rig.Limb(left ? B.upperarm_l : B.upperarm_r, left ? B.lowerarm_l : B.lowerarm_r, left ? B.hand_l : B.hand_r, hand, new Vector3(x, 0.7f, -0.3f));
            var fore = (rig.pos[(int)(left ? B.hand_l : B.hand_r)] - rig.pos[(int)(left ? B.lowerarm_l : B.lowerarm_r)]).normalized;
            rig.Hand(left, fore + Vector3.down * 0.1f, new Vector3(-x, 0.2f, 0.3f));
            Vector3 h = rig.pos[(int)(left ? B.thigh_l : B.thigh_r)];
            rig.Limb(left ? B.thigh_l : B.thigh_r, left ? B.calf_l : B.calf_r, left ? B.foot_l : B.foot_r, new Vector3(h.x + x * 0.08f * s + Mathf.Sin(ph + i * 2) * 0.05f, 0.08f * s, h.z - 0.84f * s), new Vector3(x, 0.15f, 0));
            rig.Follow(left ? B.calf_l : B.calf_r, left ? B.foot_l : B.foot_r, Quaternion.Euler(35, 0, 0));
            rig.Follow(left ? B.foot_l : B.foot_r, left ? B.ball_l : B.ball_r, Quaternion.identity);
        }
        rig.Apply();
    }

    void Strike(float dt, Vector3 to, float d, float up)
    {
        Face(to, dt, attack < 0.42f ? 8 : 2);
        attack += dt / attackLen;
        if (attack > 0.3f && attack < 0.5f && d > reach * 0.62f && kind != Kind.Kazici) { agent.isStopped = true; agent.Move(transform.forward * 2.4f * dt); }
        else agent.isStopped = d < reach * 0.9f;
        if (!hit && attack > 0.45f)
        {
            if (fake) { Vanish(); return; }
            hit = true;
            bool facing = Vector3.Angle(transform.forward, to) < 60;
            if (facing && d < reach + 0.3f && up < 1.8f && Layers.Clear(transform.position + Vector3.up, prey.Chest))
            {
                prey.Hurt(damage * (both ? 1.4f : 1) * (prey.life == Life.Down ? 0.6f : 1), transform.position);
                Sfx.Play("body_flesh", prey.Chest, 0.8f, 26, 1, 2);
                if (kind == Kind.Kazici) { prey.Knock(to.normalized * 11 + Vector3.up * 4.5f); Sfx.Play("shove", prey.Chest, 1, 40, 0.8f, 2); }
                attackCd = kind == Kind.Kazici ? 0.7f : Random.Range(0.35f, 0.7f) / rage;
            }
            else
            {
                Sfx.Play("swing", HeadPoint, 0.8f, 22, kind == Kind.Kazici ? 0.7f : 0.92f, 1);
                attackCd = kind == Kind.Kazici ? 1 : Random.Range(0.8f, 1.3f) / rage;
                if (Basic && Random.value < 0.4f) stagger = 0.22f;
            }
        }
        if (attack >= 1) attack = -1;
    }

    void Lose()
    {
        Go(Mind.Search);
        searchLeft = Random.Range(7f, 13f) * rage;
        notice = 0.6f;
        Voice(Call("z_search", "zs_chase", "zc_roam", "zk_roar"), 0.8f, 40, 2);
    }

    void Roam(float dt, bool tick)
    {
        agent.speed = mind == Mind.Investigate ? Mathf.Min(topSpeed, 1.7f + 0.6f * rage) * (1 - limp * 0.6f) : mind == Mind.Search ? Mathf.Min(topSpeed, 2) : 0.55f + rage * 0.25f;
        if (mind == Mind.Alert)
        {
            agent.isStopped = true;
            Face(spot - transform.position, dt, 3);
            if (mindTime > 3.5f * rage) Go(Mind.Idle);
            return;
        }
        if (mind == Mind.Investigate)
        {
            agent.isStopped = false;
            if (tick) agent.SetDestination(spot);
            Face(agent.velocity, dt, 6);
            if (Flat(spot - transform.position) < 1.8f || mindTime > 22) Lose();
            return;
        }
        if (mind == Mind.Search)
        {
            searchLeft -= dt;
            if (searchLeft <= 0) { if (hunter) { Hunt(null, false); return; } Go(Mind.Idle); notice = 0; return; }
        }
        if (act != 0) { agent.isStopped = true; return; }
        wanderT -= dt;
        if (wanderT < 0)
        {
            bool search = mind == Mind.Search;
            wanderT = search ? Random.Range(1.2f, 2.8f) : Random.Range(4f, 11f);
            if (Random.value < (search ? 0.75f : 0.45f))
            {
                float r = search ? 7 : 5;
                Vector3 from = search ? spot : transform.position;
                agent.isStopped = false;
                agent.SetDestination(from + new Vector3(Random.Range(-r, r), 0, Random.Range(-r, r)));
            }
            else agent.isStopped = true;
        }
        Face(agent.velocity, dt, mind == Mind.Search ? 5 : 2);
    }

    static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

    bool Special(float dt)
    {
        special -= dt;
        if (prey == null || !prey.Alive || seen > 2 && casting <= 0 && charge <= 0 && hook == null) return false;
        Vector3 to = prey.Position - transform.position;
        float d = to.magnitude;
        if (kind == Kind.Ciglik)
        {
            if (casting > 0)
            {
                agent.isStopped = true;
                Face(to, dt, 6);
                casting -= dt;
                if (casting <= 0) { Director.Horde(14); special = 26; }
                return true;
            }
            if (special <= 0 && d < 30 && Layers.Clear(HeadPoint, prey.Eye))
            {
                casting = 2.4f;
                Voice("zs_scream", 1, 150, 3);
                Senses.Noise(transform.position, 45, prey);
                return true;
            }
            if (special > 8)
            {
                agent.isStopped = false;
                agent.speed = topSpeed;
                if (think > 0.18f) agent.SetDestination(transform.position - to.normalized * 9);
                Face(agent.velocity, dt, 7);
                return true;
            }
        }
        if (kind == Kind.Ciger)
        {
            if (casting > 0)
            {
                agent.isStopped = true;
                Face(to, dt, 3);
                casting -= dt;
                if (casting < 1.1f && !hit) { hit = true; DustCloud.Make(HeadPoint + transform.forward * Mathf.Min(3.5f, d), 3.2f, 7); }
                return true;
            }
            if (special <= 0 && d < 8.5f && Layers.Clear(HeadPoint, prey.Eye)) { casting = 1.7f; hit = false; special = 9; Voice("zc_wheeze", 1, 55, 2); return true; }
        }
        if (kind == Kind.Kanca)
        {
            if (hook != null)
            {
                agent.isStopped = true;
                var who = hook.Prey != null ? hook.Prey : prey;
                Vector3 at = who.Position - transform.position;
                Face(at, dt, 7);
                if (hook.Prey == null || at.magnitude > 1.7f) return true;
                prey = who;
                casting -= dt;
                if (casting > 0) return true;
                casting = 0.85f;
                attack = 0;
                attackLen = 0.8f;
                hit = true;
                who.Hurt(9, transform.position);
                Sfx.Play("body_flesh", who.Chest, 1, 30, 0.85f, 2);
                Fx.Blood(who.Chest, at.normalized, false, 40);
                return true;
            }
            if (casting > 0)
            {
                agent.isStopped = true;
                Face(to, dt, 8);
                casting -= dt;
                if (casting > 0) return true;
                casting = 0;
                special = Random.Range(7f, 10f);
                Vector3 lead = prey.Chest + prey.Moving * (d / 21) * 0.7f - Grip;
                hook = Hook.Throw(this, Grip, lead.normalized);
                return true;
            }
            if (special <= 0 && attack < 0 && d > 3.5f && d < 15 && prey.holder == null && prey.life == Life.Up && Layers.Clear(HeadPoint, prey.Chest)) { casting = 1.05f; Voice("zn_roam", 1, 60, 3); return true; }
        }
        if (kind == Kind.Katran)
        {
            if (casting > 0)
            {
                agent.isStopped = true;
                Face(to, dt, 8);
                casting -= dt;
                if (casting < 0.35f && !hit) { hit = true; Spit.Launch(this, HeadPoint + transform.forward * 0.2f, prey.Eye + prey.Moving * (d / 13) * 0.6f); }
                return true;
            }
            if (special <= 0 && attack < 0 && d < 12 && Layers.Clear(HeadPoint, prey.Eye)) { casting = 0.95f; hit = false; special = Random.Range(8f, 11f); Voice("zt_spit", 1, 55, 3); return true; }
            if (special > 6.2f && d < 9)
            {
                agent.isStopped = false;
                agent.speed = topSpeed;
                if (think > 0.18f) agent.SetDestination(transform.position - to.normalized * 7);
                Face(agent.velocity, dt, 7);
                return true;
            }
        }
        if (kind == Kind.Grizu)
        {
            if (casting > 0)
            {
                agent.isStopped = d < 1.4f;
                agent.speed = 1.6f;
                if (think > 0.18f) agent.SetDestination(prey.Position);
                Face(to, dt, 6);
                casting -= dt;
                if (casting <= 0) { hp = 0; Die(to.normalized, transform.position + Vector3.up, 60, B.spine_02, null, null); }
                return true;
            }
            if (d < 2.6f && Mathf.Abs(to.y) < 1.8f) { casting = 1.05f; Voice("zg_swell", 1, 60, 3); return true; }
        }
        if (kind == Kind.Kazici)
        {
            if (charge > 0)
            {
                charge -= dt;
                Face(chargeDir, dt, 12);
                agent.isStopped = true;
                Vector3 before = transform.position;
                agent.Move(chargeDir * 9.2f * dt);
                Director.Quake(transform.position, 0.35f);
                if (d < 2.1f) { prey.Hurt(24, transform.position); prey.Knock(chargeDir * 15 + Vector3.up * 5.5f); charge = 0; Sfx.Play("shove", prey.Chest, 1, 50, 0.75f, 3); Sfx.Play("body_flesh", prey.Chest, 1, 40, 0.8f, 2); }
                if (Vector3.Distance(before, transform.position) < 3f * dt) charge = 0;
                if (charge <= 0) { special = Random.Range(6f, 9f); attackCd = 1; }
                return true;
            }
            if (casting > 0)
            {
                casting -= dt;
                agent.isStopped = true;
                Face(to, dt, 6);
                if (casting <= 0) { charge = 1.7f; to.y = 0; chargeDir = to.normalized; }
                return true;
            }
            if (special <= 0 && attack < 0 && d > 6 && d < 18 && Layers.Clear(transform.position + Vector3.up, prey.Chest)) { casting = 0.9f; Voice("zk_roar", 1, 120, 3); return true; }
        }
        return false;
    }

    void Sense(float dt)
    {
        seen += dt;
        if (fake)
        {
            prey = Game.Player;
            spot = prey.Position;
            seen = 0;
            if (prey.life != Life.Up) Vanish();
            return;
        }
        Survivor best = null, close = null;
        float bs = 0, cd = 999;
        foreach (var s in Survivor.All)
        {
            if (!s.Alive) continue;
            Vector3 to = s.Position - transform.position;
            float d = to.magnitude;
            if (d < cd) { cd = d; close = s; }
            float reachEye = mind == Mind.Chase ? 42 : Senses.Sight(s.lightOn, s.crouching, s.speed) * (mind == Mind.Idle ? 1 : 1.3f);
            float cone = mind == Mind.Chase ? 115 : mind == Mind.Idle ? 65 : 85;
            bool touch = d < (s.crouching && s.speed < 2.2f ? 1.1f : 2.1f);
            if (!touch && (d > reachEye || Vector3.Angle(transform.forward, to) > cone)) continue;
            if (!Layers.Clear(HeadPoint, s.Eye) && !Layers.Clear(HeadPoint, s.Chest)) continue;
            float score = 1 / (1 + d + (s.life == Life.Down ? 5 : 0) - (s == prey ? 3 : 0));
            if (score < 0) score = 1;
            if (touch) score += 1;
            if (score > bs) { bs = score; best = s; }
        }
        seeing = best != null;
        if (mind == Mind.Chase)
        {
            if (best != null) { prey = best; spot = best.Position; seen = 0; }
            else if (hunter && close != null && (scent -= dt) <= 0)
            {
                scent = Random.Range(1.6f, 3.2f);
                if (prey == null || !prey.Alive || Random.value < 0.4f) prey = close;
                Vector2 o = Random.insideUnitCircle * Mathf.Min(8, cd * 0.18f);
                spot = prey.Position + new Vector3(o.x, 0, o.y);
                seen = Mathf.Min(seen, 1.7f);
            }
            if (prey == null || !prey.Alive) prey = close;
            return;
        }
        if (best == null) { notice = Mathf.MoveTowards(notice, 0, dt * 0.09f); return; }
        float dist = Vector3.Distance(best.Position, transform.position), full = Senses.Sight(best.lightOn, best.crouching, best.speed) * (mind == Mind.Idle ? 1 : 1.3f);
        notice += dt * Mathf.Lerp(4.5f, 0.55f, Mathf.Clamp01(dist / full)) * rage;
        if (notice > 0.45f && mind == Mind.Idle) { spot = best.Position; Go(Mind.Alert); }
        if (notice < 1) return;
        notice = 0;
        Hunt(best, true);
        foreach (var z in All)
            if (z != this && !z.dead && z.mind < Mind.Chase && Vector3.Distance(z.transform.position, transform.position) < 13) z.Listen(best.Position, 6, 0.8f, null);
    }

    void Face(Vector3 v, float dt, float rate)
    {
        v.y = 0;
        if (v.sqrMagnitude < 0.05f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(v), 1 - Mathf.Exp(-rate * dt));
    }

    void Pose(float dt)
    {
        float s = rig.scale, t = Time.time + seed;
        if (kind == Kind.Surungen) { Drag(dt); return; }
        stride.limp = Mathf.Max(limp, Basic && kind != Kind.Kosucu ? seed % 3 < 1 ? 0.55f : 0.12f : 0);
        stride.pace = gait;
        bool near = PlayerView.Cam != null && (transform.position - PlayerView.Cam.transform.position).sqrMagnitude < 500, aloft = leap > 0.24f && leap < 0.74f;
        curl = kind != Kind.Ciglik ? 0 : seated ? Mathf.MoveTowards(curl, awake ? 0 : 1, dt * 3) : awake ? 0 : 1;
        seated = true;
        stride.Tick(dt, near, aloft);
        jolt.Tick(dt);
        float speed = stride.speed, walk = Mathf.Clamp01(speed), run = Mathf.Clamp01((speed - 1.2f) / 3), idle = 1 - walk;
        float hurt = Mathf.Clamp01(stagger * 2.2f), wary = mind == Mind.Alert || react > 0 ? 1 : 0, scan = mind == Mind.Search || mind == Mind.Investigate ? Mathf.Sin(t * 1.7f) * 34 : 0;
        float hunch = kind == Kind.Kazici ? 20 : kind == Kind.Ciglik ? Mathf.Lerp(4, 30, curl) : Mathf.Lerp(16, lean, run);
        float att = attack >= 0 ? Mathf.Sin(Mathf.Clamp01(attack * 1.35f) * Mathf.PI) : 0;
        float scream = kind == Kind.Ciglik && casting > 0 || kind == Kind.Katran && casting > 0.4f || kind == Kind.Grizu && casting > 0 ? 1 : 0, exhale = kind == Kind.Ciger && casting > 0 || kind == Kind.Katran && casting > 0 && casting <= 0.4f ? 1 : 0;
        fold = Mathf.MoveTowards(fold, buckle > 0.3f ? 1 : 0, dt * (buckle > 0.3f ? 5.5f : 2.1f));
        float knees = Mathf.SmoothStep(0, 1, fold);
        stride.kneel = knees;
        float crouch = 0.42f * curl + knees * 0.4f, sit = act == 1 ? Mathf.SmoothStep(0, 1, actB) : 0, kneel = act == 2 ? Mathf.SmoothStep(0, 1, actB) : 0, wall = act == 3 ? actB : 0, eat = Mathf.Sin(t * 2.1f + Mathf.Sin(t * 0.7f) * 2);
        crouch += sit * (rig.hip / s - 0.13f) + kneel * (rig.hip / s - 0.44f);
        hunch += sit * 14 + kneel * (27 + eat * 5) + wall * (15 + Mathf.Max(0, Mathf.Sin(t * 0.9f)) * 5) + knees * 9;
        Vector3 pull = transform.InverseTransformDirection(stride.pull);
        float tilt = Mathf.Clamp(pull.z * 0.8f, -9, 9) * (1 - hurt), side = Mathf.Clamp(-pull.x * 0.7f, -8, 8), wind = attack >= 0 ? (attack < 0.35f ? -attack / 0.35f : Mathf.Lerp(-1, 1, (attack - 0.35f) / 0.2f)) * Mathf.Clamp01((1 - attack) / 0.35f) * (both ? 0 : leftHand ? 1 : -1) : 0, chop = attack >= 0 ? (attack < 0.35f ? -attack / 0.35f * 0.6f : Mathf.Lerp(-0.6f, 1, (attack - 0.35f) / 0.2f)) * Mathf.Clamp01((1 - attack) / 0.35f) : 0;
        Quaternion hips = jolt.Of(B.pelvis) * Quaternion.Euler(hunch * 0.32f + tilt * 0.6f + chop * 5, stride.yaw + wind * 9 + Mathf.Sin(t * 0.7f) * 4 * idle, stride.roll + side * 0.5f + stride.lurch * 0.15f);
        Vector3 body = stride.pelvis + new Vector3(0, -0.012f - crouch - att * 0.03f, -crouch * (knees > 0 ? 0.12f : 0.3f) + chop * 0.05f) * s + jolt.shift * s;
        rig.Begin(sit > 0 || kneel > 0 ? body : stride.Settle(body, hips, dt), hips);
        if (sit > 0 || kneel > 0) stride.Settle(body, hips, dt);
        float breathe = Mathf.Sin(t * 1.9f) * 2, turn = -stride.yaw * 0.62f, sway = -stride.roll * 0.36f + stride.lurch * 0.3f + side * 0.3f, bounce = Mathf.Cos(rig.phase * Mathf.PI * 4) * Mathf.Lerp(1.6f, 3.2f, run) * walk;
        rig.Turn(B.spine_01, jolt.Of(B.spine_01) * Quaternion.Euler(hunch * 0.35f + breathe - scream * 14 - exhale * 8 + tilt * 0.3f + chop * 7, turn + wind * 13, Mathf.Sin(t * 0.9f) * 3 * idle + sway));
        rig.Turn(B.spine_02, jolt.Of(B.spine_02) * Quaternion.Euler(hunch * 0.35f - scream * 8 + bounce + tilt * 0.3f + chop * 8, turn + wind * 14, sway));
        rig.Turn(B.spine_03, jolt.Of(B.spine_03) * Quaternion.Euler(hunch * 0.35f + breathe - scream * 10 + exhale * 16 + bounce + chop * 6, turn + wind * 10, sway));
        float look = awake && prey != null && seen < 2 && kneel <= 0 && sit <= 0 ? 1 - 0.7f * hurt : 0;
        if (look > 0)
        {
            Vector3 e = transform.InverseTransformPoint(prey.Eye) - new Vector3(0, 1.5f * s, 0);
            gazeY = Mathf.Lerp(gazeY, Mathf.Clamp(Mathf.Atan2(e.x, Mathf.Max(0.3f, e.z)) * Mathf.Rad2Deg, -52, 52) * look, 1 - Mathf.Exp(-6 * dt));
            gazeX = Mathf.Lerp(gazeX, Mathf.Clamp(-Mathf.Atan2(e.y, new Vector2(e.x, e.z).magnitude + 0.3f) * Mathf.Rad2Deg, -30, 32) * look, 1 - Mathf.Exp(-6 * dt));
        }
        else { gazeY = Mathf.Lerp(gazeY, 0, 1 - Mathf.Exp(-3 * dt)); gazeX = Mathf.Lerp(gazeX, 0, 1 - Mathf.Exp(-3 * dt)); }
        float twitch = Mathf.PerlinNoise(t * 3.1f, seed) > 0.72f ? Mathf.Sin(t * 41) * 7 : 0, level = -(stride.yaw + turn * 3) * 0.5f, loll = Mathf.Sin(rig.phase * Mathf.PI * 2 + 0.8f) * 3.5f * walk * stride.loose;
        rig.Turn(B.neck_01, jolt.Of(B.neck_01) * Quaternion.Euler(-hunch * (0.6f - 0.5f * Mathf.Max(sit * 1.4f, kneel) - 0.5f * wall) + scream * -16 - wary * 8 - bounce * 1.1f + gazeX * 0.4f - chop * 9, Mathf.Sin(t * 0.6f) * 12 * idle * (1 - wary) * (1 - look) + scan * 0.5f + level + gazeY * 0.45f - wind * 18, Mathf.Sin(seed) * 12 + twitch + loll * 0.5f));
        rig.Turn(B.head, jolt.Of(B.head) * Quaternion.Euler(-hunch * 0.55f + scream * -14 - wary * 10 - bounce * 0.7f + gazeX * 0.6f - chop * 9, twitch + scan * 0.5f + level + gazeY * 0.55f - wind * 18, Mathf.Sin(seed * 2) * 10 + loll));
        rig.Spine();
        stride.Legs(aloft, Mathf.Clamp01((leap - 0.24f) / 0.5f), dt);
        if (sit > 0.01f || kneel > 0.01f)
            for (int i = 0; i < 2; i++)
            {
                bool left = i == 0;
                float x = left ? -1 : 1, k = Mathf.Max(sit, kneel);
                B th = left ? B.thigh_l : B.thigh_r, fo = left ? B.foot_l : B.foot_r;
                Vector3 to = sit > 0 ? new Vector3(x * (0.17f + 0.07f * Mathf.Sin(seed + i)), 0.09f, 0.52f + 0.16f * Mathf.Sin(seed * 2 + i * 3)) : new Vector3(x * 0.13f, 0.1f, -0.38f);
                rig.Limb(th, left ? B.calf_l : B.calf_r, fo, Vector3.Lerp(rig.pos[(int)fo], to * s, k), sit > 0 ? new Vector3(x * 0.35f, 1, 0.3f) : new Vector3(x * 0.15f, -0.35f, 1));
                rig.Foot(left, sit > 0 ? -38 * k : 62 * k, x * 16);
            }
        for (int i = 0; i < 2; i++)
        {
            bool left = i == 0;
            float x = left ? -1 : 1, sw = stride.Swing(left), lazy = left == (seed % 2 < 1) ? Mathf.Repeat(seed * 0.37f, 1) : 0;
            Vector3 sh = rig.pos[(int)(left ? B.upperarm_l : B.upperarm_r)];
            Vector3 hang = new Vector3(x * 0.11f, -0.52f, 0.1f + sw * 0.13f * walk + Mathf.Sin(t + i) * 0.02f);
            Vector3 pump = new Vector3(x * (0.12f - 0.1f * Mathf.Max(0, sw)), -0.3f + Mathf.Max(0, sw) * 0.2f, 0.16f + sw * 0.27f);
            Vector3 grab = new Vector3(x * -0.02f + Mathf.Sin(t * 5 + i * 2) * 0.05f, 0.02f + Mathf.Sin(t * 6.3f + i) * 0.07f, 0.52f);
            float reachOut = awake && prey != null ? Mathf.Clamp01(1 - (Vector3.Distance(prey.Position, transform.position) - 1.5f) / 1.7f) : 0;
            Vector3 claw = new Vector3(x * (0.2f + 0.1f * Mathf.Sin(t * 2.3f + i * 4)), -0.12f + 0.16f * Mathf.Sin(t * 3.1f + i * 2.2f), 0.3f + 0.1f * Mathf.Sin(t * 2.7f + i));
            Vector3 a = Vector3.Lerp(hang, seed % 3 < 1 ? Vector3.Lerp(pump, claw, 0.7f) : pump, run * (1 - 0.8f * lazy));
            a = Vector3.Lerp(a, grab, reachOut * (1 - 0.65f * lazy) * (seed % 5 < 2 ? 1 : 0.55f));
            if (sit > 0) a = Vector3.Lerp(a, new Vector3(x * 0.2f, -0.47f, 0.12f), sit);
            if (kneel > 0) a = Vector3.Lerp(a, new Vector3(x * -0.02f, -0.36f - 0.1f * eat * x, 0.34f - 0.08f * eat * x), kneel);
            if (wall > 0) a = Vector3.Lerp(a, new Vector3(x * 0.1f, left ? -0.5f : -0.05f + 0.03f * Mathf.Sin(t * 0.9f), left ? 0.05f : 0.34f), wall);
            if (kind == Kind.Kazici) a = Vector3.Lerp(new Vector3(x * 0.26f, -0.46f, 0.2f + sw * 0.18f), new Vector3(x * 0.12f, -0.3f, 0.45f), charge > 0 ? 1 : 0);
            if (attack >= 0 && (both || left == leftHand))
            {
                float k = attack;
                Vector3 cock = new Vector3(x * 0.42f, 0.34f, -0.1f), slam = new Vector3(x * -0.22f, -0.16f, 0.56f);
                a = k < 0.35f ? Vector3.Lerp(a, cock, k / 0.35f) : k < 0.55f ? Vector3.Lerp(cock, slam, (k - 0.35f) / 0.2f) : Vector3.Lerp(slam, a, (k - 0.55f) / 0.45f);
            }
            if (kind == Kind.Kanca && hurt <= 0)
            {
                if (hook != null && attack < 0) a = new Vector3(x * -0.04f, -0.12f + (left ? 0.04f : 0) + Mathf.Sin(t * 5.5f + i * 3.1f) * 0.05f, 0.3f + Mathf.Sin(t * 5.5f + i * 3.1f) * 0.14f);
                else if (casting > 0 && hook == null) a = left ? new Vector3(-0.12f, -0.1f, 0.42f) : Vector3.Lerp(new Vector3(0.3f + 0.16f * Mathf.Cos(t * 13), 0.38f, 0.16f * Mathf.Sin(t * 13)), new Vector3(0.05f, 0.1f, 0.55f), Mathf.InverseLerp(0.14f, 0, casting));
            }
            if (hurt > 0 && attack < 0) a = Vector3.Lerp(a, new Vector3(x * (0.24f + 0.05f * Mathf.Sin(seed + i)), -0.32f + 0.08f * Mathf.Sin(seed * 3 + i * 2), 0.2f), hurt * 0.75f);
            if (aloft) a = new Vector3(x * 0.1f, 0.12f, 0.5f);
            if (scream > 0) a = new Vector3(x * 0.4f, -0.34f + Mathf.Sin(t * 34) * 0.015f, -0.18f);
            if (curl > 0) a = Vector3.Lerp(a, new Vector3(x * -0.08f, 0.06f, 0.26f), curl);
            bool busy = attack >= 0 && (both || left == leftHand);
            float stiff = busy ? 1 : kind == Kind.Kanca && (hook != null || casting > 0) ? 0.7f : sit > 0 || kneel > 0 || wall > 0 ? 0.3f : 0.12f * reachOut;
            Vector3 reached = model.transform.InverseTransformPoint(jolt.Arm(i, model.transform.TransformPoint(sh + rig.acc[(int)B.spine_03] * a * s), stride.vel, stiff, dt));
            rig.Limb(left ? B.upperarm_l : B.upperarm_r, left ? B.lowerarm_l : B.lowerarm_r, left ? B.hand_l : B.hand_r, reached, new Vector3(x * 0.8f, -0.55f, -0.5f));
            var fore = (rig.pos[(int)(left ? B.hand_l : B.hand_r)] - rig.pos[(int)(left ? B.lowerarm_l : B.lowerarm_r)]).normalized;
            rig.Hand(left, fore + Vector3.down * 0.25f, new Vector3(-x * 0.6f, 0.75f, 0.3f));
        }
        rig.Apply();
    }
}
