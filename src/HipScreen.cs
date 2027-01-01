// The power needles on the cockpit screen: the scale was the stock gunship's 1500 kW. The turbines of the Mi-24 and Mi-8MT give 2200, the Tur's 2750, so the needles ran past the end.
using System;
using HarmonyLib;
using UnityEngine;

static class HipScreen
{
    static BepInEx.Logging.ManualLogSource log;
    internal static void Start(Harmony h, BepInEx.Logging.ManualLogSource l)
    {
        log = l; var m = AccessTools.Method(typeof(EngineTelemetry), "Start"); if (m == null) { l.LogWarning("the game has changed: power needles keep the small scale"); return; }
        h.Patch(m, postfix: new HarmonyMethod(typeof(HipScreen), nameof(FullScale)));
    }
    static void FullScale(EngineTelemetry __instance, Aircraft ___aircraft, IEngine ___engineInterface)
    {
        try
        {
            if (___aircraft == null || ___aircraft.definition == null || !(___engineInterface is IPowerSource p)) return; var k = ___aircraft.definition.jsonKey; if (k != "HS24P" && k != "HS8MT" && k != "HS8G") return;
            var g = AccessTools.Field(typeof(EngineTelemetry), "thrustGauge").GetValue(__instance); var f = AccessTools.Field(g.GetType(), "maxValue"); float most = p.GetMaxPower() * .001f; if (most > (float)f.GetValue(g)) f.SetValue(g, most);
        }
        catch (Exception e) { log.LogWarning("power needles: " + e.Message); }
    }
}
