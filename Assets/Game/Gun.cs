using UnityEngine;

public class Gun
{
    class Part
    {
        public Transform t;
        public Vector3 rest;
        public Quaternion turn;
    }

    readonly Transform root;
    readonly Part slide, mag, pump, can, shell, bolt, cord, slack, bit;

    public Gun(Transform root)
    {
        this.root = root;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            var p = new Part { t = t, rest = t.localPosition, turn = t.localRotation };
            if (t.name == "Slide") slide = p;
            else if (t.name == "Mag") mag = p;
            else if (t.name == "Pump") pump = p;
            else if (t.name == "Can") can = p;
            else if (t.name == "Shell") shell = p;
            else if (t.name == "Bolt") bolt = p;
            else if (t.name == "String") cord = p;
            else if (t.name == "Slack") slack = p;
            else if (t.name == "Bit") bit = p;
        }
        Show(can, false);
        Show(shell, false);
        Show(slack, false);
    }

    static void Show(Part p, bool on)
    {
        if (p != null && p.t.gameObject.activeSelf != on) p.t.gameObject.SetActive(on);
    }

    void Shift(Part p, Vector3 by)
    {
        if (p != null) p.t.localPosition = p.rest + p.t.parent.InverseTransformVector(root.TransformVector(by));
    }

    public void Tick(Weapon w, Vector3 hand)
    {
        var d = w.def;
        float since = Time.time - w.fired, back = since < 0.022f ? since / 0.022f : Mathf.Clamp01(1 - (since - 0.022f) / 0.05f), rack = Survivor.Pump(w), k = w.Progress;
        bool swap = w.reloading > 0 && !d.perShell;
        if (!d.perShell && w.ammo == 0 && since > 0.02f && !(swap && k > d.cues[3].at)) back = 1;
        if (bit != null) bit.t.localRotation = Quaternion.AngleAxis(w.spin, bit.t.parent.InverseTransformDirection(root.forward)) * bit.turn;
        if (d.sort == Sort.Bolt)
        {
            bool busy = w.reloading > 0, set = !busy && w.ammo > 0, tight = set || busy && k > 0.3f;
            Show(cord, tight);
            Show(slack, !tight);
            Show(bolt, set || busy && k > d.cues[1].at + 0.06f);
            Shift(bolt, busy && k < d.cues[2].at ? hand - d.well : Vector3.zero);
            return;
        }
        Shift(slide, Vector3.back * (d.sort == Sort.Long ? rack / 0.1f * d.travel : d.perShell ? rack : back * d.travel));
        Shift(pump, Vector3.back * rack);
        Show(can, w.quiet);
        if (mag != null)
        {
            bool held = swap && k > d.cues[0].at && k < d.cues[2].at;
            Shift(mag, held ? hand - d.well : Vector3.zero);
        }
        if (shell == null) return;
        bool load = w.reloading > 0 && d.perShell && k > 0.12f && k < d.cues[0].at + 0.05f;
        Show(shell, load);
        if (!load) return;
        shell.t.localRotation = Quaternion.Inverse(shell.t.parent.rotation) * root.rotation * Quaternion.Euler(86, 0, 0) * Quaternion.Inverse(root.rotation) * shell.t.parent.rotation * shell.turn;
        shell.t.localPosition = shell.t.parent.InverseTransformPoint(root.TransformPoint(hand + new Vector3(0.012f, 0.03f, 0.035f)));
    }
}
