// Unloading at the back of the two Hips. The hull's collision shape is that of the closed tail doors, so whatever rolls out would appear inside it and tear the tail off.
// While one of our Hips unloads, she and the thing she has just set down do not touch each other until they are well apart. Runs on every machine: each one works out its own collisions.
using System; using System.Collections.Generic; using System.Linq; using HarmonyLib; using UnityEngine;
public class HipHold : MonoBehaviour
{
    const float Apart = 13f, Near = 16f; Aircraft a; float until; readonly HashSet<Unit> before = new HashSet<Unit>(); readonly Dictionary<Unit, Collider[]> out_ = new Dictionary<Unit, Collider[]>(); Collider[] own;
    static BepInEx.Logging.ManualLogSource Log;
    public static void On(Harmony h, BepInEx.Logging.ManualLogSource log) { Log = log; h.Patch(AccessTools.Method(typeof(UnitCargo), "DeployNext"), prefix: new HarmonyMethod(typeof(HipHold), nameof(Unloads))); }
    static void Unloads(UnitCargo __instance)
    {
        try { var a = __instance.GetAircraft(); var k = a == null || a.definition == null ? null : a.definition.jsonKey; if (k != "HS8MT" && k != "HS8G") return; if (!a.TryGetComponent<HipHold>(out var q)) q = a.gameObject.AddComponent<HipHold>(); q.Begin(a); }
        catch (Exception e) { Log.LogWarning("unloading: " + e.Message); }
    }
    public static void Drops(Aircraft a) { if (!a.TryGetComponent<HipHold>(out var q)) q = a.gameObject.AddComponent<HipHold>(); q.Begin(a); } // mine boxes, HipMines.cs
    void Begin(Aircraft craft)
    {
        a = craft; until = Time.time + 10; before.Clear(); foreach (var u in UnitRegistry.allUnits) before.Add(u); enabled = true;
        own = a.GetComponentsInChildren<Collider>(true).Concat((a.partLookup ?? new List<UnitPart>()).Where(p => p != null).SelectMany(p => p.GetComponentsInChildren<Collider>(true))).Where(c => c != null && !c.isTrigger).Distinct().ToArray();
    }
    static void Touch(Collider[] x, Collider[] y, bool ignore) { foreach (var p in x) if (p != null) foreach (var q in y) if (q != null) Physics.IgnoreCollision(p, q, ignore); }
    void FixedUpdate()
    {
        if (a == null) { enabled = false; return; }
        if (Time.time < until) foreach (var u in UnitRegistry.allUnits)
        {
            if (u == null || u == a || u is Aircraft || before.Contains(u) || out_.ContainsKey(u)) continue; before.Add(u); if ((u.transform.position - a.transform.position).sqrMagnitude > Near * Near) continue;
            var c = u.GetComponentsInChildren<Collider>(true).Where(q => !q.isTrigger).ToArray(); Touch(own, c, true); out_[u] = c;
        }
        else if (out_.Count == 0) { enabled = false; return; }
        foreach (var u in out_.Keys.ToArray()) if (u == null) out_.Remove(u); else if ((u.transform.position - a.transform.position).sqrMagnitude > Apart * Apart) { Touch(own, out_[u], false); out_.Remove(u); }
    }
}
