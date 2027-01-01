// The Mi-24's wings stand in the rotor's wash: standing still a part of the lift is lost on them, from about 90 km/h on the wash passes behind the wings and the loss is gone.
// So she hovers worse than she flies, as the real one does. Only the machine that computes the flight does this; the others get the result.
using System;
using HarmonyLib;
using UnityEngine;

static class HindFlight
{
    public static float Loss = .12f; const float From = 10f, Gone = 25f; // share of the lift; m/s over the ground
    static BepInEx.Logging.ManualLogSource log; static bool failed;
    internal static void Start(Harmony h, BepInEx.Logging.ManualLogSource l)
    {
        log = l; var m = AccessTools.Method(typeof(RotorShaft), "RotorPhysics"); if (m == null) { l.LogWarning("the game has changed: the Mi-24 hovers as well as the others"); return; }
        h.Patch(m, postfix: new HarmonyMethod(typeof(HindFlight), nameof(Wash)));
    }
    internal static float Share(float speed) => Loss * (1f - Mathf.SmoothStep(0f, 1f, (speed - From) / (Gone - From)));
    static void Wash(RotorShaft __instance, float ___currentThrust, bool ___detached)
    {
        try
        {
            var a = __instance.aircraft; if (failed || ___detached || ___currentThrust <= 0f || a == null || a.remoteSim || a.disabled || a.rb == null || a.definition == null || a.definition.jsonKey != "HS24P") return;
            var v = a.rb.linearVelocity; float s = Share(new Vector2(v.x, v.z).magnitude); if (s > 0f) a.rb.AddForce(-s * ___currentThrust * __instance.transform.up);
        }
        catch (Exception e) { failed = true; log.LogWarning("wash on the wings: " + e.Message); }
    }
}
