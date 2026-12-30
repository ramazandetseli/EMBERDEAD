using UnityEngine;
using UnityEngine.AI;

public class BotBrain
{
    readonly Survivor me;
    readonly NavMeshPath path = new NavMeshPath();
    int corner;
    float repath, think, react, stuck, side;
    Zombie target;
    Vector3 goal, last;
    float aimX, aimY;

    public BotBrain(Survivor s)
    {
        me = s;
        side = s.id * 2.1f;
    }

    Vector3? order;
    Vector3 roam;
    float roamT;

    void Wander(Survivor player)
    {
        roamT = Random.Range(5f, 12f);
        var path = Game.Map.path;
        float all = Director.Length(path), here = Director.Progress(player.Position) * all;
        for (int i = 0; i < 6; i++)
        {
            Vector3 p = Director.Along(path, Mathf.Clamp(here + Random.Range(-4f, 11f), 0, all)) + new Vector3(Random.Range(-6f, 6f), 0, Random.Range(-3f, 3f));
            if (!NavMesh.SamplePosition(p, out var h, 2.5f, NavMesh.AllAreas) || Mathf.Abs(h.position.y - player.Position.y) > 2.6f) continue;
            float d = Vector3.Distance(h.position, player.Position);
            if (d < 3.5f || d > 13) continue;
            roam = h.position;
            return;
        }
        roam = me.Position;
    }
    Vector3 ghost;
    float spook;

    public bool Spook()
    {
        if (target != null || me.life != Life.Up) return false;
        for (int i = 0; i < 8; i++)
        {
            Vector3 p = me.Position + Quaternion.Euler(0, me.yaw + Random.Range(-70f, 70f), 0) * Vector3.forward * Random.Range(9f, 16f);
            if (!NavMesh.SamplePosition(p, out var h, 3, NavMesh.AllAreas) || !Layers.Clear(me.Eye, h.position + Vector3.up * 1.3f) || Friendly(h.position + Vector3.up * 1.3f)) continue;
            ghost = h.position + Vector3.up * 1.3f;
            spook = Random.Range(2.2f, 3.4f);
            return true;
        }
        return false;
    }

    public void Drive(ref Cmd c, float dt, Vector3 to)
    {
        order = to;
        Think(ref c, dt);
    }

    public void Think(ref Cmd c, float dt)
    {
        c.move = Vector2.zero;
        c.fire = c.fireDown = c.reload = c.shove = c.jump = c.use = c.useDown = c.heal = c.light = c.next = c.crouch = c.walk = c.sprint = c.aim = c.mute = false;
        c.slot = 0;
        think -= dt;
        if (think <= 0) { think = 0.22f; Retarget(); }
        var player = Game.Player;
        Survivor mate = null;
        float best = 26;
        if (me.life == Life.Up)
            foreach (var o in Survivor.All)
            {
                if (o == me || o.life != Life.Down || (o.reviver != null && o.reviver != me)) continue;
                float d = Vector3.Distance(o.Position, me.Position);
                bool closer = false;
                foreach (var q in Survivor.All)
                    if (q != me && q != o && !q.isPlayer && q.life == Life.Up && Vector3.Distance(q.Position, o.Position) < d - 0.5f) closer = true;
                if (!closer && d < best) { best = d; mate = o; }
            }

        float threat = target != null ? Vector3.Distance(target.transform.position, me.Position) : 99;
        if (threat < 2f && me.shoveTime < -0.7f) { c.shove = true; }
        foreach (var o in Survivor.All) if (o != me && o.holder != null && Vector3.Distance(o.Position, me.Position) < 2) c.shove = true;

        if (mate != null)
        {
            goal = mate.Position;
            if (best < 1.7f)
            {
                if (threat > 4 || me.reviving > 1) { c.use = true; LookAt(ref c, mate.Chest, dt, 8); return; }
            }
            else { Walk(ref c, dt, 1.2f); c.sprint = threat > 5 && best > 5; }
        }
        else if (order != null)
        {
            goal = order.Value;
            if (threat > 4 || target == null) Walk(ref c, dt, 1);
        }
        else if (Game.Boarding)
        {
            goal = Game.Map.cage + Quaternion.Euler(0, me.id * 90, 0) * new Vector3(0.55f, 0, 0.55f);
            Walk(ref c, dt, 0.4f);
        }
        else if (Talk.Stay)
        {
            goal = Talk.Post(me);
            Walk(ref c, dt, 0.8f);
            c.crouch = target == null && !Director.Danger && player != null && player.crouching;
        }
        else if (player != null && player.Alive && !player.Equals(me))
        {
            float far = Vector3.Distance(player.Position, me.Position);
            bool near = Director.Danger || player.life == Life.Down || far > 17;
            if ((roamT -= dt) <= 0 || Vector3.Distance(roam, player.Position) > 16) Wander(player);
            Vector3 spot = near ? player.Position + Quaternion.Euler(0, player.yaw + 150 + me.id * 40, 0) * Vector3.forward * 3.4f : roam;
            if (far > 45) { Teleport(player); return; }
            if (Vector3.Distance(spot, goal) > 1.5f && (!near || far > 4.4f)) goal = spot;
            Walk(ref c, dt, near ? far > 5 ? 0.8f : 1.8f : 1);
            if (player.moving && far < 1.7f && Vector3.Dot(player.Moving.normalized, (me.Position - player.Position).normalized) > 0.2f)
            {
                Vector3 side3 = Vector3.Cross(Vector3.up, player.Moving.normalized), off = me.Position - player.Position;
                Vector3 away = (side3 * (Vector3.Dot(off, side3) >= 0 ? 1 : -1) + player.Moving.normalized * 0.8f).normalized;
                Vector3 own = Quaternion.Euler(0, -me.yaw, 0) * away;
                c.move = new Vector2(own.x, own.z);
            }
            bool quiet = target == null && !Director.Danger;
            if (far < 9 && quiet) { c.crouch = player.crouching; c.walk = player.cmd.walk || !near; }
            if (far > 15 || (player.sprinting && far > 9)) c.sprint = target == null;
        }
        else
        {
            var other = Survivor.All.Find(o => o != me && o.life == Life.Up);
            if (other != null) { goal = other.Position; Walk(ref c, dt, 3); }
        }

        if (me.life == Life.Up && me.medkit && me.Total < 38 && threat > 9 && !Director.Danger) { c.heal = true; c.move = Vector2.zero; }
        if (me.healing > 0 && threat > 5) { c.heal = true; c.move = Vector2.zero; }

        if (target != null)
        {
            spook = 0;
            float d = threat;
            Vector3 p = target.AimPoint;
            LookAt(ref c, p, dt, 9);
            react -= dt;
            float err = Vector3.Angle(me.AimDir, p - me.Eye);
            c.aim = d > 5 && !c.shove;
            bool hold = !target.awake && d > 3.5f && player != null && player != me && Time.time - player.lastShot > 6 && Time.time - me.lastHurt > 4;
            if (hold || target.kind == Kind.Grizu && d < 3.6f) return;
            if (me.tar > 0.35f) err += 6;
            if (react < 0 && err < Mathf.Lerp(9, 2.6f, d / 25) && !Friendly(p))
            {
                c.fire = true;
                c.fireDown = Time.time % 0.3f < 0.12f;
            }
        }
        else if (spook > 0)
        {
            spook -= dt;
            ghost = Vector3.MoveTowards(ghost, me.Eye + Vector3.down * 0.3f, dt * 2.4f);
            LookAt(ref c, ghost, dt, 9);
            c.aim = true;
            if (Vector3.Angle(me.AimDir, ghost - me.Eye) < 8 && !Friendly(ghost) && !(player != null && player != me && Vector3.Angle(me.AimDir, player.Chest - me.Eye) < 12))
            {
                c.fire = true;
                c.fireDown = Time.time % 0.3f < 0.12f;
            }
            return;
        }
        else
        {
            Vector3 look = c.move.sqrMagnitude > 0.1f ? me.Eye + (goal - me.Position).normalized * 6 : player != null ? me.Eye + Quaternion.Euler(0, Mathf.Atan2(me.Position.x - player.Position.x, me.Position.z - player.Position.z) * Mathf.Rad2Deg + Mathf.Sin(Time.time * 0.4f + side) * 70, 0) * Vector3.forward * 12 : me.Eye + me.AimDir;
            look.y = me.Eye.y - 0.3f;
            LookAt(ref c, look, dt, 3.5f);
        }
        var w = me.Active;
        if (target == null && w.ammo < w.def.mag * 0.7f) c.reload = true;
        if (me.primary != null && me.life == Life.Up)
        {
            bool dry = me.primary.ammo == 0 && me.primary.reserve == 0;
            if (dry != me.usePistol) c.next = true;
        }
    }

    bool Friendly(Vector3 p)
    {
        foreach (var o in Survivor.All)
        {
            if (o == me || !o.Alive) continue;
            Vector3 d = p - me.Eye, q = o.Chest + Vector3.up * 0.2f - me.Eye;
            float t = Vector3.Dot(q, d.normalized);
            if (t > 0 && t < d.magnitude && (q - d.normalized * t).magnitude < 0.45f) return true;
        }
        return false;
    }

    void Retarget()
    {
        Zombie found = null;
        float best = 34;
        foreach (var z in Zombie.All)
        {
            if (z.dead) continue;
            float d = Vector3.Distance(z.transform.position, me.Position);
            if (!z.awake && d > 9) continue;
            if (!z.Basic) d *= z.kind == Kind.Kanca && z.Holding ? 0.15f : 0.6f;
            if (z.prey == me) d *= 0.6f;
            if (d < best && Layers.Clear(me.Eye, z.AimPoint)) { best = d; found = z; }
        }
        if (found != target)
        {
            react = Random.Range(0.12f, 0.35f);
            aimX = Random.Range(-2.5f, 2.5f);
            aimY = Random.Range(-1.6f, 1.6f);
        }
        target = found;
    }

    void LookAt(ref Cmd c, Vector3 p, float dt, float rate)
    {
        aimX = Mathf.Lerp(aimX, 0, dt * 2.4f);
        aimY = Mathf.Lerp(aimY, 0, dt * 2.4f);
        var e = Quaternion.LookRotation(p - me.Eye).eulerAngles;
        c.yaw = Mathf.LerpAngle(c.yaw, e.y + aimX, 1 - Mathf.Exp(-rate * dt));
        c.pitch = Mathf.Clamp(Mathf.LerpAngle(c.pitch, e.x + aimY, 1 - Mathf.Exp(-rate * dt)), -80, 80);
    }

    void Walk(ref Cmd c, float dt, float stop)
    {
        if (me.life != Life.Up) return;
        repath -= dt;
        if (repath <= 0)
        {
            repath = Random.Range(0.35f, 0.6f);
            if (NavMesh.SamplePosition(me.Position, out var a, 2.5f, NavMesh.AllAreas) && NavMesh.SamplePosition(goal, out var b, 4, NavMesh.AllAreas))
                NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path);
            corner = 1;
        }
        Vector3 to = goal - me.Position;
        to.y = 0;
        if (to.magnitude < stop) return;
        var pts = path.corners;
        if (pts.Length > 1)
        {
            while (corner < pts.Length - 1 && Flat(pts[corner] - me.Position) < 0.6f) corner++;
            to = pts[Mathf.Min(corner, pts.Length - 1)] - me.Position;
            to.y = 0;
        }
        foreach (var o in Survivor.All)
        {
            if (o == me || !o.Alive) continue;
            Vector3 d = me.Position - o.Position;
            d.y = 0;
            if (d.magnitude < 0.9f) to += d.normalized * 0.8f;
        }
        Vector3 l = Quaternion.Euler(0, -c.yaw, 0) * to.normalized;
        c.move = new Vector2(l.x, l.z);
        stuck = Vector3.Distance(last, me.Position) < dt * 0.6f ? stuck + dt : 0;
        last = me.Position;
        if (stuck > 0.7f) { c.jump = true; stuck = 0.3f; }
    }

    static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

    void Teleport(Survivor p)
    {
        if (!NavMesh.SamplePosition(p.Position - Quaternion.Euler(0, p.yaw, 0) * Vector3.forward * 7, out var h, 5, NavMesh.AllAreas)) return;
        me.body.enabled = false;
        me.transform.position = h.position + Vector3.up * 0.1f;
        me.body.enabled = true;
    }
}
