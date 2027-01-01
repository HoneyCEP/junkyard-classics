// Mi-8MT and SAH-8 Tur: the weapon rack on a side is bolted on only when something hangs on that side (a player asked, the user agreed, 1 Jan 2027). Looks only.
// Fired rockets leave the rack where it is: the slot still has its launcher. The jammer kit takes both racks off by itself (HipJam).
using System; using HarmonyLib; using UnityEngine;
public static class HipRack
{
    static BepInEx.Logging.ManualLogSource Log;
    public static void On(Harmony h, BepInEx.Logging.ManualLogSource log)
    {
        Log = log; var put = AccessTools.Method(typeof(HardpointSet), "SpawnMounts"); var off = AccessTools.Method(typeof(HardpointSet), "RemoveMounts"); if (put == null || off == null) { log.LogWarning("the game has changed: the racks stay on"); return; }
        var m = new HarmonyMethod(typeof(HipRack), nameof(Look)); h.Patch(put, postfix: m); h.Patch(off, postfix: m);
    }
    static bool OnRack(Hardpoint p) => p != null && p.part != null && (p.part.name.StartsWith("wing_") || p.part.name.StartsWith("wingtip_"));
    static void Look(HardpointSet __instance)
    {
        try { foreach (var p in __instance.hardpoints) if (OnRack(p)) { var a = p.part.parentUnit as Aircraft; if (a == null) a = p.part.GetComponentInParent<Aircraft>(); if (a != null && a.definition != null && (a.definition.jsonKey == "HS8MT" || a.definition.jsonKey == "HS8G")) Both(a); return; } }
        catch (Exception e) { Log.LogWarning("racks: " + e.Message); }
    }
    public static void Both(Aircraft a) { if (a == null) return; try { Side(a, "_L"); Side(a, "_R"); } catch (Exception e) { Log.LogWarning("racks: " + e.Message); } }
    static void Side(Aircraft a, string s)
    {
        if (a.weaponManager == null || a.weaponManager.hardpointSets == null) return; bool used = false; UnitPart wing = null, tip = null;
        foreach (var q in a.weaponManager.hardpointSets) foreach (var p in q.hardpoints) if (OnRack(p) && p.part.name.EndsWith(s)) { if (p.part.name.StartsWith("wing_")) wing = p.part; else tip = p.part; used |= q.mount.MountType != NuclearOption.SavedMission.MountType.Empty; }
        foreach (var w in new[] { wing, tip }) if (w != null) foreach (var r in w.GetComponentsInChildren<MeshRenderer>(true)) if (r.name.StartsWith("HS_b_wing") && r.enabled != used) r.enabled = used;
    }
    public static string Probe(Aircraft a) { int on = 0, all = 0; foreach (var u in a.partLookup) if (u != null && u.name.StartsWith("wing")) foreach (var r in u.GetComponentsInChildren<MeshRenderer>(true)) if (r.name.StartsWith("HS_b_wing")) { all++; if (r.enabled) on++; } return $"rack pieces {on}/{all} shown"; }
}
