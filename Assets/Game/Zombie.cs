using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum Kind { Common, Ciglik, Ciger, Kazici }
public enum Mind { Idle, Alert, Investigate, Chase, Search }

public class Zombie : MonoBehaviour
{
    public static readonly List<Zombie> All = new List<Zombie>();
    static readonly string[] Commons = { "inf_miner", "inf_plaid", "inf_heavy", "inf_woman", "inf_suit" };

    public Kind kind;
    public Mind mind;
    public bool dead, hunter;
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
    float reach, damage, topSpeed, attack = -1, attackLen = 0.72f, attackCd, stagger, think, gait, voice, special, casting, deadTime, seed, lean, charge, fallYaw, deathStyle, wanderT;
    float rage, limp, react, scent, painT, hitSum, snap, twist, voicePitch = 1, lastPhase, searchLeft, shout;
    int voiceId;
    bool fell, both, seeing;
    bool hit, leftHand;
    Vector3 pushDir, fallDir, chargeDir;

    public Vector3 AimPoint => rig != null && !dead ? rig.World(kind == Kind.Common ? B.neck_01 : B.spine_03) : transform.position + Vector3.up * 1.3f;
    public Vector3 HeadPoint => rig.World(B.head) + Vector3.up * 0.08f;

    public static Zombie Spawn(Kind k, Vector3 at, float yaw, bool awake)
    {
        var g = new GameObject(k.ToString());
        g.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
        var z = g.AddComponent<Zombie>();
        z.kind = k;
        z.hunter = awake;
        z.Setup(awake);
        return z;
    }

    void Setup(bool now)
    {
        seed = Random.value * 100;
        string m = kind == Kind.Ciglik ? "sp_ciglik" : kind == Kind.Ciger ? "sp_ciger" : kind == Kind.Kazici ? "sp_kazici" : Commons[Random.Range(0, Commons.Length)];
        model = Bank.Make(m, transform);
        rig = new Rig(model.transform);
        hp = maxHp = kind == Kind.Ciglik ? 260 : kind == Kind.Ciger ? 380 : kind == Kind.Kazici ? 3600 : 52;
        damage = kind == Kind.Kazici ? 26 : kind == Kind.Ciger ? 7 : kind == Kind.Ciglik ? 5 : 4;
        reach = kind == Kind.Kazici ? 2.3f : 1.35f;
        topSpeed = kind == Kind.Kazici ? 4.5f : kind == Kind.Ciger ? 2.7f : kind == Kind.Ciglik ? 3.4f : now ? Random.Range(4.5f, 6.1f) : Random.value < 0.28f ? Random.Range(2.3f, 3.4f) : Random.Range(4f, 6f);
        rage = Random.Range(0.7f, 1.3f);
        voicePitch = (m == "inf_woman" ? 1.17f : m == "inf_heavy" ? 0.87f : 1) * Random.Range(0.92f, 1.08f);
        spot = transform.position;
        gait = Random.Range(0.85f, 1.15f);
        lean = Random.Range(8f, 24f);
        agent = gameObject.AddComponent<NavMeshAgent>();
        agent.radius = kind == Kind.Kazici ? 0.6f : 0.3f;
        agent.height = kind == Kind.Kazici ? 2.4f : 1.8f;
        agent.acceleration = 22;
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
        hz.mult = kind == Kind.Common ? 4 : 2;
        voice = Random.Range(0.5f, 5);
        special = Random.Range(1.5f, 3);
        All.Add(this);
        if (now) Hunt(null, false);
        Pose(0.01f);
    }

    void OnDestroy() => All.Remove(this);

    void Go(Mind m)
    {
        if (mind == m) return;
        mind = m;
        mindTime = 0;
        wanderT = 0;
    }

    void Voice(string what, float vol, float range, int priority)
    {
        if (priority < 2 && Sfx.Speaking() > 9) return;
        Sfx.Stop(voiceId, 9);
        voiceId = Sfx.Speak(what, transform, HeadPoint, vol, range, voicePitch, priority);
        voice = Random.Range(1.6f, 4.6f) / rage;
    }

    string Call(string common, string scream, string lung, string giant) => kind == Kind.Common ? common : kind == Kind.Ciglik ? scream : kind == Kind.Ciger ? lung : giant;

    public void Hunt(Survivor who, bool loud)
    {
        if (dead) return;
        if (who != null) { prey = who; spot = who.Position; seen = 0; }
        if (mind == Mind.Chase) return;
        bool fresh = mind != Mind.Search;
        Go(Mind.Chase);
        react = loud && fresh && kind == Kind.Common ? Random.Range(0.18f, 0.55f) / rage : 0;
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
        stagger = kind == Kind.Common ? 0.8f : 0.45f;
        pushDir = dir * 3.9f;
        attack = -1;
        snap = -14;
        Sfx.Play("body_flesh", AimPoint, 0.8f, 26, 1, 1);
        Hurt(kind == Kind.Common ? 9 : 4, AimPoint, dir, null, false);
        if (!dead) Hunt(prey, false);
    }

    public void Hurt(float dmg, Vector3 at, Vector3 dir, Survivor by, bool head)
    {
        if (dead) return;
        hp -= dmg;
        Vector3 local = transform.InverseTransformDirection(dir), rel = transform.InverseTransformPoint(at);
        if (by != null)
        {
            if (prey == null || Random.value < 0.35f) prey = by;
            Fx.Blood(at, dir, head);
            Sfx.Play(head ? "body_gore" : "hit_flesh", at, head ? 0.9f : 0.75f, 45, 1, 1);
            if (by.isPlayer) Hud.HitMark(hp <= 0, head);
        }
        if (hp <= 0) { Die(dir, dmg, head, by); return; }
        Hunt(by, false);
        spot = by != null ? by.Position : spot;
        foreach (var z in All)
            if (z != this && !z.dead && z.mind < Mind.Chase && Vector3.SqrMagnitude(z.transform.position - transform.position) < 49) z.Listen(transform.position, 4, 0.75f, null);
        float heavy = kind == Kind.Common ? 1 : kind == Kind.Kazici ? 0 : 0.4f;
        hitSum += dmg * heavy;
        if (head) snap = 30 * Mathf.Sign(local.z);
        else twist = Mathf.Clamp(twist + (rel.x > 0 ? 1 : -1) * 16 * -Mathf.Sign(local.z), -34, 34);
        if (heavy > 0 && dmg > 12)
        {
            bool legs = !head && rel.y < 0.8f * rig.scale;
            stagger = Mathf.Max(stagger, legs ? 0.42f : 0.16f);
            pushDir = dir * 1.7f * heavy;
            if (legs) limp = Mathf.Min(0.75f, limp + 0.35f);
            if (hitSum > 38) { stagger = Mathf.Max(stagger, 0.6f * heavy + 0.1f); pushDir = dir * 3.6f * heavy; attack = -1; }
        }
        if (Time.time - painT > 0.7f / rage) { painT = Time.time; Voice(Call("z_pain", "zs_attack", "zc_roam", "zk_roar"), 0.8f, 42, 2); }
    }

    void Die(Vector3 dir, float dmg, bool head, Survivor by)
    {
        dead = true;
        agent.enabled = false;
        torso.enabled = false;
        headZone.gameObject.SetActive(false);
        dir.y = 0;
        fallDir = dir.sqrMagnitude > 0.01f ? dir.normalized : -transform.forward;
        fallYaw = Random.Range(-40f, 40f);
        deathStyle = Vector3.Dot(fallDir, transform.forward) < 0.2f ? -1 : 1;
        pushDir = fallDir * Mathf.Clamp(dmg * 0.05f, 0.6f, 4.5f);
        Sfx.Stop(voiceId, 25);
        if (head) Sfx.Play("body_gore", AimPoint, 0.8f, 40, 0.9f, 2);
        if (!head || Random.value < 0.25f) Voice(Call("z_die", "zs_die", "z_die", "zk_roar"), 0.85f, 45, 2);
        if (by != null) Game.Kills[by.id]++;
        if (kind == Kind.Ciger)
        {
            DustCloud.Make(AimPoint, 4.5f, 6);
            Sfx.Play("zc_burst", AimPoint, 1, 60, 1, 2);
            Sfx.Play("body_gore", AimPoint, 0.9f, 45, 0.8f, 2);
        }
        if (kind == Kind.Kazici)
        {
            Fx.Embers(AimPoint, 60);
            Sfx.Music(null);
            Director.Say("Kazıcı öldü!");
        }
        if (kind == Kind.Common) foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (Game.State != GameState.Playing || dt <= 0) return;
        if (dead)
        {
            deadTime += dt;
            pushDir = Vector3.Lerp(pushDir, Vector3.zero, dt * 5);
            Vector3 p = transform.position + pushDir * dt;
            if (NavMesh.SamplePosition(p, out var h, 1, NavMesh.AllAreas)) transform.position = new Vector3(h.position.x, Mathf.MoveTowards(transform.position.y, h.position.y, dt * 4), h.position.z);
            if (deadTime < 1.4f) Pose(dt);
            if (!fell && deadTime > 0.56f) { fell = true; Sfx.Play("body_fall", transform.position, 0.8f, 28, kind == Kind.Kazici ? 0.7f : 1, 1); Sfx.Play(Surface.Step(Surface.Under(transform.position)), transform.position, 0.6f, 24, 0.8f, 0); if (kind == Kind.Kazici) Director.Quake(transform.position, 0.6f); }
            if (deadTime > 14) { transform.position += Vector3.down * dt * 0.35f; if (deadTime > 16) Destroy(gameObject); }
            return;
        }
        Think(dt);
        Pose(dt);
        Feet();
        headZone.position = HeadPoint;
    }

    void Feet()
    {
        float half = Mathf.Floor(rig.phase * 2);
        if (half == lastPhase) return;
        lastPhase = half;
        float speed = charge > 0 ? 9 : agent.velocity.magnitude;
        if (speed < 0.35f || stagger > 0) return;
        Vector3 at = rig.World(half > 0 ? B.foot_r : B.foot_l);
        if (Vector3.SqrMagnitude(at - PlayerView.Cam.transform.position) > 1200) return;
        Steps.Foot(at, speed, false, false, kind == Kind.Kazici ? 2 : kind == Kind.Ciger ? 1.35f : 1);
        if (kind == Kind.Kazici) { Sfx.Play("land", at, 0.9f, 60, 0.62f, 1); Director.Quake(at, 0.16f); }
    }

    void Speak(float dt)
    {
        voice -= dt;
        shout -= dt;
        if (voice > 0 || casting > 0 || attack >= 0) return;
        float near = Vector3.Distance(transform.position, PlayerView.Cam.transform.position);
        if (near > 70) { voice = 2; return; }
        switch (mind)
        {
            case Mind.Chase:
                Voice(near < 9 && kind == Kind.Common && Random.value < 0.3f ? "z_alert" : Call("z_chase", "zs_chase", "zc_wheeze", "zk_roar"), 0.8f, kind == Kind.Kazici ? 90 : 48, 1);
                break;
            case Mind.Search:
            case Mind.Investigate:
                Voice(Call("z_search", "zs_chase", "zc_roam", "zk_roar"), 0.7f, 38, 1);
                voice = Random.Range(3f, 6f);
                break;
            default:
                if (near < 8 && kind == Kind.Common && Random.value < 0.6f) { Voice("z_breath", 0.7f, 12, 0); voice = Random.Range(1.6f, 3f); }
                else { Voice(Call("z_roam", "breath_hurt_out", "zc_roam", "zk_roar"), 0.6f, kind == Kind.Common ? 34 : 48, 0); voice = Random.Range(5f, 14f); }
                break;
        }
    }

    void Think(float dt)
    {
        mindTime += dt;
        Speak(dt);
        snap = Mathf.Lerp(snap, 0, 1 - Mathf.Exp(-9 * dt));
        twist = Mathf.Lerp(twist, 0, 1 - Mathf.Exp(-7 * dt));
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
        if (stagger > 0)
        {
            agent.isStopped = true;
            pushDir = Vector3.Lerp(pushDir, Vector3.zero, dt * 5);
            agent.Move(pushDir * dt);
            return;
        }
        if (react > 0) { agent.isStopped = true; Face(spot - transform.position, dt, 5); return; }
        if (mind != Mind.Chase) { Roam(dt, tick); return; }
        if (kind != Kind.Common && Special(dt)) return;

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
        Vector3 to = prey.Position - transform.position;
        float up = Mathf.Abs(to.y);
        to.y = 0;
        float d = to.magnitude;
        if (attack >= 0) { Strike(dt, to, d, up); return; }
        if (d < reach && up < 1.8f && seen < 1)
        {
            Face(to, dt, 10);
            agent.isStopped = true;
            if (attackCd <= 0)
            {
                attack = 0;
                hit = false;
                both = kind == Kind.Common && Random.value < 0.25f;
                attackLen = kind == Kind.Kazici ? 1.1f : Random.Range(0.66f, 0.9f) / Mathf.Lerp(0.9f, 1.1f, rage - 0.5f);
                leftHand = !leftHand;
                Voice(Call("z_attack", "zs_attack", "zc_wheeze", "zk_roar"), 0.9f, 40, 2);
            }
            return;
        }
        if (seen > 1.6f && (Flat(spot - transform.position) < 1.6f || mindTime > 3 && seen > 14)) { Lose(); return; }
        agent.isStopped = false;
        float pace = Mathf.PerlinNoise(Time.time * 0.45f, seed) * 0.28f + 0.86f;
        agent.speed = topSpeed * pace * Mathf.Clamp(rage, 0.88f, 1.12f) * (1 - limp * 0.6f) * (hp < maxHp * 0.5f && kind == Kind.Common ? 0.85f : 1);
        if (tick)
        {
            Vector3 goal = seen < 0.6f ? prey.Position : spot;
            float weave = kind == Kind.Common && d > 4 ? (Mathf.PerlinNoise(seed, Time.time * 0.35f) - 0.5f) * Mathf.Min(6, d * 0.4f) : 0;
            agent.SetDestination(goal + Vector3.Cross(Vector3.up, to.normalized) * weave);
        }
        Face(d < 3 && seen < 1 ? to : agent.velocity, dt, 9);
    }

    void Strike(float dt, Vector3 to, float d, float up)
    {
        Face(to, dt, attack < 0.42f ? 8 : 2);
        attack += dt / attackLen;
        if (attack > 0.3f && attack < 0.5f && d > reach * 0.62f && kind != Kind.Kazici) { agent.isStopped = true; agent.Move(transform.forward * 2.4f * dt); }
        else agent.isStopped = d < reach * 0.9f;
        if (!hit && attack > 0.45f)
        {
            hit = true;
            bool facing = Vector3.Angle(transform.forward, to) < 60;
            if (facing && d < reach + 0.3f && up < 1.8f && Layers.Clear(transform.position + Vector3.up, prey.Chest))
            {
                prey.Hurt(damage * (both ? 1.4f : 1) * (prey.life == Life.Down ? 0.6f : 1), transform.position);
                Sfx.Play("body_flesh", prey.Chest, 0.8f, 26, 1, 2);
                if (kind == Kind.Kazici) { prey.Knock(to.normalized * 11 + Vector3.up * 4.5f); Sfx.Play("shove", prey.Chest, 1, 40, 0.8f, 2); }
                attackCd = kind == Kind.Kazici ? 0.7f : Random.Range(0.2f, 0.5f) / rage;
            }
            else
            {
                Sfx.Play("swing", HeadPoint, 0.8f, 22, kind == Kind.Kazici ? 0.7f : 0.92f, 1);
                attackCd = kind == Kind.Kazici ? 1 : Random.Range(0.55f, 0.95f) / rage;
                if (kind == Kind.Common && Random.value < 0.4f) stagger = 0.22f;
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
        agent.speed = mind == Mind.Investigate ? Mathf.Min(topSpeed, 2.4f + rage) * (1 - limp * 0.6f) : mind == Mind.Search ? Mathf.Min(topSpeed, 2.6f) : 0.55f + rage * 0.25f;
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
        if (prey == null || !prey.Alive || seen > 2 && casting <= 0 && charge <= 0) return false;
        Vector3 to = prey.Position - transform.position;
        float d = to.magnitude;
        if (kind == Kind.Ciglik)
        {
            if (casting > 0)
            {
                agent.isStopped = true;
                Face(to, dt, 6);
                casting -= dt;
                if (casting <= 0) { Director.Horde(14, "Çığlık sürüyü çağırdı!"); special = 26; }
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
        if (kind == Kind.Kazici)
        {
            if (charge > 0)
            {
                charge -= dt;
                Face(chargeDir, dt, 12);
                agent.isStopped = true;
                Vector3 before = transform.position;
                agent.Move(chargeDir * 10.5f * dt);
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
                if (casting <= 0) { charge = 1.5f; to.y = 0; chargeDir = to.normalized; }
                return true;
            }
            if (special <= 0 && attack < 0 && d > 6 && d < 18 && Layers.Clear(transform.position + Vector3.up, prey.Chest)) { casting = 0.9f; Voice("zk_roar", 1, 120, 3); return true; }
        }
        return false;
    }

    void Sense(float dt)
    {
        seen += dt;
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
        if (dead) { Falling(dt); return; }
        Vector3 v = agent.enabled && agent.isOnNavMesh ? agent.velocity : Vector3.zero;
        if (charge > 0) v = chargeDir * 10;
        float speed = new Vector2(v.x, v.z).magnitude;
        float run = Mathf.Clamp01((speed - 1.2f) / 3);
        float ph = rig.phase * Mathf.PI * 2, sway = Mathf.Sin(ph) * Mathf.Clamp01(speed);
        float hurt = Mathf.Clamp01(stagger * 3), wary = mind == Mind.Alert || react > 0 ? 1 : 0, scan = mind == Mind.Search || mind == Mind.Investigate ? Mathf.Sin(t * 1.7f) * 34 : 0;
        float idle = 1 - Mathf.Clamp01(speed);
        float hunch = kind == Kind.Kazici ? 20 : kind == Kind.Ciglik ? (awake ? 4 : 30) : Mathf.Lerp(16, lean, run);
        float att = attack >= 0 ? Mathf.Sin(Mathf.Clamp01(attack * 1.35f) * Mathf.PI) : 0;
        float scream = kind == Kind.Ciglik && casting > 0 ? 1 : 0, exhale = kind == Kind.Ciger && casting > 0 ? 1 : 0;
        float crouch = kind == Kind.Ciglik && !awake ? 0.42f : 0;
        rig.Begin(new Vector3(sway * 0.03f, rig.Bob(speed) / s - 0.035f - crouch - att * 0.03f, -hurt * 0.1f - crouch * 0.3f) * s, Quaternion.Euler(hunch * 0.4f - hurt * 14, sway * 9 + Mathf.Sin(t * 0.7f) * 4 * idle, sway * -3));
        float breathe = Mathf.Sin(t * 1.9f) * 2;
        rig.Turn(B.spine_01, Quaternion.Euler(hunch * 0.35f + breathe - scream * 14 - exhale * 8, -sway * 6 + (leftHand ? 1 : -1) * att * 14, Mathf.Sin(t * 0.9f) * 3));
        rig.Turn(B.spine_02, Quaternion.Euler(hunch * 0.35f - hurt * 10 - scream * 8, twist - sway * 6 + (leftHand ? 1 : -1) * att * 14, 0));
        rig.Turn(B.spine_03, Quaternion.Euler(hunch * 0.35f + breathe - hurt * 12 - scream * 10 + exhale * 16, -sway * 5, 0));
        float twitch = Mathf.PerlinNoise(t * 3.1f, seed) > 0.72f ? Mathf.Sin(t * 41) * 7 : 0;
        rig.Turn(B.neck_01, Quaternion.Euler(-hunch * 0.6f + scream * -16 + snap * 0.5f - wary * 8, Mathf.Sin(t * 0.6f) * 12 * idle * (1 - wary) + scan * 0.5f, Mathf.Sin(seed) * 12 + twitch));
        rig.Turn(B.head, Quaternion.Euler(-hunch * 0.55f + scream * -14 + hurt * 25 + snap - wary * 10, twitch + scan * 0.5f, Mathf.Sin(seed * 2) * 10));
        rig.Spine();
        rig.Legs(speed / gait, speed > 0.1f ? transform.InverseTransformDirection(v).normalized : Vector3.forward, 0, dt, Mathf.Max(limp, kind == Kind.Common && seed % 3 < 1 ? 0.55f : 0));
        for (int i = 0; i < 2; i++)
        {
            bool left = i == 0;
            float x = left ? -1 : 1, sw = Mathf.Sin(ph + (left ? Mathf.PI : 0));
            Vector3 sh = rig.pos[(int)(left ? B.upperarm_l : B.upperarm_r)];
            Vector3 hang = new Vector3(x * 0.12f, -0.5f, 0.12f + sw * 0.12f * Mathf.Clamp01(speed) + Mathf.Sin(t + i) * 0.03f);
            Vector3 pump = new Vector3(x * 0.1f, -0.26f + Mathf.Abs(sw) * 0.12f, 0.2f + sw * 0.3f);
            Vector3 grab = new Vector3(x * -0.02f + Mathf.Sin(t * 5 + i * 2) * 0.05f, 0.02f + Mathf.Sin(t * 6.3f + i) * 0.07f, 0.52f);
            float reachOut = awake && prey != null ? Mathf.Clamp01(1 - (Vector3.Distance(prey.Position, transform.position) - 2.5f) / 4) : 0;
            Vector3 a = Vector3.Lerp(Vector3.Lerp(hang, pump, run), grab, reachOut * (seed % 2 < 1 ? 1 : 0.7f));
            if (kind == Kind.Kazici) a = Vector3.Lerp(new Vector3(x * 0.26f, -0.46f, 0.2f + sw * 0.18f), new Vector3(x * 0.12f, -0.3f, 0.45f), charge > 0 ? 1 : 0);
            if (attack >= 0 && (both || left == leftHand))
            {
                float k = attack;
                Vector3 wind = new Vector3(x * 0.42f, 0.34f, -0.1f), slam = new Vector3(x * -0.22f, -0.16f, 0.56f);
                a = k < 0.35f ? Vector3.Lerp(a, wind, k / 0.35f) : k < 0.55f ? Vector3.Lerp(wind, slam, (k - 0.35f) / 0.2f) : Vector3.Lerp(slam, a, (k - 0.55f) / 0.45f);
            }
            if (hurt > 0) a = Vector3.Lerp(a, new Vector3(x * 0.42f, -0.05f, 0.18f), hurt);
            if (scream > 0) a = new Vector3(x * 0.4f, -0.34f + Mathf.Sin(t * 34) * 0.015f, -0.18f);
            if (kind == Kind.Ciglik && !awake) a = new Vector3(x * -0.08f, 0.06f, 0.26f);
            rig.Limb(left ? B.upperarm_l : B.upperarm_r, left ? B.lowerarm_l : B.lowerarm_r, left ? B.hand_l : B.hand_r, sh + rig.acc[(int)B.spine_03] * a * s, new Vector3(x * 0.8f, -0.55f, -0.5f));
            var fore = (rig.pos[(int)(left ? B.hand_l : B.hand_r)] - rig.pos[(int)(left ? B.lowerarm_l : B.lowerarm_r)]).normalized;
            rig.Hand(left, fore + Vector3.down * 0.25f, new Vector3(-x * 0.6f, 0.75f, 0.3f));
        }
        rig.Apply();
    }

    void Falling(float dt)
    {
        float s = rig.scale;
        float k = Mathf.Clamp01(deadTime / 0.62f);
        float e = k * k, bounce = k >= 1 ? Mathf.Sin(Mathf.Clamp01((deadTime - 0.62f) * 4) * Mathf.PI) * 0.045f : 0;
        float side = deathStyle;
        float drop = Mathf.Lerp(rig.hip, 0.15f * s, Mathf.Pow(k, 1.6f)) - rig.hip;
        rig.Begin(new Vector3(0, drop + bounce, side * 0.25f * e), Quaternion.Euler(side * 86 * e, fallYaw * e, 0));
        float flop = Mathf.Sin(k * Mathf.PI) * 22;
        rig.Turn(B.spine_01, Quaternion.Euler(side * flop, fallYaw * 0.3f * e, 0));
        rig.Turn(B.spine_03, Quaternion.Euler(side * flop, 0, fallYaw * 0.3f * e));
        rig.Turn(B.neck_01, Quaternion.Euler(-side * flop * 0.6f, fallYaw * e, 0));
        rig.Turn(B.head, Quaternion.Euler(-side * flop + (side > 0 ? -12 : 8) * e, fallYaw * 0.8f * e, 0));
        rig.Spine();
        for (int i = 0; i < 2; i++)
        {
            bool left = i == 0;
            float x = left ? -1 : 1, q = Mathf.Abs(Mathf.Sin(seed * (i + 1.7f)));
            B hip = left ? B.thigh_l : B.thigh_r;
            Vector3 h = rig.pos[(int)hip];
            Vector3 stand = rig.Bind(left ? B.foot_l : B.foot_r);
            Vector3 lay = h + new Vector3(x * (0.1f + 0.25f * q), 0, -side * (0.88f - 0.22f * q)) * s;
            lay.y = 0.07f * s;
            rig.Limb(hip, left ? B.calf_l : B.calf_r, left ? B.foot_l : B.foot_r, Vector3.Lerp(stand, lay, Mathf.Clamp01(k * 1.15f)), Vector3.Lerp(new Vector3(x * 0.2f, 0, 1), side > 0 ? new Vector3(x, 0.12f, 0) : new Vector3(x * (0.8f + q), 0.7f, 0), e));
            rig.Foot(left, side * 55 * e, x * 30);
            Vector3 sh = rig.pos[(int)(left ? B.upperarm_l : B.upperarm_r)];
            Vector3 fly = sh + new Vector3(x * 0.45f, 0.1f, 0.25f) * s;
            Vector3 rest = sh + new Vector3(x * (0.25f + 0.3f * q), 0, side * (0.42f - 0.7f * q)) * s;
            rest.y = 0.06f * s;
            rig.Limb(left ? B.upperarm_l : B.upperarm_r, left ? B.lowerarm_l : B.lowerarm_r, left ? B.hand_l : B.hand_r, Vector3.Lerp(fly, rest, e), new Vector3(x, 0.5f, -0.3f));
        }
        rig.Apply();
    }
}
