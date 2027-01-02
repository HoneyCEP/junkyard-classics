// How the two Hips come apart, after the Behemoth's Breakup.cs. The clean hull is swapped for a torn one of the same shape (Torn_* below each part) as soon as a wall, the nose or the tail is gone.
// Hard into the ground after she is lost, the core bursts too: the floor flies off in three pieces, the roof with gear box and rotor stays. Only the picture and loose pieces: how much she stands is not touched.
using System; using System.Collections.Generic; using System.Globalization; using HarmonyLib; using UnityEngine;
public static class HipWreck
{
    internal static BepInEx.Logging.ManualLogSource Log; static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Aircraft, object> seen = new System.Runtime.CompilerServices.ConditionalWeakTable<Aircraft, object>();
    public static void On(Harmony h, BepInEx.Logging.ManualLogSource log)
    {
        Log = log; if (HipTorn.fHp == null || HipTorn.fMat == null) { log.LogWarning("the game has changed: the Hips break with clean edges"); return; }
        h.Patch(AccessTools.Method(typeof(Aircraft), "FixedUpdate"), postfix: new HarmonyMethod(typeof(HipWreck), nameof(Find)));
    }
    static void Find(Aircraft __instance)
    {
        var a = __instance; if (a == null || a.definition == null || seen.TryGetValue(a, out _) || a.partLookup == null || a.partLookup.Count == 0) return; seen.Add(a, a);
        if (a.definition.jsonKey != "HS8MT" && a.definition.jsonKey != "HS8G") return;
        try { var t = a.gameObject.AddComponent<HipTorn>(); if (!t.Setup(a)) { UnityEngine.Object.Destroy(t); Log.LogWarning("no torn hull on " + a.definition.jsonKey); } } catch (Exception e) { Log.LogWarning("torn hull: " + e); }
    }
}
public class HipTorn : MonoBehaviour
{
    const float Hit = 9f, Lost = -300f; // a stop of 9 m/s within a tenth of a second. Lost was -80: four or five 20 mm hits in the middle burst the whole craft (players, 2 Jan 2027)
    internal static readonly System.Reflection.FieldInfo fHp = AccessTools.Field(typeof(UnitPart), "hitPoints"), fMat = AccessTools.Field(typeof(UnitPart), "damageMaterial"); static readonly int HP = Shader.PropertyToID("_HitPoints");
    static readonly string[] Off = { "c1_L", "c1_R", "c1_T", "c2_L", "c2_R", "c4_L", "c4_R", "weaponbay_L", "weaponbay_R", "engine_L", "engine_R", "cockpit_R" };
    class Piece { public Transform t; public UnitPart part; public string name; public float kg, still; public Vector3 c; public Rigidbody rb; public bool wet; }
    Aircraft a; UnitPart core; readonly List<Piece> all = new List<Piece>(); readonly List<UnitPart> watch = new List<UnitPart>(); readonly Dictionary<UnitPart, float> look = new Dictionary<UnitPart, float>();
    bool torn, burst; float look0, next, struck = -99f; Vector3 v0; Rigidbody body;
    static float Hp(UnitPart p) => (float)fHp.GetValue(p);
    public bool Setup(Aircraft x)
    {
        a = x; foreach (var p in a.partLookup)
        {
            if (p == null) continue; if (p.transform == a.transform) core = p; bool any = false; // under full physics every part hangs on its own, so ask each one
            foreach (var t in p.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("Torn_") || t.name.StartsWith("Torn_root_bench") || t.GetComponentInParent<UnitPart>(true) != p) continue; var q = new Piece { t = t, part = p, name = t.name.Substring(5) };
                foreach (Transform m in t) if (m.name.StartsWith("TornMass_")) { q.c = m.localPosition; float.TryParse(m.name.Substring(9), NumberStyles.Float, CultureInfo.InvariantCulture, out q.kg); }
                all.Add(q); any = true;
            }
            if (any && p != core) watch.Add(p);
        }
        return core != null && all.Count > 3;
    }
    void FixedUpdate()
    {
        if (a == null || core == null) return; if (burst) { Care(); return; }
        if (!torn) { bool go = Hp(core) < 0f; if (!go) foreach (var p in watch) if (p == null || p.IsDetached()) { go = true; break; } if (go) { torn = true; try { Tear(); } catch (Exception e) { HipWreck.Log.LogWarning("torn hull: " + e); } } }
        var rb = core.rb; if (rb != null && Time.time >= next) { next = Time.time + .1f; var v = rb.linearVelocity; if (rb == body && (v - v0).sqrMagnitude > Hit * Hit) struck = Time.time; body = rb; v0 = v; }
        if (Hp(core) < Lost || (Hp(core) < 0f || a.disabled) && Time.time - struck < 3f) { burst = true; if (!torn) { torn = true; Tear(); } try { Burst(); } catch (Exception e) { HipWreck.Log.LogWarning("break up: " + e); } }
    }
    static bool Clean(string n, string part) { if (part == "cockpit_R") return n == "HS_shell" || n.StartsWith("HS_shell_lod") || n.StartsWith("HS_glass"); return n == "HS_b_" + part || n.StartsWith("HS_b_" + part + "_lod"); }
    void Tear()
    {
        foreach (var q in all)
        {
            if (q.t == null || q.part == null) continue; string pn = q.part == core ? "root" : q.part.name;
            foreach (var r in q.part.GetComponentsInChildren<Renderer>(true)) if (r.gameObject.layer != 3 && Clean(r.name, pn) && r.GetComponentInParent<UnitPart>(true) == q.part) r.forceRenderingOff = true;
            foreach (var c in q.t.GetComponentsInChildren<Collider>(true)) c.enabled = false; foreach (Transform b in q.t) if (b.name.StartsWith("Torn_root_bench")) b.gameObject.SetActive(false);
            q.t.gameObject.SetActive(true);
        }
        look0 = 0f;
    }
    void Burst()
    {
        var at = a.transform; var rb = core.rb; var fly = all.FindAll(q => q.part == core && q.kg > 0f); if (fly.Count == 0) return; bool bench = false;
        foreach (var r in core.GetComponentsInChildren<Renderer>(true)) if (r.name.StartsWith("HS_bench") && r.GetComponentInParent<UnitPart>(true) == core) { if (r.name == "HS_bench" && r.enabled) bench = true; r.forceRenderingOff = true; }
        // seats, loads and guns that stood on the floor go with the piece of floor below them
        var load = new List<Transform>(); foreach (Transform k in at) if (k.name.StartsWith("HS_door_gun") || k.name == "HS_cabin_at") load.Add(k); else if (k.gameObject.activeInHierarchy && !k.name.StartsWith("Torn_") && !k.name.StartsWith("HS_b_") && k.GetComponentInChildren<UnitPart>(true) == null && k.GetComponentInChildren<RotorShaft>(true) == null)
            { var rs = k.GetComponentsInChildren<Renderer>(); if (rs.Length == 0 || k.GetComponentInChildren<Camera>(true) != null) continue; var bo = rs[0].bounds; foreach (var r in rs) bo.Encapsulate(r.bounds); var c = at.InverseTransformPoint(bo.center); if (Mathf.Abs(c.x) < 2.3f && c.y < .55f && c.y > -1.6f && c.z > -2.4f && c.z < 3.4f) load.Add(k); }
        foreach (var k in load) { Piece best = fly[0]; float d = 99f; float z = at.InverseTransformPoint(k.name.StartsWith("HS_door_gun") || k.name == "HS_cabin_at" ? k.position : k.GetComponentInChildren<Renderer>().bounds.center).z; foreach (var q in fly) if (Mathf.Abs(q.c.z - z) < d) { d = Mathf.Abs(q.c.z - z); best = q; } k.SetParent(best.t, true); }
        var stay = all.Find(q => q.name == "root_top"); var sc = stay?.t.GetComponentInChildren<MeshCollider>(true);
        if (sc != null) { PhysicsMaterial pm = null; foreach (var o in core.GetComponents<MeshCollider>()) { pm = o.sharedMaterial; o.enabled = false; } sc.gameObject.layer = core.gameObject.layer; sc.sharedMaterial = pm; sc.enabled = true; } // the roof lies on the ground, not the old hull shape
        foreach (var q in fly)
        {
            foreach (Transform b in q.t) if (b.name.StartsWith("Torn_root_bench")) b.gameObject.SetActive(bench);
            var w = q.t.TransformPoint(q.c); var v = rb != null ? rb.GetPointVelocity(w) : Vector3.zero; var o = -at.up * .6f + at.forward * Mathf.Sign(q.c.z - .4f) * (q.name == "root_m" ? 0f : 1f);
            q.t.SetParent(Datum.origin, true); foreach (var c in q.t.GetComponentsInChildren<MeshCollider>(true)) if (c.name.StartsWith("TornHull_")) c.enabled = true;
            var n = q.rb = q.t.gameObject.AddComponent<Rigidbody>(); n.mass = q.kg; n.centerOfMass = q.c; n.linearDamping = .1f; n.angularDamping = .3f; n.maxDepenetrationVelocity = 3f; n.interpolation = RigidbodyInterpolation.Interpolate; n.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            n.linearVelocity = Safe(v * UnityEngine.Random.Range(.8f, 1f)) + o.normalized * UnityEngine.Random.Range(1f, 4f) + Vector3.up * UnityEngine.Random.Range(1f, 4f); n.angularVelocity = UnityEngine.Random.insideUnitSphere * 2f;
        }
        HipWreck.Log.LogInfo(a.definition.jsonKey + " burst: floor in " + fly.Count + ", loads moved " + string.Join(" ", load.ConvertAll(k => k.name)) + ", state " + Hp(core).ToString("F0")); look0 = 0f;
        if (a.IsServer || a.HasAuthority) foreach (var p in a.partLookup) if (p != null && !p.IsDetached() && Array.IndexOf(Off, p.name) >= 0) try { a.BreakPart(p.id, Safe(p.rb != null ? p.rb.GetPointVelocity(p.transform.position) : Vector3.zero), p.transform.position - at.position); } catch (Exception e) { HipWreck.Log.LogWarning("coming off, " + p.name + ": " + e.Message); }
    }
    static Vector3 Safe(Vector3 v) => float.IsNaN(v.x + v.y + v.z) || float.IsInfinity(v.x + v.y + v.z) ? Vector3.zero : Vector3.ClampMagnitude(v, 220f);
    void Care() // the floor slows down in water and falls asleep on the ground
    {
        foreach (var q in all)
        {
            if (q.rb == null || q.rb.isKinematic) continue; var p = q.rb.worldCenterOfMass; bool wet = p.y < Datum.LocalSeaY - .3f && WaterManager.IsUnderWater(p); if (wet != q.wet) { q.wet = wet; q.rb.linearDamping = wet ? 1.6f : .1f; q.rb.angularDamping = wet ? 1.4f : .3f; }
            q.still = q.rb.linearVelocity.sqrMagnitude < .04f && q.rb.angularVelocity.sqrMagnitude < .02f ? q.still + Time.fixedDeltaTime : 0f; if (q.still > 12f) q.rb.isKinematic = true;
        }
    }
    // the game paints damage only by the points of each part: torn parts must not look new
    void Update()
    {
        if (!torn || a == null || core == null || Time.time < look0) return; look0 = Time.time + .5f; bool lost = Hp(core) < 0f || a.disabled;
        foreach (var p in a.partLookup)
        {
            if (p == null) continue; bool off = p.IsDetached(); if (!off && !lost && !watch.Contains(p) && p != core) continue; float hp = Hp(p), top = off || burst ? 40f : lost ? 55f : 75f;
            if (!look.TryGetValue(p, out float most) || most > top) look[p] = most = UnityEngine.Random.Range(top * .25f, top); if (hp <= most || !(fMat.GetValue(p) is DamageMaterial d) || d.renderers == null) continue;
            foreach (var r in d.renderers) if (r != null) r.material.SetFloat(HP, most);
        }
    }
    void OnDestroy() { foreach (var q in all) if (q.rb != null) Destroy(q.rb.gameObject); }
}
