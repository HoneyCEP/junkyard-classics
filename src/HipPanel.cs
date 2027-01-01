// One side jammer panel of the Mi-8MT that can be hit on its own. The game finds it as it finds a crate under a wing (MountedUnit): a collider with an IDamageable
// beside it, entered in the helicopter's own list, so the server's hits reach every player. At nothing left the panel goes dark, tears off and falls.
using System.Collections.Generic; using System.Linq; using UnityEngine;
public class HipPanel : MonoBehaviour, IDamageable
{
    // antennas behind a thin cover, much softer than the rack part they are bolted to (85 / 6): 7.5 mm about 12 hits, 12.7 mm 5 or 6, 20 mm and up 2
    const float Full = 100f; const float Mass = 180f;
    public bool Broken { get; private set; }
    public float Left { get; private set; } = Full;
    Aircraft a; UnitPart on; readonly ArmorProperties armour = new ArmorProperties { pierceArmor = 45, pierceTolerance = 6, blastArmor = 40, blastTolerance = 8, fireArmor = 40, fireTolerance = 8, overpressureLimit = 8 }; DamageableIndex id; BoxCollider box; Transform me; string side; readonly List<DamageEffect> effects = new List<DamageEffect>(); bool listed;

    public static HipPanel Put(Transform t, Aircraft a, UnitPart on, string side)
    {
        var p = t.gameObject.AddComponent<HipPanel>(); p.me = t; p.a = a; p.on = on; p.side = side; if (on.GetDamageEffects() != null) p.effects.AddRange(on.GetDamageEffects().Where(e => e != null && e.prefab != null));
        // a trigger: bullets and splinters find it, but it has no say in the balance of the helicopter and never knocks against her own hull
        p.box = t.gameObject.AddComponent<BoxCollider>(); p.box.isTrigger = true; var m = t.GetComponent<MeshFilter>()?.sharedMesh; if (m != null) { p.box.center = m.bounds.center; p.box.size = m.bounds.size; }
        var hull = on.GetComponentInChildren<Collider>(true); if (hull != null) p.box.sharedMaterial = hull.sharedMaterial; // sparks like on the hull
        p.id = a.RegisterDamageable(p); p.listed = true; return p;
    }
    public void TakeDamage(float pierce, float blast, float share, float fire, float impact, PersistentID dealer) // server only, the same sum as the game's own parts
    {
        if (Broken || a == null || !listed) return;
        float p = Mathf.Max(pierce - armour.pierceArmor, 0f) / Mathf.Max(armour.pierceTolerance, .01f), b = Mathf.Max(blast - armour.blastArmor, 0f) * share / Mathf.Max(armour.blastTolerance, .01f), f = Mathf.Max(fire - armour.fireArmor, 0f) / Mathf.Max(armour.fireTolerance, .01f), sum = p + b + f + impact;
        if (sum <= 0f) return; if (dealer.IsValid && dealer != a.persistentID) a.RecordDamage(dealer, sum); a.RpcDamage(id, new DamageInfo(p, b, f, impact));
    }
    public void ApplyDamage(float p, float b, float f, float i) { if (Broken || this == null) return; Left -= p + b + f + i; if (Left <= 0f) Tear(); }
    void Tear()
    {
        Broken = true; Vector3 v = Vector3.zero; var body = on != null ? on.rb : null; if (body != null) v = body.GetPointVelocity(me.position);
        // only effects that burn out by themselves; those that belong to a hull part stay with the hull
        var fx = effects.Where(e => e.prefab.GetComponent<DamageParticles>() == null).Select(e => e.prefab).FirstOrDefault() ?? effects.Select(e => e.prefab).FirstOrDefault();
        var out_ = a != null ? a.transform.right * (side == "RIGHT" ? 1f : -1f) : Vector3.zero;
        box.enabled = false; me.SetParent(Datum.origin, true);
        var rb = gameObject.AddComponent<Rigidbody>(); rb.mass = Mass; rb.linearDamping = .15f; rb.angularDamping = .3f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.linearVelocity = v + out_ * 3f; rb.angularVelocity = Random.insideUnitSphere * 2.5f;
        if (fx != null) { var g = Instantiate(fx, me.position, me.rotation, me); if (g.GetComponent<DamageParticles>() == null) { g.transform.SetParent(Datum.origin, true); Destroy(g, 30f); } }
        Invoke(nameof(Solid), .7f); Destroy(gameObject, 25f);
        if (a != null && GameManager.IsLocalAircraft(a)) SceneSingleton<AircraftActionsReport>.i?.ReportText(side + " JAMMER LOST", 5f);
    }
    void Solid() { if (box != null) { box.isTrigger = false; box.enabled = true; } } // clear of the helicopter by now: it may lie on the ground
    void OnDestroy() { if (listed && a != null) a.SetDamageableRemoved(id, true); listed = false; }
    public void TakeShockwave(Vector3 origin, float overpressure, float power) { }
    public void Break(Vector3 velocity, Vector3 relativePos) { }
    public ArmorProperties GetArmorProperties() => armour;
    public Unit GetUnit() => a;
    public float GetMass() => 0f; // counted with the kit
    public Transform GetTransform() => this != null && !Broken ? transform : a != null ? a.transform : null;
}
