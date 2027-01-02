// SAH-8 Tur and Mi-24: the long wire aerials run from the roof to the tips of the tailplane. When the tailplane half, the boom or the roof piece with the mast is shot off,
// the wire on that side goes too instead of hanging in the air. Looks only, runs on every player's own machine. The Mi-8MT has no long wires.
// The pieces HS_wire_L, _R (and _M = the cross wires of the Mi-24) come from FlightTrio/split_wires.py and hang on tail_F.
using System; using HarmonyLib; using UnityEngine;
public static class HipWire
{
    static BepInEx.Logging.ManualLogSource Log;
    public static void On(Harmony h, BepInEx.Logging.ManualLogSource log)
    {
        Log = log; var a = AccessTools.Method(typeof(UnitPart), "Break"); var b = AccessTools.Method(typeof(UnitPart), "UnitPart_OnParentDetach"); if (a == null || b == null) { log.LogWarning("the game has changed: the wire aerials stay"); return; }
        var m = new HarmonyMethod(typeof(HipWire), nameof(Off)); h.Patch(a, postfix: m); h.Patch(b, postfix: m);
    }
    static void Off(UnitPart __instance)
    {
        try
        {
            var a = __instance.parentUnit as Aircraft; if (a == null || a.definition == null) return; string k = a.definition.jsonKey; if (k != "HS8G" && k != "HS24P") return;
            string n = __instance.name, mast = k == "HS8G" ? "c4_" : "weaponbay_"; bool all = n == "tail_F" || n == "tail_R", l = all || n == "elevator_L" || n == mast + "L", r = all || n == "elevator_R" || n == mast + "R"; if (!l && !r) return;
            foreach (var p in a.partLookup) if (p != null && p.name == "tail_F") foreach (var q in p.GetComponentsInChildren<MeshRenderer>(true))
                if (q.name.StartsWith("HS_wire_") && (q.name[8] == 'L' ? l : q.name[8] == 'R' ? r : true)) q.gameObject.SetActive(false); // the cross wires need both
        }
        catch (Exception e) { Log.LogWarning("wire aerials: " + e.Message); }
    }
}
