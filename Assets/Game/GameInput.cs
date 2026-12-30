using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public struct Cmd
{
    public Vector2 move;
    public float yaw, pitch;
    public bool fire, fireDown, reload, shove, jump, crouch, walk, use, useDown, heal, light, next, sprint, aim, mute;
    public int slot;
}

public static class GameInput
{
    public static float sensitivity = 0.09f, zoom = 1;
    static bool dimmed, crouchOn, runOn, aimOn;

    public static void Dim(float by)
    {
        Game.Torch = Mathf.Clamp(Game.Torch + by, 0.05f, 1);
        PlayerPrefs.SetFloat("torch", Game.Torch);
        Hud.TorchTime = 1.6f;
    }

    public static bool Escape
    {
        get
        {
#if ENABLE_INPUT_SYSTEM
            if (Keys.Quiet) return false;
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }

    public static void Read(Survivor me, ref Cmd c)
    {
        c.slot = 0;
        if (Game.Overlay)
        {
            c = new Cmd { yaw = c.yaw, pitch = c.pitch };
            return;
        }
#if ENABLE_INPUT_SYSTEM
        var m = Mouse.current; var g = Gamepad.current;
        c.move = Vector2.zero;
        c.fire = c.fireDown = c.reload = c.shove = c.jump = c.crouch = c.walk = c.use = c.useDown = c.heal = c.light = c.next = c.sprint = c.aim = c.mute = false;
        float sens = sensitivity * zoom;
        bool pad = g != null && g.dpad.left.isPressed, talk = pad || Keys.Held(Act.Talk), blade = me.Active.def.blade;
        Talk.Input(me, talk, pad ? g.rightStick.ReadValue() : m != null ? m.delta.ReadValue() / 150 : Vector2.zero, pad);
        c.move = new Vector2((Keys.Held(Act.Right) ? 1 : 0) - (Keys.Held(Act.Left) ? 1 : 0), (Keys.Held(Act.Fwd) ? 1 : 0) - (Keys.Held(Act.Back) ? 1 : 0));
        if (Keys.Down(Act.Crouch)) crouchOn = !crouchOn;
        if (Keys.Down(Act.Run)) runOn = !runOn;
        if (Keys.Down(Act.Aim)) aimOn = !aimOn;
        if (c.move.y < 0.45f) runOn = Keys.Held(Act.Run) && runOn;
        if (blade || me.life != Life.Up) aimOn = false;
        c.crouch = Keys.holdCrouch ? Keys.Held(Act.Crouch) : crouchOn;
        c.sprint = Keys.holdRun ? Keys.Held(Act.Run) : runOn;
        c.walk = Keys.Held(Act.Walk);
        c.reload = Keys.Down(Act.Reload);
        c.jump = Keys.Down(Act.Jump);
        c.mute = Keys.Down(Act.Mute);
        c.shove = Keys.Down(Act.Shove);
        c.use = Keys.Held(Act.Use);
        c.useDown = Keys.Down(Act.Use);
        c.heal = Keys.Held(Act.Heal);
        if (Keys.Down(Act.Torch)) dimmed = false;
        c.light = Keys.Up(Act.Torch) && !dimmed;
        c.next = Keys.Down(Act.Next);
        c.slot = Keys.Down(Act.Gun) ? 1 : Keys.Down(Act.Pistol) ? 2 : Keys.Down(Act.Bomb) ? 3 : Keys.Down(Act.Blade) ? 4 : 0;
        if (!Talk.Open)
        {
            c.fireDown = Keys.Down(blade ? Act.Slash : Act.Fire);
            c.fire = c.fireDown || Keys.Held(blade ? Act.Slash : Act.Fire);
        }
        c.aim = blade ? Keys.Held(Act.Heavy) || Keys.Down(Act.Heavy) : Keys.holdAim ? Keys.Held(Act.Aim) : aimOn;
        if (m != null)
        {
            var d = Talk.Open ? Vector2.zero : m.delta.ReadValue() * sens;
            c.yaw += d.x;
            c.pitch -= d.y;
            float wheel = m.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f && Keys.Held(Act.Torch)) { dimmed = true; Dim(Mathf.Sign(wheel) * 0.1f); }
        }
        if (g != null)
        {
            var l = g.leftStick.ReadValue(); var r = Talk.Open ? Vector2.zero : g.rightStick.ReadValue();
            if (l.sqrMagnitude > 0.03f) c.move = l;
            c.yaw += r.x * Mathf.Abs(r.x) * 210 * zoom * Time.deltaTime;
            c.pitch -= r.y * Mathf.Abs(r.y) * 140 * zoom * Time.deltaTime;
            c.fire |= g.rightTrigger.isPressed;
            c.fireDown |= g.rightTrigger.wasPressedThisFrame;
            c.aim |= g.leftTrigger.isPressed;
            c.shove |= g.leftShoulder.wasPressedThisFrame;
            c.sprint |= g.leftStickButton.isPressed;
            c.mute |= g.dpad.right.wasPressedThisFrame;
            c.reload |= g.buttonWest.wasPressedThisFrame;
            c.jump |= g.buttonSouth.wasPressedThisFrame;
            c.crouch |= g.buttonEast.isPressed;
            c.use |= g.rightShoulder.isPressed;
            c.useDown |= g.rightShoulder.wasPressedThisFrame;
            c.heal |= g.dpad.down.isPressed;
            c.light |= g.dpad.up.wasPressedThisFrame;
            c.next |= g.buttonNorth.wasPressedThisFrame;
        }
#else
        c.move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        var look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
        Talk.Input(me, Input.GetKey(KeyCode.X), look / 8, false);
        if (Talk.Open) look = Vector2.zero;
        c.yaw += look.x * sensitivity * zoom * 20;
        c.pitch -= look.y * sensitivity * zoom * 20;
        c.fire = Input.GetMouseButton(0) && !Talk.Open;
        c.fireDown = Input.GetMouseButtonDown(0) && !Talk.Open;
        c.shove = Input.GetMouseButtonDown(2) || Input.GetKeyDown(KeyCode.V);
        c.aim = Input.GetMouseButton(1);
        c.mute = Input.GetKeyDown(KeyCode.T);
        c.reload = Input.GetKeyDown(KeyCode.R);
        c.jump = Input.GetKeyDown(KeyCode.Space);
        c.crouch = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
        c.sprint = Input.GetKey(KeyCode.LeftShift);
        c.walk = Input.GetKey(KeyCode.LeftAlt);
        c.use = Input.GetKey(KeyCode.E);
        c.useDown = Input.GetKeyDown(KeyCode.E);
        c.heal = Input.GetKey(KeyCode.H);
        c.light = Input.GetKeyDown(KeyCode.F);
        c.next = Input.GetKeyDown(KeyCode.Q) || Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f;
        if (Input.GetKeyDown(KeyCode.Alpha1)) c.slot = 1;
        if (Input.GetKeyDown(KeyCode.Alpha2)) c.slot = 2;
        if (Input.GetKeyDown(KeyCode.Alpha3)) c.slot = 3;
        if (Input.GetKeyDown(KeyCode.Alpha4)) c.slot = 4;
#endif
#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
        for (int i = 0; i < WeaponDef.Rare.Length && Keyboard.current != null; i++)
            if (Keyboard.current[Key.F1 + i].wasPressedThisFrame && Bank.Has(WeaponDef.Rare[i].model))
            {
                Special.Hush(me.primary);
                me.primary = new Weapon(WeaponDef.Rare[i]);
                me.usePistol = me.useBlade = false;
                me.Equip();
            }
#endif
        c.pitch = Mathf.Clamp(c.pitch, -85, 85);
        if (c.move.sqrMagnitude > 1) c.move.Normalize();
    }
}
