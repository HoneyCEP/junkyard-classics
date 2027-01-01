// Spider mine boxes (SM-6 Pavuk of Kuznia Arsenal) out of the cabin. Our package only brings rollers and places ("HS_box_1..", "HS_leave"); the boxes, the mines and how they work belong to Kuznia Arsenal.
// Without that pack and its KuzniaRules.dll the bay stays hidden. Works for every craft whose cabin mount key starts with HS and ends in "_MineBay".
using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using HarmonyLib; using UnityEngine; using UnityEngine.SceneManagement;
public static class HipMines
{
    const string Theirs = "KZ_SM6_x6"; const float Speed = 3f, Gap = .45f, DoorTime = 2.4f; // metres a second on the rollers, seconds between two boxes, seconds until the doors are open
    static BepInEx.Logging.ManualLogSource Log; static GameObject shelf; static readonly HashSet<WeaponMount> done = new HashSet<WeaponMount>(); static readonly Dictionary<Aircraft, float> busy = new Dictionary<Aircraft, float>(); static bool said;
    static FieldInfo F(string n) => AccessTools.Field(typeof(MountedMissile), n) ?? throw new Exception("the game has changed: " + n);
    static readonly string[] Need = { "railDirection", "railLength", "railSpeed", "railDelay", "bayDoors", "rotaryTransform" };
    public static void On(Harmony h, BepInEx.Logging.ManualLogSource log)
    {
        Log = log; foreach (var n in Need) F(n); h.Patch(AccessTools.Method(typeof(MountedMissile), "Fire"), prefix: new HarmonyMethod(typeof(HipMines), nameof(Rolls))); h.Patch(AccessTools.Method(typeof(WeaponStation), "LaunchMount"), prefix: new HarmonyMethod(typeof(HipMines), nameof(Room)));
        h.Patch(AccessTools.Method(typeof(Missile), "StartMissile"), postfix: new HarmonyMethod(typeof(HipMines), nameof(Empty)));
        SceneManager.sceneLoaded += (a, b) => { try { Fill(); } catch (Exception e) { Log.LogWarning("mine bay: " + e.Message); } }; // packs come in at different moments, always before anybody can choose weapons
    }
    static void Fill()
    {
        var all = Encyclopedia.WeaponLookup; if (all == null) return; var bays = all.Values.Where(w => w != null && w.jsonKey != null && w.jsonKey.StartsWith("HS") && w.jsonKey.EndsWith("_MineBay") && !done.Contains(w)).ToArray(); if (bays.Length == 0) return;
        WeaponMount kz; if (!all.TryGetValue(Theirs, out kz) || kz == null || kz.prefab == null || kz.info == null) return;
        if (!AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "KuzniaRules" && a.GetType("PavukBox") != null)) { if (!said) { said = true; Log.LogWarning("mine bay stays hidden: KuzniaRules.dll 1.4.0 or newer is missing"); } return; }
        if (shelf == null) { shelf = new GameObject("HS_mine_bays"); shelf.SetActive(false); UnityEngine.Object.DontDestroyOnLoad(shelf); }
        foreach (var w in bays)
        {
            var g = UnityEngine.Object.Instantiate(w.prefab, shelf.transform); g.name = w.prefab.name; var end = g.transform.Find("HS_leave"); int n = 0;
            for (Transform at; (at = g.transform.Find("HS_box_" + (n + 1))) != null; n++)
            {
                var c = UnityEngine.Object.Instantiate(kz.prefab, at); c.name = "HS_mines"; var mm = c.GetComponentsInChildren<MountedMissile>(true).Single(); var box = mm.transform;
                foreach (var r in c.GetComponentsInChildren<Renderer>(true)) if (r.transform != box && !r.transform.IsChildOf(box)) r.enabled = false; // the pylon rack
                foreach (var q in c.GetComponentsInChildren<ColorableMount>(true)) UnityEngine.Object.DestroyImmediate(q); foreach (var q in c.GetComponentsInChildren<Collider>(true)) q.enabled = false; // inside the hull
                foreach (var l in c.GetComponentsInChildren<LODGroup>(true)) l.SetLODs(l.GetLODs().Select(q => { q.renderers = q.renderers.Where(r => r != null && r.enabled).ToArray(); return q; }).ToArray());
                c.transform.position += at.position - box.position; mm.priority = n;
                F("railDirection").SetValue(mm, MountedMissile.RailDirection.Right); // the box lies across the hold: its right side looks backwards
                F("railLength").SetValue(mm, at.localPosition.z - end.localPosition.z); F("railSpeed").SetValue(mm, Speed); F("railDelay").SetValue(mm, 0f); F("bayDoors").SetValue(mm, new BayDoor[0]); F("rotaryTransform").SetValue(mm, null);
            }
            w.prefab = g; w.info = kz.info; w.ammo = n; w.mass = w.emptyMass + n * kz.info.massPerRound; AccessTools.Field(typeof(WeaponMount), "disabled").SetValue(w, false); done.Add(w); Log.LogInfo($"mine bay: {w.jsonKey}, {n} boxes from Kuznia Arsenal, {w.mass:0} kg");
        }
    }
    // the game lets the blast of a small missile work even when it was never armed: the empty box, cleared away 75 s after landing, destroyed the helicopter standing beside it. The box itself carries nothing that explodes. Only boxes out of our own cabins; for all others KuzniaRules 1.5.1 has its own cure
    static readonly FieldInfo yield_ = AccessTools.Field(typeof(Missile), "blastYield");
    static void Empty(Missile __instance) { if (yield_ != null && __instance.definition != null && __instance.definition.jsonKey == "KZ_PK6" && UnitRegistry.TryGetUnit(__instance.ownerID, out var u) && u is Aircraft a && a.definition != null && a.definition.jsonKey.StartsWith("HS")) yield_.SetValue(__instance, .001f); }
    static Transform Place(Component w) { var t = w == null ? null : w.transform; while (t != null && !t.name.StartsWith("HS_box_")) t = t.parent; return t; }
    // standing still, or hovering on the spot, the next box would come down inside the last one: only the machine of the pilot says no, so everybody sees the same
    static readonly Dictionary<Aircraft, float> rolls = new Dictionary<Aircraft, float>(); static float spoke;
    static bool Room(WeaponStation __instance, Unit owner)
    {
        try
        {
            if (!(owner is Aircraft a) || !a.LocalSim) return true; var w = __instance.Weapons.FirstOrDefault(q => q is MountedMissile && q.GetAmmoTotal() > 0); var t = Place(w); if (t == null) return true;
            var v = a.rb.linearVelocity; v.y = 0; bool full = rolls.TryGetValue(a, out var end) && Time.time < end && v.magnitude < 4f; var at = t.parent.Find("HS_leave").position + v;
            if (!full) foreach (var u in UnitRegistry.allUnits) if (u is Missile m && !m.disabled && m.definition != null && m.definition.jsonKey == "KZ_PK6") { var d = m.transform.position - at; d.y = 0; if (d.magnitude < 2.6f) { full = true; break; } }
            if (full && Time.time > spoke + 2 && GameManager.IsLocalAircraft(a)) { spoke = Time.time; SceneSingleton<AircraftActionsReport>.i?.ReportText("LAST BOX IS STILL BEHIND YOU, MOVE FORWARD", 3f); }
            return !full;
        }
        catch (Exception e) { Log.LogWarning("mine bay: " + e.Message); return true; }
    }
    // doors first, then the box; the next one waits until the last one is out of its way
    static void Rolls(MountedMissile __instance, Unit owner)
    {
        try
        {
            if (!(owner is Aircraft a) || __instance.transform.parent == null || __instance.GetAmmoTotal() == 0) return; var t = Place(__instance); if (t == null) return;
            var hp = a.weaponManager.hardpointSets.SelectMany(s => s.hardpoints).FirstOrDefault(q => q != null && q.transform != null && t.IsChildOf(q.transform)); var doors = hp?.bayDoors ?? new BayDoor[0];
            float now = Time.time, go = now + (doors.All(d => d == null || d.IsOpen()) ? .1f : DoorTime); if (busy.TryGetValue(a, out var last) && last + Gap > go) go = last + Gap; foreach (var k in busy.Keys.Where(k => k == null).ToArray()) busy.Remove(k); busy[a] = go; foreach (var k in rolls.Keys.Where(k => k == null).ToArray()) rolls.Remove(k); rolls[a] = go + (float)F("railLength").GetValue(__instance) / Speed + .3f;
            F("railDelay").SetValue(__instance, go - now); if (hp != null) hp.doorOpenDuration = go - now + 4f; HipHold.Drops(a);
        }
        catch (Exception e) { Log.LogWarning("mine bay: " + e.Message); }
    }
}
