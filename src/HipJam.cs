// Side jammer panels of the Mi-8MT. The jamming itself is the game's own JammingPod; this file adds what the game has no field for:
// two emitters look to each side and only reach radars on that side, one emitter per radar, a generator, the weapon racks give way,
// each panel hangs on the hull part it is bolted to, and the kit wears the coat of the helicopter. Touches only mounts with "HS_jampod" emitters.
using System; using System.Collections.Generic; using System.Linq; using System.Reflection; using HarmonyLib; using UnityEngine;
public class HipJam : MonoBehaviour
{
    const float Side = .5f; // cosine of 60 degrees: how far off the panel's straight line a radar may lie
    const float Store = 600f; // kJ of capacitors that come with the kit, on top of her own 400
    const float Generator = .0025f; // kW per turn a minute of each engine, on top of the .002 she has: 27 kW instead of 12, enough for two radars at 13 kW
    static BepInEx.Logging.ManualLogSource Log; static FieldInfo target, unit; static bool told;
    static readonly Dictionary<JammingPod, HipJam> kits = new Dictionary<JammingPod, HipJam>();
    static readonly (string piece, string part)[] Home = { ("HS_jam_R", "weaponbay_R"), ("HS_jam_L", "weaponbay_L"), ("HS_jam_boom", "tail_F") };

    public static void On(Harmony h, BepInEx.Logging.ManualLogSource log)
    {
        Log = log; target = AccessTools.Field(typeof(Weapon), "currentTarget"); unit = AccessTools.Field(typeof(Weapon), "attachedUnit"); var fit = AccessTools.Method(typeof(JammingPod), "AttachToUnit"); var step = AccessTools.Method(typeof(JammingPod), "FixedUpdate");
        if (target == null || unit == null || fit == null || step == null) { Log.LogWarning("the game has changed: the side jammer works like four plain jamming pods"); return; }
        HarmonyMethod M(string n) => new HarmonyMethod(typeof(HipJam), n);
        try { h.Patch(fit, postfix: M(nameof(Fitted))); h.Patch(step, prefix: M(nameof(Before)), finalizer: M(nameof(After))); } catch (Exception e) { Log.LogWarning("side jammer: " + e.Message); }
        try { h.Patch(AccessTools.Method(typeof(WeaponManager), "SelectAIAircraftWeapons"), postfix: M(nameof(NotForAI))); } catch (Exception e) { Log.LogWarning("side jammer, computer pilots: " + e.Message); }
        try { h.Patch(AccessTools.Method(typeof(WeaponStation), "SetStationTargets"), postfix: M(nameof(Aimed))); } catch (Exception e) { Log.LogWarning("side jammer, only the first four targets count: " + e.Message); }
    }
    static bool Squads(string k) => k == "HS8MT_Squads" || k == "HS8G_Squads"; // with soldiers aboard the computer pilot flies transport instead of attacking: one flight in three
    static bool Hold(string k) => k.StartsWith("HS") && (k.EndsWith("_RearmKit") || k.EndsWith("_MineBay")); // nothing for a computer pilot: he gets the soldiers' chance instead
    // computer pilots pick something for every slot without looking which slots shut each other out, and they fly nose-on at radars: they keep their pylon weapons
    static void NotForAI(NuclearOption.SavedMission.Loadout __result) { var m = __result?.mounts; if (m == null) return; for (int i = 0; i < m.Count; i++) if (m[i].WeaponMount != null && m[i].WeaponMount.jsonKey != null && Hold(m[i].WeaponMount.jsonKey)) { WeaponMount sq; var k = m[i].WeaponMount.jsonKey; m[i] = UnityEngine.Random.value <= .34f && Encyclopedia.WeaponLookup.TryGetValue(k.Substring(0, k.IndexOf('_')) + "_Squads", out sq) && sq != null ? new NuclearOption.SavedMission.Loadout.Mount(sq) : NuclearOption.SavedMission.Loadout.Mount.Empty; } else if (m[i].WeaponMount != null && (m[i].WeaponMount.jsonKey == "HS8MT_JamKit" || Squads(m[i].WeaponMount.jsonKey) && UnityEngine.Random.value > .34f)) m[i] = NuclearOption.SavedMission.Loadout.Mount.Empty; }

    Aircraft a; JammingPod[] pods; UnitPart[] bay = new UnitPart[2]; readonly List<GameObject> moved = new List<GameObject>(); readonly List<Renderer> racks = new List<Renderer>(); readonly HipPanel[] panel = new HipPanel[2]; Renderer[] faces = new Renderer[0]; Material[] coats = new Material[0]; int coat = -1; float next; PowerSupply power;

    static void Fitted(JammingPod __instance, Unit unit)
    {
        if (!__instance.name.StartsWith("HS_jampod") || !(unit is Aircraft a)) return;
        try { var top = __instance.transform.parent; if (!top.TryGetComponent<HipJam>(out var k)) { k = top.gameObject.AddComponent<HipJam>(); k.Fit(a); } }
        catch (Exception e) { if (!told) { told = true; Log.LogWarning("side jammer: " + e); } }
    }
    void Fit(Aircraft craft)
    {
        a = craft; pods = GetComponentsInChildren<JammingPod>(true).OrderBy(p => p.name).ToArray(); foreach (var p in pods) kits[p] = this;
        var parts = new Dictionary<string, UnitPart>(); foreach (var p in (a.partLookup ?? new List<UnitPart>()).Where(p => p != null).Concat(a.GetComponentsInChildren<UnitPart>(true))) if (!parts.ContainsKey(p.name)) parts[p.name] = p;
        faces = GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.StartsWith("HS_jam_") && r.name != "HS_jam_coats").ToArray(); var c = transform.Find("HS_jam_coats"); if (c != null) coats = c.GetComponent<MeshRenderer>().sharedMaterials;
        parts.TryGetValue("weaponbay_R", out bay[0]); parts.TryGetValue("weaponbay_L", out bay[1]);
        foreach (var q in Home) { var t = transform.Find(q.piece); if (t == null || !parts.TryGetValue(q.part, out var on)) continue; if (on.IsDetached()) { t.gameObject.SetActive(false); continue; } t.SetParent(on.transform, true); moved.Add(t.gameObject); int s = q.piece == "HS_jam_R" ? 0 : q.piece == "HS_jam_L" ? 1 : -1; if (s >= 0) panel[s] = HipPanel.Put(t, a, on, s == 0 ? "RIGHT" : "LEFT"); }
        foreach (var n in new[] { "wing_L", "wing_R", "wingtip_L", "wingtip_R" }) if (parts.TryGetValue(n, out var w)) foreach (var r in w.GetComponentsInChildren<MeshRenderer>(true)) if (r.name.StartsWith("HS_b_wing")) { racks.Add(r); r.enabled = false; }
        foreach (var p in a.GetComponentsInChildren<MeshRenderer>(true)) if (p.name == "HS_bench") down = p; else if (p.name == "HS_bench_up") up = p; Benches(true); power = a.GetPowerSupply(); if (power != null) { power.ModifyChargeRate(Generator); power.ModifyCapacitance(Store); } Coat();
    }
    void Coat() // the coats of the kit stand in the order of the helicopter's own; with a skin of the player's own it wears the first one
    {
        if (coats.Length == 0 || a == null) return; var k = a.NetworkLiveryKey; int i = k.Type == LiveryKey.KeyType.Builtin && k.Index >= 0 && k.Index < coats.Length ? k.Index : 0; if (i == coat) return; coat = i; foreach (var r in faces) if (r != null) r.sharedMaterial = coats[i];
    }
    void Update() { if (Time.unscaledTime < next) return; next = Time.unscaledTime + .3f; Coat(); Benches(true); }
    MeshRenderer down, up; // the operator's room stands between the folded benches; the game itself only knows "cabin empty: benches down"
    void Benches(bool room) { if (down == null || up == null) return; if (down.enabled == room) down.enabled = !room; if (up.enabled != room) up.enabled = room; }
    void OnDestroy()
    {
        foreach (var p in pods ?? new JammingPod[0]) kits.Remove(p); foreach (var g in moved) if (g != null) Destroy(g); if (!FindObjectsByType<HipJam>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(k => k != this && k.a == a)) { foreach (var r in racks) if (r != null) r.enabled = true; HipRack.Both(a); var cab = a != null && a.weaponManager != null ? a.weaponManager.hardpointSets.FirstOrDefault(q => q.name == "Cabin") : null; var load = cab?.mount.WeaponMount; if (load == null || Squads(load.jsonKey)) Benches(false); } // a kit loaded anew comes before the old one is gone
        if (power != null) { power.ModifyChargeRate(-Generator); power.ModifyCapacitance(-Store); }
    }

    // the game hands the four emitters only the first four targets; the kit keeps the whole list, or a fifth radar on the empty side would be forgotten
    PersistentID[] all;
    static void Aimed(WeaponStation __instance, ReadOnlySpan<PersistentID> targetIDs) { foreach (var w in __instance.Weapons) if (w is JammingPod p && kits.TryGetValue(p, out var k) && k != null) { k.all = targetIDs.ToArray(); return; } }
    Unit Aim(int j) { if (all == null) return j < pods.Length && pods[j] != null ? target.GetValue(pods[j]) as Unit : null; return UnitRegistry.TryGetUnit(all[j], out var u) ? u : null; }

    // emitters 0 and 1 look right, 2 and 3 left. Each takes the next of the pilot's targets on its side; without one it stays dark and draws no power
    Unit Pick(int i)
    {
        int s = i / 2, want = i % 2, n = 0; if (a == null || a.disabled || bay[s] == null || bay[s].IsDetached() || panel[s] == null || panel[s].Broken) return null; var way = a.transform.right * (s == 0 ? 1f : -1f);
        for (int j = 0, m = all == null ? pods.Length : all.Length; j < m; j++)
        {
            var u = Aim(j); if (u == null || u.disabled) continue; bool seen = false; for (int k = 0; k < j; k++) if (Aim(k) == u) seen = true; if (seen) continue;
            if (Vector3.Dot((u.transform.position - pods[i].transform.position).normalized, way) < Side) continue; if (n++ == want) return u;
        }
        return null;
    }
    static bool Before(JammingPod __instance, out (bool, Unit) __state)
    {
        __state = (false, null); if (!kits.TryGetValue(__instance, out var k) || k == null) return true; int i = Array.IndexOf(k.pods, __instance); var u = i < 0 ? null : k.Pick(i); if (u == null) return false;
        __state = (true, target.GetValue(__instance) as Unit); target.SetValue(__instance, u); k.on[i] = Time.time; return true;
    }
    static void After(JammingPod __instance, (bool, Unit) __state) { if (__state.Item1) target.SetValue(__instance, __state.Item2); }
    readonly float[] on = { -9f, -9f, -9f, -9f };

    // for the test in the hidden game
    public static string Probe(Aircraft a)
    {
        var k = kits.Values.FirstOrDefault(q => q != null && q.a == a); if (k == null) return "no kit";
        return $"kit pods {k.pods.Length} moved {k.moved.Count(q => q != null)} racks hidden {k.racks.Count(r => r != null && !r.enabled)} coat {k.coat}/{k.coats.Length} power {(k.power == null ? -1 : k.power.GetChargeKJ()):0} panels {string.Join("/", k.panel.Select(q => q == null ? "gone" : q.Broken ? "torn" : q.Left.ToString("0")))} jamming {string.Join("", k.on.Select(t => Time.time - t < .1f ? "1" : "0"))}";
    }
}
