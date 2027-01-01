// Field rearm kit in the cabin: land, stand still for a minute, and the helicopter's own weapons are filled up from the cases on board. Works for every craft of this pack whose cabin mount key ends in "_RearmKit".
// The game itself does the rearming and the payment (Rearmer.ProcessRearmRequest); it only never lets a unit rearm itself. That is the one thing changed here. Decided on the server; the text and the weight on every machine.
using System; using System.Collections.Generic; using System.Linq; using HarmonyLib; using NuclearOption.SavedMission; using UnityEngine;
public class HipKit : MonoBehaviour
{
    public const float Wait = 60; const string Node = "HS_rearm_kit";
    static readonly Dictionary<Unit, HipKit> all = new Dictionary<Unit, HipKit>(); static BepInEx.Logging.ManualLogSource Log;
    Aircraft a; Hardpoint point; Rearmer store; float Load = 1500, left, since = -1, tried = -1; bool told;
    public static void On(Harmony h, BepInEx.Logging.ManualLogSource log)
    {
        Log = log; var cap = AccessTools.GetDeclaredMethods(typeof(Unit)).FirstOrDefault(m => m.Name.StartsWith("UserCode_RpcUpdateRearmerCapacity")); var ask = AccessTools.Method(typeof(RearmMissionController), "TryGetRearmer"); var reg = AccessTools.Method(typeof(RearmMissionController), "RegisterRearmer"); var hang = AccessTools.Method(typeof(Hardpoint), "SpawnMount");
        if (cap == null || ask == null || reg == null || hang == null) { log.LogWarning("the game has changed: the rearm kit has no effect"); return; }
        h.Patch(reg, prefix: M(nameof(Private))); h.Patch(cap, postfix: M(nameof(Used))); h.Patch(ask, postfix: M(nameof(Ask))); h.Patch(hang, postfix: M(nameof(Hung)));
    }
    static HarmonyMethod M(string n) => new HarmonyMethod(typeof(HipKit), n);
    static bool Private(Rearmer rearmer) => rearmer == null || rearmer.name != Node; // not a supply point for others, not on the map
    static void Hung(Hardpoint __instance, Aircraft aircraft, Loadout.Mount mount, GameObject __result)
    {
        try { var w = mount.WeaponMount; if (__result == null || aircraft == null || w == null || w.jsonKey == null || !w.jsonKey.StartsWith("HS") || !w.jsonKey.EndsWith("_RearmKit")) return; var k = __result.AddComponent<HipKit>(); k.a = aircraft; k.point = __instance; k.left = k.Load = Mathf.Max(100, w.emptyMass - 100); k.Begin(); // the mount weighs 100 kg more than what is in the cases
              }
        catch (Exception e) { Log.LogWarning("rearm kit: " + e.Message); }
    }
    void Begin()
    {
        var g = new GameObject(Node); g.SetActive(false); g.transform.SetParent(transform, false); store = g.AddComponent<Rearmer>(); store.attachedUnit = a; store.Range = 0; store.Capacity = Load; AccessTools.Field(typeof(Rearmer), "accessTransform").SetValue(store, transform); g.SetActive(true); all[a] = this;
    }
    bool Stands => a != null && !a.disabled && a.HasRequestedRearm && a.radarAlt <= 1f && a.speed <= 1f && point != null && point.part != null && !point.part.IsDetached();
    void Update()
    {
        if (a == null) return; if (!Stands) { if (since >= 0 && told && left > 1) Say("REARMING STOPPED"); since = -1; told = false; return; }
        if (since < 0) since = Time.time; if (told || Time.time - since < 3) return; told = true; Say(left > 1 ? $"REARMING FROM THE KIT, {Wait:0} s, DO NOT MOVE" : "REARM KIT IS EMPTY");
    }
    void Say(string s) { if (GameManager.IsLocalAircraft(a)) SceneSingleton<AircraftActionsReport>.i?.ReportText(s, 6f); }
    // server: the game asks every 5 seconds for somebody who can rearm this unit
    static void Ask(ref bool __result, Unit requestingUnit, ref Rearmer bestRearmer)
    {
        if (requestingUnit == null || !all.TryGetValue(requestingUnit, out var k)) return; if (k == null) { all.Remove(requestingUnit); return; }
        if (__result) { if (k.left < k.Load) requestingUnit.RpcUpdateRearmerCapacity(k.Load); return; } // a real supply point fills the kit up as well
        if (!k.Stands || k.left <= 1 || k.since < 0 || Time.time - k.since < Wait || k.tried == k.left) return; k.since = Time.time; k.tried = k.left; // the last try took nothing out: what is left is too little for what is missing
        bestRearmer = k.store; __result = true;
    }
    // every machine: what is left in the kit, and its weight
    static void Used(Unit __instance, float capacity)
    {
        if (!all.TryGetValue(__instance, out var k) || k == null) return; float d = Mathf.Clamp(capacity, 0, k.Load) - k.left; k.left += d; if (k.store != null) k.store.Capacity = k.left; if (k.point != null && k.point.part != null) k.point.ModifyMass(d);
        k.since = Time.time; if (d < 0) k.Say($"KIT HAS {k.left:0} KG LEFT");
    }
    void OnDestroy() { if (a != null && all.TryGetValue(a, out var k) && k == this) { all.Remove(a); if (point != null && point.part != null && left < Load) point.ModifyMass(Load - left); } } // the game takes the full weight off again
    public static string Probe(Unit u) => all.TryGetValue(u, out var k) && k != null ? $"left={k.left:0} standing={(k.since < 0 ? -1 : Time.time - k.since):0}" : "none";
}
