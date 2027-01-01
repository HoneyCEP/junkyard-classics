// Pedals of the two Hips. The game's Cockpit script moves only stick and lever, so the cross bars (HS_feet_L, HS_feet_R) turn here with the rudder input:
// right pedal away from the pilot for a turn to the right. Only looks, only in the aircraft the player sits in: the same place and time as the stick.
using System; using System.Collections.Generic; using HarmonyLib; using UnityEngine;
public static class HipFeet
{
    const float Range = 12f; static readonly Dictionary<Cockpit, Transform[]> bars = new Dictionary<Cockpit, Transform[]>(); static BepInEx.Logging.ManualLogSource Log;
    static readonly AccessTools.FieldRef<Cockpit, ControlInputs> inputs = AccessTools.FieldRefAccess<Cockpit, ControlInputs>("inputs"); static readonly AccessTools.FieldRef<Cockpit, Aircraft> craft = AccessTools.FieldRefAccess<Cockpit, Aircraft>("aircraft");
    public static void On(Harmony h, BepInEx.Logging.ManualLogSource log) { Log = log; h.Patch(AccessTools.Method(typeof(Cockpit), "Awake"), postfix: new HarmonyMethod(typeof(HipFeet), nameof(Find))); h.Patch(AccessTools.Method(typeof(Cockpit), "Update"), postfix: new HarmonyMethod(typeof(HipFeet), nameof(Turn))); }
    static void Find(Cockpit __instance)
    {
        try
        {
            foreach (var k in new List<Cockpit>(bars.Keys)) if (k == null) bars.Remove(k);
            var a = craft(__instance); var n = a == null || a.definition == null ? null : a.definition.jsonKey; if (n != "HS8MT" && n != "HS8G") return;
            var f = new List<Transform>(); foreach (var t in a.GetComponentsInChildren<Transform>(true)) if (t.name == "HS_feet_L" || t.name == "HS_feet_R") f.Add(t); if (f.Count > 0) bars[__instance] = f.ToArray();
        }
        catch (Exception e) { Log.LogWarning("pedals: " + e.Message); }
    }
    static void Turn(Cockpit __instance)
    {
        if (!bars.TryGetValue(__instance, out var f)) return; var i = inputs(__instance); if (i == null) return;
        var r = Quaternion.Euler(0f, -Mathf.Clamp(i.yaw, -1f, 1f) * Range, 0f); foreach (var t in f) if (t != null) t.localRotation = Quaternion.Slerp(t.localRotation, r, 1f - Mathf.Exp(-14f * Time.deltaTime));
    }
}
