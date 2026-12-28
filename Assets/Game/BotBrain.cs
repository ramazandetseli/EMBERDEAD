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
        else if (player != null && player.Alive && !player.Equals(me))
        {
            float a = player.yaw + 150 + me.id * 40;
            Vector3 spot = player.Position + Quaternion.Euler(0, a, 0) * Vector3.forward * 2.8f;
            float far = Vector3.Distance(player.Position, me.Position);
            if (far > 45) { Teleport(player); return; }
            if (Vector3.Distance(spot, goal) > 1.5f && far > 3.6f) goal = spot;
            Walk(ref c, dt, far > 5 ? 0.8f : 1.6f);
            bool quiet = target == null && !Director.Danger;
            if (far < 9 && quiet) { c.crouch = player.crouching; c.walk = player.cmd.walk || !player.moving; }
            if (far > 8.5f || (player.sprinting && far > 4)) c.sprint = target == null;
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
        else
        {
            Vector3 look = c.move.sqrMagnitude > 0.1f ? me.Eye + (goal - me.Position).normalized * 6 : player != null ? player.Eye + Quaternion.Euler(0, player.yaw + Mathf.Sin(Time.time * 0.4f + side) * 70, 0) * Vector3.forward * 12 : me.Eye + me.AimDir;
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
