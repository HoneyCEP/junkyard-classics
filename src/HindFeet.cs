// Mi-24: rudder pedals and the pilot's legs. The game's Cockpit script moves only stick and lever.
// The two pedals (HS_pedal_L, HS_pedal_R) turn about their cross shaft, the right one away from the pilot for a turn to the right; each boot goes along, thigh and shin follow (two links, the knee stays in its plane).
// The legs are held by the HS_pose_ holders made in Unity, so only those are turned. Only looks, only where the game itself moves the stick.
using System; using System.Collections.Generic; using System.Linq; using HarmonyLib; using UnityEngine;
public static class HindFeet
{
    const float Range = 10f, Reach = .092f; // degrees each way; the ball of the foot sits this high over the shaft
    class Leg { public Transform pedal, thigh, shin, foot, bThigh, bShin, bFoot; public float sign; public Quaternion q1, q2; public Vector3 h, k, a; public bool ready; }
    class Man { public Leg[] legs; public float yaw; public int age; }
    static readonly Dictionary<Cockpit, Man> men = new Dictionary<Cockpit, Man>(); static BepInEx.Logging.ManualLogSource Log;
    static AccessTools.FieldRef<Cockpit, ControlInputs> inputs; static AccessTools.FieldRef<Cockpit, Aircraft> craft;
    public static void On(Harmony h, BepInEx.Logging.ManualLogSource log)
    {
        Log = log; inputs = AccessTools.FieldRefAccess<Cockpit, ControlInputs>("inputs"); craft = AccessTools.FieldRefAccess<Cockpit, Aircraft>("aircraft");
        h.Patch(AccessTools.Method(typeof(Cockpit), "Awake"), postfix: new HarmonyMethod(typeof(HindFeet), nameof(Find))); h.Patch(AccessTools.Method(typeof(Cockpit), "Update"), postfix: new HarmonyMethod(typeof(HindFeet), nameof(Turn)));
    }
    static void Find(Cockpit __instance)
    {
        try
        {
            foreach (var k in men.Keys.Where(k => k == null).ToList()) men.Remove(k);
            var a = craft(__instance); if (a == null || a.definition == null || a.definition.jsonKey != "HS24P") return;
            var all = a.GetComponentsInChildren<Transform>(true); var l = new List<Leg>();
            foreach (var s in new[] { "L", "R" })
            {
                var g = new Leg { sign = s == "R" ? 1 : -1, pedal = all.FirstOrDefault(t => t.name == "HS_pedal_" + s), thigh = all.FirstOrDefault(t => t.name == "HS_pose_thigh_" + s), shin = all.FirstOrDefault(t => t.name == "HS_pose_shin_" + s), foot = all.FirstOrDefault(t => t.name == "HS_pose_foot_" + s) };
                if (g.pedal == null) continue; // a package without moving pedals
                if (g.thigh != null) { var arm = g.thigh.parent; var bones = arm.GetComponentsInChildren<Transform>(true); g.bThigh = bones.FirstOrDefault(t => t.name == "thigh_" + s); g.bShin = bones.FirstOrDefault(t => t.name == "shin_" + s); g.bFoot = bones.FirstOrDefault(t => t.name == "foot_" + s); }
                l.Add(g);
            }
            if (l.Count > 0) men[__instance] = new Man { legs = l.ToArray() };
        }
        catch (Exception e) { Log.LogWarning("pedals of the Mi-24: " + e.Message); }
    }
    static void Turn(Cockpit __instance)
    {
        if (!men.TryGetValue(__instance, out var m)) return; var i = inputs(__instance); if (i == null) return;
        try
        {
            m.yaw = Mathf.Lerp(m.yaw, m.age < 30 ? 0 : Mathf.Clamp(i.yaw, -1f, 1f), 1f - Mathf.Exp(-14f * Time.deltaTime)); if (m.age < 30) m.age++; // half a second at rest: the pose of the legs is measured then
            foreach (var g in m.legs)
            {
                if (g.pedal == null) continue; float w = g.sign * m.yaw * Range; g.pedal.localRotation = Quaternion.Euler(w, 0, 0);
                if (g.shin == null || g.bThigh == null || g.bShin == null || g.bFoot == null) continue; var arm = g.thigh.parent;
                if (!g.ready) { if (m.age < 25) continue; g.h = arm.InverseTransformPoint(g.bThigh.position); g.k = arm.InverseTransformPoint(g.bShin.position); g.a = arm.InverseTransformPoint(g.bFoot.position); g.q1 = g.thigh.localRotation; g.q2 = g.shin.localRotation; g.ready = true; }
                var to = g.a + arm.InverseTransformVector(g.pedal.parent.forward * (Reach * Mathf.Sin(w * Mathf.Deg2Rad))); float a = (g.k - g.h).magnitude, b = (g.a - g.k).magnitude; var d = to - g.h; float n = Mathf.Min(d.magnitude, (a + b) * .9995f); if (n < .01f) continue; var u = d.normalized;
                var side = Vector3.ProjectOnPlane(g.k - g.h, u); if (side.sqrMagnitude < 1e-8f) continue; float x = (a * a - b * b + n * n) / (2 * n); var knee = g.h + u * x + side.normalized * Mathf.Sqrt(Mathf.Max(a * a - x * x, 0));
                g.thigh.localRotation = Quaternion.FromToRotation(g.k - g.h, knee - g.h) * g.q1; g.shin.localRotation = Quaternion.FromToRotation(g.a - g.k, g.h + u * n - knee) * g.q2;
            }
        }
        catch (Exception e) { men.Remove(__instance); Log.LogWarning("pedals of the Mi-24 stay still: " + e.Message); }
    }
    // for the hidden test: angle of both pedals and how far each boot has gone along
    public static string Probe(Aircraft a) { foreach (var q in men) if (q.Key != null && craft(q.Key) == a) return string.Join(" ", q.Value.legs.Select(g => $"{(g.sign > 0 ? "R" : "L")} {Mathf.DeltaAngle(0, g.pedal.localEulerAngles.x):F1} deg boot {(g.ready ? 1000 * Vector3.Dot(g.bFoot.position - g.thigh.parent.TransformPoint(g.a), g.pedal.parent.forward) : float.NaN):F0} mm")); return "none"; }
}
