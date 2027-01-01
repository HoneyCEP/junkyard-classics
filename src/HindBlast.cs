// Explosions on the helicopters of this pack. The game sends one line of splinters from a blast to the place of every hull part (collider.transform.position) and does harm only when that line meets the part itself.
// Our parts kept the places of the stock skeleton while their shapes lie elsewhere, so most lines missed (18 of 27 parts of the Mi-24): an 11 kg warhead next to the hull did next to nothing.
// Here the line goes to the middle of the part's own shape, as it does by itself on a stock helicopter. Nothing in the flight changes.
using System; using System.Collections.Generic; using HarmonyLib; using UnityEngine;
public static class HindBlast
{
    static readonly Dictionary<Mesh, Vector3> mid = new Dictionary<Mesh, Vector3>();
    public static void On(Harmony h, BepInEx.Logging.ManualLogSource log)
    {
        var m = AccessTools.Method(typeof(DamageEffects), "FragTrace"); if (m == null) { log.LogWarning("the game has changed: explosions harm our helicopters less than they should"); return; }
        h.Patch(m, prefix: new HarmonyMethod(typeof(HindBlast), nameof(Aim)));
    }
    static void Aim(Vector3 origin, ref Vector3 fragVector, Collider fragTarget)
    {
        try
        {
            if (!(fragTarget is MeshCollider c) || c.sharedMesh == null || !c.TryGetComponent<UnitPart>(out var p) || !(p.parentUnit is Aircraft a) || a.definition == null || !a.definition.jsonKey.StartsWith("HS")) return;
            var to = c.transform.TransformPoint(Middle(c.sharedMesh)) - origin; if (to.sqrMagnitude > 1e-6f) fragVector = to.normalized * fragVector.magnitude;
        }
        catch (Exception) { } // then the game's own line
    }
    static Vector3 Middle(Mesh m) // mean of the corners: always inside a shape without hollows
    {
        if (mid.TryGetValue(m, out var v)) return v; v = m.bounds.center; if (m.isReadable) { var q = m.vertices; if (q.Length > 0) { v = Vector3.zero; foreach (var w in q) v += w; v /= q.Length; } } return mid[m] = v;
    }
}
