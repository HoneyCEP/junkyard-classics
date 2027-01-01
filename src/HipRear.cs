// Both Hips can leave their rear doors at home (slot "Rear Doors" of the Mi-8MT, "Tail Ramp" of the Super Hip; built by ed_rear.py). The game can only show or hide one piece per slot,
// so this file hides the doors in every detail level and leaves them standing open and silent: soldiers, cargo and mines then never wait for them.
// Worked out on each machine from the loadout, nothing is sent. With the jammer kit the slot is shut (the kit empties every slot), so the kit always has its doors.
using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using HarmonyLib; using TMPro; using UnityEngine;
public class HipRear : MonoBehaviour
{
    static BepInEx.Logging.ManualLogSource Log; static FieldInfo close, list; const string Place = "HS_rear_at";
    Renderer[] skin; BayDoor[] doors; float[] speed; AudioSource[] sound; bool off;
    public static void On(Harmony h, BepInEx.Logging.ManualLogSource log)
    {
        Log = log; close = AccessTools.Field(typeof(BayDoor), "closeSpeed"); var show = AccessTools.Method(typeof(Hardpoint), "ShowPylon", new[] { typeof(bool) }); if (close == null || show == null) { log.LogWarning("the game has changed: the Hips keep their rear doors"); return; }
        h.Patch(show, postfix: new HarmonyMethod(typeof(HipRear), nameof(Shown)));
        var pick = AccessTools.Method(typeof(WeaponManager), "SelectAIAircraftWeapons"); if (pick != null) h.Patch(pick, postfix: new HarmonyMethod(typeof(HipRear), nameof(ForAI)) { priority = Priority.Last });
        list = AccessTools.Field(typeof(WeaponSelector), "dropdown"); var menu = AccessTools.Method(typeof(WeaponSelector), "PopulateOptions"); if (menu != null && list != null) h.Patch(menu, postfix: new HarmonyMethod(typeof(HipRear), nameof(Words)));
    }
    static void Shown(Hardpoint __instance, bool weaponLoaded)
    {
        try
        {
            var t = __instance.transform; if (t == null || t.name != Place || t.parent == null) return;
            if (!t.TryGetComponent<HipRear>(out var r)) { r = t.gameObject.AddComponent<HipRear>(); r.Begin(t.parent); }
            r.Set(weaponLoaded);
        }
        catch (Exception e) { Log.LogWarning("rear doors: " + e.Message); }
    }
    void Begin(Transform top)
    {
        // in flight every hull part is a body of its own, so the doors are found through the parts and not below the helicopter
        var a = top.GetComponent<Aircraft>(); var from = new List<Transform> { top }; if (a != null && a.partLookup != null) from.AddRange(a.partLookup.Where(p => p != null).Select(p => p.transform));
        var m = from.SelectMany(q => q.GetComponentsInChildren<Transform>(true)).Where(q => q.name.StartsWith("HS_rear_") && q.name.EndsWith("_mount")).Distinct().ToArray();
        skin = m.SelectMany(q => q.GetComponentsInChildren<Renderer>(true)).ToArray(); doors = m.SelectMany(q => q.GetComponentsInChildren<BayDoor>(true)).ToArray(); sound = m.SelectMany(q => q.GetComponentsInChildren<AudioSource>(true)).ToArray(); speed = doors.Select(d => (float)close.GetValue(d)).ToArray();
        if (skin.Length == 0) Log.LogWarning("rear doors: none found");
    }
    void Set(bool gone)
    {
        if (gone == off) return; off = gone; foreach (var r in skin) if (r != null) r.forceRenderingOff = gone; foreach (var s in sound) if (s != null) s.mute = gone;
        for (int i = 0; i < doors.Length; i++) if (doors[i] != null) { close.SetValue(doors[i], gone ? 0f : speed[i]); doors[i].SetOpenInstant(gone); }
    }
    // the menu's "Empty" would read as if something were missing
    static void Words(WeaponSelector __instance, HardpointSet hardpointSet)
    {
        try
        {
            var h = hardpointSet?.hardpoints; if (h == null || h.Count == 0 || h[0].transform == null || h[0].transform.name != Place) return; var d = (TMP_Dropdown)list.GetValue(__instance); if (d == null) return;
            foreach (var o in d.options) if (o.text == "Empty") o.text = hardpointSet.name == "Tail Ramp" ? "Ramp fitted" : "Doors fitted"; d.RefreshShownValue();
        }
        catch (Exception e) { Log.LogWarning("rear doors, menu: " + e.Message); }
    }
    // runs after the jammer's own rule (HipJam.NotForAI), which takes the kit away from computer pilots again. They fill every slot they can: one flight in three without doors, never with the jammer kit
    static void ForAI(NuclearOption.SavedMission.Loadout __result)
    {
        var m = __result?.mounts; if (m == null) return; int at = -1; bool kit = false; for (int i = 0; i < m.Count; i++) { var k = m[i].WeaponMount == null ? null : m[i].WeaponMount.jsonKey; if (k == null) continue; if (k == "HS8MT_RearOff" || k == "HS8G_RearOff") at = i; else if (k == "HS8MT_JamKit") kit = true; }
        if (at >= 0 && (kit || UnityEngine.Random.value > .34f)) m[at] = NuclearOption.SavedMission.Loadout.Mount.Empty;
    }
    public static string Probe(Aircraft a) { var t = a == null ? null : a.GetComponentsInChildren<HipRear>(true).FirstOrDefault(); return t == null ? "none" : $"off={t.off} hidden={t.skin.Count(r => r != null && r.forceRenderingOff)}/{t.skin.Length} open={t.doors.Count(d => d != null && d.IsOpen())}/{t.doors.Length} mute={t.sound.Count(s => s != null && s.mute)}/{t.sound.Length}"; }
}
