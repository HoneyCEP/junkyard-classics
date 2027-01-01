// Mi-24: the four halves of its cabin doors, and what stands in the cabin. The places are built by mi24p/ed_unity24.py (HS_hinge_door_*, HS_cabin_at, HS_door_gun_*).
// Standing still on the ground they open; before moving off they shut. With gunners on board the upper halves stay open in flight. Everything is worked out on each machine from speed and height, nothing is sent.
using System; using System.Collections.Generic; using HarmonyLib; using UnityEngine;
public class HindDoors : MonoBehaviour
{
    static BepInEx.Logging.ManualLogSource Log; const float Up = 99, Low = -146; // degrees, right side
    Aircraft a; readonly Transform[] up = new Transform[2], low = new Transform[2]; readonly List<Renderer> stays = new List<Renderer>(); Renderer bench; string cabin, guns; float u, l, still; bool moved = true, first = true;
    public static void On(Harmony h, BepInEx.Logging.ManualLogSource log)
    {
        Log = log; var show = AccessTools.Method(typeof(Hardpoint), "ShowPylon", new[] { typeof(bool) }); if (show == null) { log.LogWarning("the game has changed: the Mi-24's cabin doors stay shut"); return; }
        h.Patch(show, postfix: new HarmonyMethod(typeof(HindDoors), nameof(Shown)));
        var pick = AccessTools.Method(typeof(WeaponManager), "SelectAIAircraftWeapons"); if (pick != null) h.Patch(pick, postfix: new HarmonyMethod(typeof(HindDoors), nameof(ForAI)));
        var turn = AccessTools.Method(typeof(Turret), "FixedUpdate"); if (turn != null) h.Patch(turn, postfix: new HarmonyMethod(typeof(HindDoors), nameof(Idle)));
    }
    // Both door guns are one weapon to the game: when one gunner fires, the other gun fires too unless its safety is on. The game sets that safety only while a turret aims,
    // so a gunner without a target kept it off and sprayed whatever stood in front of the door (parked friends). Door guns of this pack without a target: safety on.
    static void Idle(Turret __instance, Weapon ___aimSafetyWeapon)
    {
        if (__instance.enabled || ___aimSafetyWeapon == null || ___aimSafetyWeapon.Safety) return; var t = __instance.transform;
        for (int i = 0; i < 4 && t != null; i++, t = t.parent) if (t.name.StartsWith("HS") && t.name.Contains("_Door")) { ___aimSafetyWeapon.Safety = true; return; }
    }
    static void Shown(Hardpoint __instance, bool weaponLoaded)
    {
        try
        {
            var t = __instance.transform; if (t == null || (t.name != "HS_cabin_at" && !t.name.StartsWith("HS_door_gun_"))) return; var top = t.parent; if (top == null || top.Find("HS_hinge_door_R_up") == null) return; // only the Mi-24 has these hinges
            if (!top.TryGetComponent<HindDoors>(out var d)) { d = top.gameObject.AddComponent<HindDoors>(); d.Begin(top); }
            var m = __instance.GetMount(); var w = weaponLoaded ? m.WeaponMount : null; var k = w == null ? null : w.jsonKey; if (t.name == "HS_cabin_at") d.cabin = k; else d.guns = k; if (d.bench != null) d.bench.enabled = d.guns == null && (d.cabin == null || d.cabin.EndsWith("_Squads"));
        }
        catch (Exception e) { Log.LogWarning("cabin: " + e.Message); }
    }
    // computer pilots fill every slot without looking which ones shut each other out: soldiers in one flight of three, gunners in another, never both
    static void ForAI(NuclearOption.SavedMission.Loadout __result)
    {
        var m = __result?.mounts; if (m == null) return; int c = -1, g = -1; for (int i = 0; i < m.Count; i++) { var k = m[i].WeaponMount == null ? null : m[i].WeaponMount.jsonKey; if (k == null) continue; if (k == "HS24P_Squads" || k == "HS24P_RearmKit") c = i; else if (k == "HS24P_DoorNSV" || k == "HS24P_DoorYak") g = i; }
        float r = UnityEngine.Random.value; if (c >= 0 && (r > .34f || m[c].WeaponMount.jsonKey != "HS24P_Squads")) { m[c] = NuclearOption.SavedMission.Loadout.Mount.Empty; c = -1; } if (g >= 0 && (c >= 0 || r > .67f)) m[g] = NuclearOption.SavedMission.Loadout.Mount.Empty;
    }
    void Begin(Transform top)
    {
        a = top.GetComponent<Aircraft>(); for (int i = 0; i < 2; i++) { var s = i == 0 ? "R" : "L"; up[i] = top.Find("HS_hinge_door_" + s + "_up"); low[i] = top.Find("HS_hinge_door_" + s + "_low"); var o = top.Find("HS_cab_stay_" + s); if (o != null) { var r = o.GetComponent<Renderer>(); if (r != null) stays.Add(r); } }
        var b = top.Find("HS_cab_bench"); if (b != null) bench = b.GetComponent<Renderer>();
    }
    void Update()
    {
        if (a == null || a.disabled) return; bool stands = a.speed < 1.5f && a.radarAlt < 1f; still = stands ? still + Time.deltaTime : 0; bool open = still > 2, gun = guns != null; if (first) { first = false; if (gun) u = 1; }
        float dt = Time.deltaTime, u0 = u, l0 = l; if (open) { u = Mathf.MoveTowards(u, 1, dt / 1.8f); if (u > .4f) l = Mathf.MoveTowards(l, 1, dt / 2.2f); } else { l = Mathf.MoveTowards(l, 0, dt / 1.6f); if (l < .5f) u = Mathf.MoveTowards(u, gun ? 1 : 0, dt / 1.5f); }
        if (u == u0 && l == l0 && !moved) return; moved = false; float x = Mathf.SmoothStep(0, 1, u), y = Mathf.SmoothStep(0, 1, l);
        for (int i = 0; i < 2; i++) { int s = i == 0 ? 1 : -1; if (up[i] != null) up[i].localRotation = Quaternion.Euler(0, 0, s * Up * x); if (low[i] != null) low[i].localRotation = Quaternion.Euler(0, 0, s * Low * y); }
        foreach (var r in stays) if (r != null) r.enabled = u >= 1 && l >= 1;
    }
    public static string Probe(Unit q) { var d = q == null ? null : q.GetComponent<HindDoors>(); return d == null ? "none" : $"up={d.u:F2} low={d.l:F2} cabin={d.cabin ?? "-"} guns={d.guns ?? "-"} bench={(d.bench != null && d.bench.enabled)} turn={(d.up[0] == null ? -1 : d.up[0].localEulerAngles.z):F0}/{(d.low[0] == null ? -1 : d.low[0].localEulerAngles.z):F0}"; }
}
