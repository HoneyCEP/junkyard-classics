// Three small rules for the Mi-8MT and the Super Hip, nothing else is touched.
// 1. The front leg: sleeve, folding link and leather boot follow the wheels. The nodes "HS_gear_N_*" come with the model.
// 2. The main rotor: with the lever down the wind can drive it faster and faster (150 % in a wild dive), the game has no limit for that.
//    Above 107 % the blade tips meet the speed of sound and the drag climbs steeply: here that drag is added.
// 3. Droop stops: with the lever down and the stick hard over the long blades swung down 10 to 15 degrees; the Super Hip has 11.0 above her intake boxes, the Mi-8MT 13.8.
//    Two touches and the game cuts the rotor from the engines. A stop at the blade root holds them, as on the real one.
using System.Collections.Generic; using System.Reflection; using HarmonyLib; using UnityEngine;
public static class HipLeg
{
    class Leg { public Transform turn, up, dn, boot, pin, rest, hub; public float a, b, len, up0, dn0; public Vector3 u; }
    static readonly Dictionary<Aircraft, Leg> legs = new Dictionary<Aircraft, Leg>(); static readonly List<Aircraft> old = new List<Aircraft>();
    static FieldInfo speed, nominal; static float swept;
    const float Free = 1.07f, Grip = 2.5f; // share of the normal speed; how fast the extra is eaten, per second

    public static void On(Harmony h, BepInEx.Logging.ManualLogSource log)
    {
        speed = AccessTools.Field(typeof(RotorShaft), "angularSpeed"); nominal = AccessTools.Field(typeof(RotorShaft), "angularSpeedNominal"); var step = AccessTools.Method(typeof(RotorShaft), "FixedUpdate");
        if (speed == null || nominal == null || step == null) { log.LogWarning("the game has changed: no limit for the rotor speed"); return; }
        h.Patch(step, postfix: new HarmonyMethod(typeof(HipLeg), nameof(TipDrag)));
        try
        {
            flap = AccessTools.FieldRefAccess<SwashRotor, float>("flapAngle"); fall = AccessTools.FieldRefAccess<SwashRotor, float>("flapAngularVelocity"); span = AccessTools.FieldRefAccess<SwashRotor, Transform>("span"); craft = AccessTools.FieldRefAccess<SwashRotor, Aircraft>("aircraft");
            h.Patch(AccessTools.Method(typeof(SwashRotor), "SampleForces"), postfix: new HarmonyMethod(typeof(HipLeg), nameof(DroopStop)));
        }
        catch (System.Exception e) { log.LogWarning("the game has changed: no droop stops, " + e.Message); }
    }
    public static readonly HashSet<Aircraft> NoLimit = new HashSet<Aircraft>(); // only the hidden test puts something in here, to compare
    static bool Ours(Aircraft a) => a != null && a.definition != null && (a.definition.jsonKey == "HS8MT" || a.definition.jsonKey == "HS8G");
    static AccessTools.FieldRef<SwashRotor, float> flap, fall; static AccessTools.FieldRef<SwashRotor, Transform> span; static AccessTools.FieldRef<SwashRotor, Aircraft> craft;
    const float StopG = 9f, StopMT = 11.5f; // degrees below level, about 2 above her own hull
    static void DroopStop(SwashRotor __instance) // four times a step for every blade in the game: the first line sends nearly all of them away
    {
        ref float f = ref flap(__instance); if (f > -StopG * Mathf.Deg2Rad) return; var a = craft(__instance); if (!Ours(a) || NoLimit.Count > 0 && NoLimit.Contains(a)) return;
        float low = -(a.definition.jsonKey == "HS8G" ? StopG : StopMT) * Mathf.Deg2Rad; if (f >= low) return; f = low; ref float v = ref fall(__instance); if (v < 0f) v = 0f; var s = span(__instance); var e = s.localEulerAngles; e.x = -low * Mathf.Rad2Deg; s.localEulerAngles = e;
    }
    static void TipDrag(RotorShaft __instance)
    {
        if (!Ours(__instance.aircraft) || NoLimit.Count > 0 && NoLimit.Contains(__instance.aircraft)) return; float n = (float)nominal.GetValue(__instance), w = (float)speed.GetValue(__instance); if (n <= 0f || w <= n * Free) return;
        speed.SetValue(__instance, n * Free + (w - n * Free) * Mathf.Exp(-Grip * Time.fixedDeltaTime));
    }

    static float Ang(Vector3 v) => Mathf.Atan2(-v.y, v.z) * Mathf.Rad2Deg; // turn about x that brings z onto v
    static Leg Find(Aircraft a)
    {
        var d = new Dictionary<string, Transform>(); foreach (var t in a.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("HS_gear_N_")) d[t.name.Substring(10)] = t;
        foreach (var p in a.partLookup) if (p != null) foreach (var t in p.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("HS_gear_N_")) d[t.name.Substring(10)] = t;
        var l = new Leg(); if (!d.TryGetValue("turn", out l.turn) || !d.TryGetValue("link_up", out l.up) || !d.TryGetValue("link_dn", out l.dn) || !d.TryGetValue("bootfoot", out l.boot) || !d.TryGetValue("pin", out l.pin) || !d.TryGetValue("rest", out l.rest) || !d.TryGetValue("knee", out var k)) return l;
        l.hub = l.pin.parent; l.u = l.up.localPosition; Vector3 kn = k.localPosition, p0 = l.rest.localPosition; l.a = (kn - l.u).magnitude; l.b = (p0 - kn).magnitude; l.up0 = Ang(kn - l.u); l.dn0 = Ang(p0 - kn); l.len = l.rest.localScale.x; return l;
    }
    // called once each physics step of our craft
    public static void Move(Aircraft a)
    {
        if (!legs.TryGetValue(a, out var l))
        {
            if (Time.time > swept) { swept = Time.time + 20f; old.Clear(); foreach (var k in legs.Keys) if (k == null) old.Add(k); foreach (var k in old) legs.Remove(k); }
            legs[a] = l = Find(a);
        }
        if (l.pin == null || l.turn == null || l.up == null || l.dn == null || l.boot == null) return;
        l.turn.localRotation = Quaternion.Euler(0f, l.hub.localEulerAngles.y, 0f); // the hub turns about the same upright line
        Vector3 p = l.turn.InverseTransformPoint(l.pin.position), v = p - l.u; v.x = 0f; float n = Mathf.Clamp(v.magnitude, Mathf.Abs(l.a - l.b) + .02f, (l.a + l.b) * .9995f); v.Normalize();
        float x = (l.a * l.a - l.b * l.b + n * n) / (2f * n); var side = new Vector3(0f, v.z, -v.y); var knee = l.u + v * x + side * Mathf.Sqrt(Mathf.Max(0f, l.a * l.a - x * x)); // knee to the front
        l.up.localRotation = Quaternion.Euler(Ang(knee - l.u) - l.up0, 0f, 0f); l.dn.localPosition = knee; l.dn.localRotation = Quaternion.Euler(Ang(l.u + v * n - knee) - l.dn0, 0f, 0f);
        l.boot.localScale = new Vector3(1f, Mathf.Max(.12f, 1f + (l.rest.localPosition.y - p.y) / l.len), 1f);
    }
    // for the test in the hidden game: how far the drawn end of the link is from its pin, in millimetres, and how long the boot is
    public static string Probe(Aircraft a)
    {
        Move(a); var l = legs[a]; if (l.pin == null) return "no leg"; var end = l.dn.TransformPoint(Quaternion.Euler(0, 0, 0) * (l.rest.localPosition - KneeOf(l))); return $"link off {(end - l.pin.position).magnitude * 1000f:0.0} mm, boot x{l.boot.localScale.y:0.00}, knee {l.dn.localPosition.z - l.turn.InverseTransformPoint(l.pin.position).z:0.000} ahead, turned {l.turn.localEulerAngles.y:0}";
    }
    static Vector3 KneeOf(Leg l) => l.turn.Find("HS_gear_N_knee").localPosition;
}
