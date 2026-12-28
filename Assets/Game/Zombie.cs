using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum Kind { Common, Ciglik, Ciger, Kazici }

public class Zombie : MonoBehaviour
{
    public static readonly List<Zombie> All = new List<Zombie>();
    static readonly string[] Commons = { "inf_miner", "inf_plaid", "inf_heavy", "inf_woman", "inf_suit" };

    public Kind kind;
    public bool awake, dead;
    public Survivor prey;
    public float hp, maxHp;
    NavMeshAgent agent;
    Rig rig;
    GameObject model;
    CapsuleCollider torso;
    Transform headZone;
    float reach, damage, topSpeed, attack = -1, attackCd, stagger, think, gait, voice, special, casting, deadTime, climb, seed, lean, charge, fallYaw, deathStyle, wanderT;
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
        topSpeed = kind == Kind.Kazici ? 4.5f : kind == Kind.Ciger ? 2.7f : kind == Kind.Ciglik ? 3.4f : Random.Range(4.7f, 6.1f);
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
        if (now) Wake(false);
        Pose(0.01f);
    }

    void OnDestroy() => All.Remove(this);

    public void Wake(bool loud)
    {
        if (awake || dead) return;
        awake = true;
        if (loud) Sfx.Play("rage" + Random.Range(0, 5), HeadPoint, 0.8f, 40);
    }

    public void Stagger(Vector3 dir)
    {
        if (dead || kind == Kind.Kazici) return;
        stagger = kind == Kind.Common ? 0.75f : 0.45f;
        pushDir = dir * 3.4f;
        attack = -1;
        Sfx.Play("flesh" + Random.Range(0, 3), AimPoint, 0.7f);
        Hurt(kind == Kind.Common ? 9 : 4, AimPoint, dir, null, false);
        Wake(false);
    }

    public void Hurt(float dmg, Vector3 at, Vector3 dir, Survivor by, bool head)
    {
        if (dead) return;
        hp -= dmg;
        Wake(true);
        if (by != null)
        {
            if (prey == null || Random.value < 0.25f) prey = by;
            Fx.Blood(at, dir, head);
            if (by.isPlayer) Hud.HitMark(hp <= 0, head);
        }
        foreach (var z in All)
            if (!z.awake && Vector3.SqrMagnitude(z.transform.position - transform.position) < 36) z.Wake(false);
        if (hp > 0)
        {
            if (kind == Kind.Common && dmg > 14) { stagger = Mathf.Max(stagger, 0.16f); pushDir = dir * 1.6f; }
            return;
        }
        Die(dir, dmg, head, by);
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
        Sfx.Play(head ? "headshot" : "flesh" + Random.Range(0, 3), AimPoint, 0.8f);
        if (!head) Sfx.Play("die" + Random.Range(0, 3), AimPoint, 0.6f);
        if (by != null) Game.Kills[by.id]++;
        if (kind == Kind.Ciger)
        {
            DustCloud.Make(AimPoint, 4.5f, 6);
            Sfx.Play("explosion", AimPoint, 0.35f);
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
            if (deadTime > 14) { transform.position += Vector3.down * dt * 0.35f; if (deadTime > 16) Destroy(gameObject); }
            return;
        }
        Think(dt);
        Pose(dt);
        headZone.position = HeadPoint;
    }

    void Think(float dt)
    {
        voice -= dt;
        if (voice <= 0)
        {
            voice = Random.Range(awake ? 1.8f : 5f, awake ? 5f : 12f);
            if (kind == Kind.Kazici) Sfx.Play("kazici" + Random.Range(0, 2), HeadPoint, 1, 80);
            else if (kind == Kind.Ciglik && !awake) Sfx.Play("ciglik_cry", HeadPoint, 0.8f, 45);
            else if (kind == Kind.Ciger) Sfx.Play("ciger_wheeze", HeadPoint, 0.9f, 40);
            else Sfx.Play((awake && Random.value < 0.6f ? "rage" + Random.Range(0, 5) : "groan" + Random.Range(0, 6)), HeadPoint, awake ? 0.6f : 0.4f, 28);
        }
        think -= dt;
        if (think <= 0) { think = Random.Range(0.2f, 0.35f); Sense(); }
        stagger -= dt;
        attackCd -= dt;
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
        if (!awake) { Wander(dt); return; }
        if (kind != Kind.Common && Special(dt)) return;

        var lure = Dynamite.Lure(transform.position);
        if (lure != null && kind != Kind.Kazici)
        {
            agent.isStopped = false;
            agent.speed = topSpeed * 1.1f;
            if (think > 0.18f) agent.SetDestination(lure.Value);
            Face(agent.velocity, dt, 9);
            return;
        }
        if (prey == null || !prey.Alive) { agent.isStopped = true; return; }
        Vector3 to = prey.Position - transform.position;
        float up = Mathf.Abs(to.y);
        to.y = 0;
        float d = to.magnitude;
        if (attack >= 0)
        {
            Face(to, dt, 8);
            agent.isStopped = d < reach * 0.9f;
            float len = kind == Kind.Kazici ? 1.1f : 0.72f;
            attack += dt / len;
            if (!hit && attack > 0.45f)
            {
                hit = true;
                if (d < reach + 0.35f && up < 1.8f && Layers.Clear(transform.position + Vector3.up, prey.Chest))
                {
                    prey.Hurt(damage * (prey.life == Life.Down ? 0.6f : 1), transform.position);
                    Sfx.Play("flesh" + Random.Range(0, 3), prey.Chest, 0.8f);
                    if (kind == Kind.Kazici) { prey.Knock(to.normalized * 11 + Vector3.up * 4.5f); Sfx.Play("shove", prey.Chest, 1); }
                }
            }
            if (attack >= 1) { attack = -1; attackCd = kind == Kind.Kazici ? 0.7f : Random.Range(0.25f, 0.6f); }
            return;
        }
        if (d < reach && up < 1.8f)
        {
            Face(to, dt, 10);
            agent.isStopped = true;
            if (attackCd <= 0) { attack = 0; hit = false; leftHand = !leftHand; }
            return;
        }
        agent.isStopped = false;
        agent.speed = topSpeed * (hp < maxHp * 0.5f && kind == Kind.Common ? 0.8f : 1);
        if (think > 0.17f) agent.SetDestination(prey.Position);
        Face(d < 3 ? to : agent.velocity, dt, 9);
    }

    bool Special(float dt)
    {
        special -= dt;
        if (prey == null || !prey.Alive) return false;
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
                Sfx.Play("scream", HeadPoint, 1, 120);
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
            if (special <= 0 && d < 8.5f && Layers.Clear(HeadPoint, prey.Eye)) { casting = 1.7f; hit = false; special = 9; Sfx.Play("ciger_wheeze", HeadPoint, 1, 50); return true; }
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
                if (d < 2.1f) { prey.Hurt(24, transform.position); prey.Knock(chargeDir * 15 + Vector3.up * 5.5f); charge = 0; Sfx.Play("explosion", transform.position, 0.3f); }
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
            if (special <= 0 && attack < 0 && d > 6 && d < 18 && Layers.Clear(transform.position + Vector3.up, prey.Chest)) { casting = 0.9f; Sfx.Play("kazici0", HeadPoint, 1, 100); return true; }
        }
        return false;
    }

    void Sense()
    {
        Survivor best = null;
        float bd = 999;
        foreach (var s in Survivor.All)
        {
            if (!s.Alive) continue;
            float d = Vector3.Distance(s.Position, transform.position);
            if (s.life == Life.Down) d += 5;
            if (s == prey) d -= 3;
            if (d < bd) { bd = d; best = s; }
        }
        prey = best;
        if (awake || best == null) return;
        bool front = Vector3.Angle(transform.forward, best.Position - transform.position) < 70;
        if (bd < (front ? (best.lightOn ? 13 : 8) : best.crouching ? 2 : 4) && Layers.Clear(HeadPoint, best.Eye)) Wake(true);
    }

    void Wander(float dt)
    {
        wanderT -= dt;
        agent.speed = 0.7f;
        if (wanderT < 0)
        {
            wanderT = Random.Range(4f, 11f);
            if (Random.value < 0.45f)
            {
                agent.isStopped = false;
                agent.SetDestination(transform.position + new Vector3(Random.Range(-5f, 5f), 0, Random.Range(-5f, 5f)));
            }
            else agent.isStopped = true;
        }
        Face(agent.velocity, dt, 2);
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
        float hurt = Mathf.Clamp01(stagger * 3);
        float idle = 1 - Mathf.Clamp01(speed);
        float hunch = kind == Kind.Kazici ? 20 : kind == Kind.Ciglik ? (awake ? 4 : 30) : Mathf.Lerp(16, lean, run);
        float att = attack >= 0 ? Mathf.Sin(Mathf.Clamp01(attack * 1.35f) * Mathf.PI) : 0;
        float scream = kind == Kind.Ciglik && casting > 0 ? 1 : 0, exhale = kind == Kind.Ciger && casting > 0 ? 1 : 0;
        float crouch = kind == Kind.Ciglik && !awake ? 0.42f : 0;
        rig.Begin(new Vector3(sway * 0.03f, rig.Bob(speed) / s - 0.035f - crouch - att * 0.03f, -hurt * 0.1f - crouch * 0.3f) * s, Quaternion.Euler(hunch * 0.4f - hurt * 14, sway * 9 + Mathf.Sin(t * 0.7f) * 4 * idle, sway * -3));
        float breathe = Mathf.Sin(t * 1.9f) * 2;
        rig.Turn(B.spine_01, Quaternion.Euler(hunch * 0.35f + breathe - scream * 14 - exhale * 8, -sway * 6 + (leftHand ? 1 : -1) * att * 14, Mathf.Sin(t * 0.9f) * 3));
        rig.Turn(B.spine_02, Quaternion.Euler(hunch * 0.35f - hurt * 10 - scream * 8, -sway * 6 + (leftHand ? 1 : -1) * att * 14, 0));
        rig.Turn(B.spine_03, Quaternion.Euler(hunch * 0.35f + breathe - hurt * 12 - scream * 10 + exhale * 16, -sway * 5, 0));
        float twitch = Mathf.PerlinNoise(t * 3.1f, seed) > 0.72f ? Mathf.Sin(t * 41) * 7 : 0;
        rig.Turn(B.neck_01, Quaternion.Euler(-hunch * 0.6f + scream * -16, Mathf.Sin(t * 0.6f) * 12 * idle, Mathf.Sin(seed) * 12 + twitch));
        rig.Turn(B.head, Quaternion.Euler(-hunch * 0.55f + scream * -14 + hurt * 25, twitch, Mathf.Sin(seed * 2) * 10));
        rig.Spine();
        rig.Legs(speed / gait, speed > 0.1f ? transform.InverseTransformDirection(v).normalized : Vector3.forward, 0, dt, kind == Kind.Common && seed % 3 < 1 ? 0.55f : 0);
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
            if (attack >= 0 && left == leftHand)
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
