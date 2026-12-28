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
    public static bool shoveOnRight;
    static bool dimmed;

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
            var k = Keyboard.current; var g = Gamepad.current;
            return (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }
    }

    public static void Read(ref Cmd c)
    {
        c.slot = 0;
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current;
        c.move = Vector2.zero;
        c.fire = c.fireDown = c.reload = c.shove = c.jump = c.crouch = c.walk = c.use = c.useDown = c.heal = c.light = c.next = c.sprint = c.aim = c.mute = false;
        float sens = sensitivity * zoom;
        if (k != null)
        {
            c.move = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
            c.reload = k.rKey.wasPressedThisFrame;
            c.jump = k.spaceKey.wasPressedThisFrame;
            c.crouch = k.leftCtrlKey.isPressed || k.cKey.isPressed;
            c.sprint = k.leftShiftKey.isPressed;
            c.walk = k.leftAltKey.isPressed;
            c.mute = k.tKey.wasPressedThisFrame;
            c.shove = k.vKey.wasPressedThisFrame;
            c.use = k.eKey.isPressed;
            c.useDown = k.eKey.wasPressedThisFrame;
            c.heal = k.hKey.isPressed;
            if (k.fKey.wasPressedThisFrame) dimmed = false;
            c.light = k.fKey.wasReleasedThisFrame && !dimmed;
            c.next = k.qKey.wasPressedThisFrame;
            if (k.digit1Key.wasPressedThisFrame) c.slot = 1;
            if (k.digit2Key.wasPressedThisFrame) c.slot = 2;
            if (k.digit3Key.wasPressedThisFrame) c.slot = 3;
            if (k.digit4Key.wasPressedThisFrame) c.slot = 4;
        }
        if (m != null)
        {
            var d = m.delta.ReadValue() * sens;
            c.yaw += d.x;
            c.pitch -= d.y;
            c.fire = m.leftButton.isPressed;
            c.fireDown = m.leftButton.wasPressedThisFrame;
            var push = shoveOnRight ? m.rightButton : m.middleButton;
            var look = shoveOnRight ? m.middleButton : m.rightButton;
            c.shove |= push.wasPressedThisFrame;
            c.aim = look.isPressed;
            float wheel = m.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f)
            {
                if (k != null && k.fKey.isPressed) { dimmed = true; Dim(Mathf.Sign(wheel) * 0.1f); }
                else c.next = true;
            }
        }
        if (g != null)
        {
            var l = g.leftStick.ReadValue(); var r = g.rightStick.ReadValue();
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
        c.yaw += Input.GetAxisRaw("Mouse X") * sensitivity * zoom * 20;
        c.pitch -= Input.GetAxisRaw("Mouse Y") * sensitivity * zoom * 20;
        c.fire = Input.GetMouseButton(0);
        c.fireDown = Input.GetMouseButtonDown(0);
        c.shove = Input.GetMouseButtonDown(shoveOnRight ? 1 : 2) || Input.GetKeyDown(KeyCode.V);
        c.aim = Input.GetMouseButton(shoveOnRight ? 2 : 1);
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
        c.pitch = Mathf.Clamp(c.pitch, -85, 85);
        if (c.move.sqrMagnitude > 1) c.move.Normalize();
    }
}
