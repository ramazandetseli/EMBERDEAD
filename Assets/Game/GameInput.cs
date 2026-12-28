using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public struct Cmd
{
    public Vector2 move;
    public float yaw, pitch;
    public bool fire, fireDown, reload, shove, jump, crouch, walk, use, useDown, heal, light, next;
    public int slot;
}

public static class GameInput
{
    public static float sensitivity = 0.09f;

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
        c.fire = c.fireDown = c.reload = c.shove = c.jump = c.crouch = c.walk = c.use = c.useDown = c.heal = c.light = c.next = false;
        if (k != null)
        {
            c.move = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
            c.reload = k.rKey.wasPressedThisFrame;
            c.jump = k.spaceKey.wasPressedThisFrame;
            c.crouch = k.leftCtrlKey.isPressed || k.cKey.isPressed;
            c.walk = k.leftShiftKey.isPressed;
            c.use = k.eKey.isPressed;
            c.useDown = k.eKey.wasPressedThisFrame;
            c.heal = k.hKey.isPressed;
            c.light = k.fKey.wasPressedThisFrame;
            c.next = k.qKey.wasPressedThisFrame;
            if (k.digit1Key.wasPressedThisFrame) c.slot = 1;
            if (k.digit2Key.wasPressedThisFrame) c.slot = 2;
            if (k.digit3Key.wasPressedThisFrame) c.slot = 3;
        }
        if (m != null)
        {
            var d = m.delta.ReadValue() * sensitivity;
            c.yaw += d.x;
            c.pitch -= d.y;
            c.fire = m.leftButton.isPressed;
            c.fireDown = m.leftButton.wasPressedThisFrame;
            c.shove = m.rightButton.wasPressedThisFrame;
            if (Mathf.Abs(m.scroll.ReadValue().y) > 0.01f) c.next = true;
        }
        if (g != null)
        {
            var l = g.leftStick.ReadValue(); var r = g.rightStick.ReadValue();
            if (l.sqrMagnitude > 0.03f) c.move = l;
            c.yaw += r.x * Mathf.Abs(r.x) * 210 * Time.deltaTime;
            c.pitch -= r.y * Mathf.Abs(r.y) * 140 * Time.deltaTime;
            c.fire |= g.rightTrigger.isPressed;
            c.fireDown |= g.rightTrigger.wasPressedThisFrame;
            c.shove |= g.leftTrigger.wasPressedThisFrame;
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
        c.yaw += Input.GetAxisRaw("Mouse X") * sensitivity * 20;
        c.pitch -= Input.GetAxisRaw("Mouse Y") * sensitivity * 20;
        c.fire = Input.GetMouseButton(0);
        c.fireDown = Input.GetMouseButtonDown(0);
        c.shove = Input.GetMouseButtonDown(1);
        c.reload = Input.GetKeyDown(KeyCode.R);
        c.jump = Input.GetKeyDown(KeyCode.Space);
        c.crouch = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
        c.walk = Input.GetKey(KeyCode.LeftShift);
        c.use = Input.GetKey(KeyCode.E);
        c.useDown = Input.GetKeyDown(KeyCode.E);
        c.heal = Input.GetKey(KeyCode.H);
        c.light = Input.GetKeyDown(KeyCode.F);
        c.next = Input.GetKeyDown(KeyCode.Q) || Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f;
        if (Input.GetKeyDown(KeyCode.Alpha1)) c.slot = 1;
        if (Input.GetKeyDown(KeyCode.Alpha2)) c.slot = 2;
        if (Input.GetKeyDown(KeyCode.Alpha3)) c.slot = 3;
#endif
        c.pitch = Mathf.Clamp(c.pitch, -85, 85);
        if (c.move.sqrMagnitude > 1) c.move.Normalize();
    }
}
