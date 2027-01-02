// The Mi-8MT and the Super Hip stand on fixed wheels: nothing to press. Same rule as on our Adder.
// The round dials in all three cockpits show real values: their needles are parts of their own and are turned here (idea seen on the CI-39; own code, faces and scales).
// Gear key dead; weapons unlock by themselves just after lift-off; wheels always carry weight; no gear lamp, text or voice. Gear rules touch only HS8MT and HS8G, the dials also HS24P.
using System; using System.Collections.Generic; using System.Reflection; using BepInEx; using HarmonyLib; using UnityEngine;
// what Windows shows under Properties > Details; the version comes from Ver in the plugin class
[assembly: AssemblyTitle("Hip and Hind Rules")]
[assembly: AssemblyProduct("Hip and Hind")]
[assembly: AssemblyCompany("HoneySelect")]
[assembly: AssemblyCopyright("Copyright (c) 2026 HoneySelect")]
[assembly: AssemblyDescription("Helper of Hip and Hind, a helicopter mod for Nuclear Option (BepInEx plugin).")]
[assembly: AssemblyVersion(HipRules.Ver)]
[assembly: AssemblyFileVersion(HipRules.Ver)]
[BepInPlugin("hip.and.hind.rules", "Hip and Hind Rules", HipRules.Ver)]
public class HipRules : BaseUnityPlugin
{
    internal const string Ver = "0.5.24"; const float Up = 1.2f, Down = .7f; // metres above the ground
    static BepInEx.Logging.ManualLogSource Log; static Aircraft mine;
    static FieldInfo F(Type t, string n) { var f = AccessTools.Field(t, n); if (f == null) Log.LogWarning("the game has changed: " + t.Name + "." + n); return f; }
    static FieldInfo legCraft, fold, lampCraft, lamp, brake, text, inputs, panelCraft, panelImg, panelTxt;
    static bool Ours(Aircraft a) => a != null && a.definition != null && (a.definition.jsonKey == "HS8MT" || a.definition.jsonKey == "HS8G");
    static bool Dialled(Aircraft a) => Ours(a) || (a != null && a.definition != null && a.definition.jsonKey == "HS24P");

    void Awake()
    {
        Log = Logger; var h = new Harmony("hip.and.hind.rules");
        legCraft = F(typeof(LandingGear), "aircraft"); fold = F(typeof(LandingGear), "foldAmount"); lampCraft = F(typeof(GearIndicator), "aircraft"); lamp = F(typeof(GearIndicator), "gearIcon"); brake = F(typeof(GearIndicator), "brakeIcon"); text = F(typeof(GearIndicator), "lowerGearText"); inputs = F(typeof(GearIndicator), "inputs");
        panelCraft = F(typeof(SystemStatusDisplay), "aircraft"); panelImg = F(typeof(SystemStatusDisplay), "systemGearImg"); panelTxt = F(typeof(SystemStatusDisplay), "systemGearTxt");
        try { craftOf = F(typeof(Cockpit), "aircraft"); var look = AccessTools.Method(typeof(Cockpit), "Update"); if (craftOf != null && look != null) h.Patch(look, postfix: M(nameof(Dials))); else Log.LogWarning("the game has changed: the dials stand still"); }
        catch (Exception e) { Log.LogWarning("the dials stand still: " + e.Message); }
        try { HindFlight.Start(h, Logger); } catch (Exception e) { Log.LogWarning("wash on the wings: " + e.Message); }
        try { HipScreen.Start(h, Logger); } catch (Exception e) { Log.LogWarning("power needles: " + e.Message); }
        try { HipLeg.On(h, Logger); } catch (Exception e) { Log.LogWarning("rotor speed: " + e.Message); }
        try { HipFeet.On(h, Logger); } catch (Exception e) { Log.LogWarning("pedals: " + e.Message); }
        try { HindDroop.On(h); } catch (Exception e) { Log.LogWarning("droop stop of the Mi-24: " + e.Message); }
        try { HindFeet.On(h, Logger); } catch (Exception e) { Log.LogWarning("pedals of the Mi-24: " + e.Message); }
        try { HipHold.On(h, Logger); } catch (Exception e) { Log.LogWarning("unloading: " + e.Message); }
        try { HipMines.On(h, Logger); } catch (Exception e) { Log.LogWarning("mine bay: " + e.Message); }
        try { HipKit.On(h, Logger); } catch (Exception e) { Log.LogWarning("rearm kit: " + e.Message); }
        try { HipBelt.On(h, Logger); } catch (Exception e) { Log.LogWarning("belt: " + e.Message); }
        try { HindDoors.On(h, Logger); } catch (Exception e) { Log.LogWarning("cabin of the Mi-24: " + e.Message); }
        try { HipWreck.On(h, Logger); } catch (Exception e) { Log.LogWarning("torn hull: " + e.Message); }
        try { HipRear.On(h, Logger); } catch (Exception e) { Log.LogWarning("rear doors: " + e.Message); }
        try { HipBarrier.On(h, Logger); } catch (Exception e) { Log.LogWarning("barrier ai: " + e.Message); }
        try { HindBlast.On(h, Logger); } catch (Exception e) { Log.LogWarning("explosions: " + e.Message); }
        try { HindNose.On(h, Logger); } catch (Exception e) { Log.LogWarning("nose of the Mi-24: " + e.Message); }
        try { HipRack.On(h, Logger); } catch (Exception e) { Log.LogWarning("weapon racks: " + e.Message); }
        try { HipWire.On(h, Logger); } catch (Exception e) { Log.LogWarning("wire aerials: " + e.Message); }
        try { HipJam.On(h, Logger); } catch (Exception e) { Log.LogWarning("side jammer: " + e.Message); }
        // all or nothing: a dead key without the automatic switch would lock the weapons for good
        var lever = AccessTools.Method(typeof(Aircraft), "SetGear", new[] { typeof(bool) }); var change = AccessTools.Method(typeof(Aircraft), "GearStateChanged"); var step = AccessTools.Method(typeof(Aircraft), "FixedUpdate"); var legs = AccessTools.Method(typeof(LandingGear), "LandingGear_OnSetGear");
        if (lever == null || change == null || step == null || legs == null || legCraft == null || fold == null) { Log.LogWarning("the game has changed: the Hips keep the normal gear key"); return; }
        try { h.Patch(step, postfix: M(nameof(Step))); h.Patch(legs, postfix: M(nameof(Contacts))); h.Patch(change, prefix: M(nameof(AtOnce))); h.Patch(lever, prefix: M(nameof(Lever))); }
        catch (Exception e) { h.UnpatchSelf(); Log.LogWarning("the Hips keep the normal gear key: " + e.Message); return; }
        try { if (lampCraft != null && lamp != null && brake != null && text != null && inputs != null) h.Patch(AccessTools.Method(typeof(GearIndicator), "Refresh"), prefix: M(nameof(Lamps))); if (panelCraft != null && panelImg != null && panelTxt != null) h.Patch(AccessTools.Method(typeof(SystemStatusDisplay), "OnSetGear"), postfix: M(nameof(NoLine))); }
        catch (Exception e) { Log.LogWarning("lamps: " + e.Message); }
        Log.LogInfo("Hip and Hind Rules " + Ver + " ready");
    }
    // ---- dials. A needle lies on a pivot with z towards the pilot and points up at 0 degrees; positive is clockwise. Same numbers as own/dials.py (check_dials.py)
    static readonly Dictionary<string, (float[] v, float[] d)> Scale = new Dictionary<string, (float[], float[])>
    {
        ["speed"] = (new[] { 0f, 50f, 450f }, new[] { 0f, 15f, 325f }),
        ["alt"] = (new[] { 0f, 1000f }, new[] { 0f, 360f }),
        ["altk"] = (new[] { 0f, 10000f }, new[] { 0f, 360f }),
        ["radalt"] = (new[] { 0f, 100f, 300f, 500f, 750f }, new[] { 0f, 150f, 205f, 262f, 330f }),
        ["climb"] = (new[] { -30f, -10f, 0f, 10f, 30f }, new[] { -270f, -180f, -90f, 0f, 90f }),
        ["hdg"] = (new[] { 0f, 360f }, new[] { 0f, 360f }),
        ["nr"] = (new[] { 0f, 110f }, new[] { 45f, 375f }),
        ["ng1"] = (new[] { 0f, 110f }, new[] { 45f, 375f }),
        ["ng2"] = (new[] { 0f, 110f }, new[] { 45f, 375f }),
        ["pw1"] = (new[] { 0f, 100f }, new[] { -135f, 135f }),
        ["pw2"] = (new[] { 0f, 100f }, new[] { -135f, 135f }),
        ["fuel"] = (new[] { 0f, 100f }, new[] { -135f, 135f }),
        ["g"] = (new[] { -1f, 4f }, new[] { -135f, 135f }),
        ["ch"] = (new[] { 0f, 12f }, new[] { 0f, 360f }),
        ["cm"] = (new[] { 0f, 60f }, new[] { 0f, 360f }),
        ["ball"] = (new[] { -180f, 180f }, new[] { -180f, 180f }),
        ["pitch"] = (new[] { 0f, 15f }, new[] { -110f, 110f }),
        ["eg1"] = (new[] { 0f, 1200f }, new[] { -135f, 135f }),
        ["eg2"] = (new[] { 0f, 1200f }, new[] { -135f, 135f }),
        ["turn"] = (new[] { -6f, 6f }, new[] { -45f, 45f }),
        ["drift"] = (new[] { -45f, 45f }, new[] { -115f, 115f }),
        ["go"] = (new[] { 0f, 8f }, new[] { -120f, 120f }),
        ["gt"] = (new[] { -50f, 150f }, new[] { -100f, 100f }),
        ["o1"] = (new[] { 0f, 8f }, new[] { -120f, 120f }),
        ["o2"] = (new[] { 0f, 8f }, new[] { -120f, 120f }),
        ["hyd"] = (new[] { 0f, 120f }, new[] { -135f, 135f }),
        ["volt"] = (new[] { 0f, 30f }, new[] { -135f, 135f }),
        ["hx"] = (new[] { -50f, 50f }, new[] { -26f, 26f }), // from here on bars that slide: millimetres instead of degrees
        ["hy"] = (new[] { -50f, 50f }, new[] { -26f, 26f }),
        ["ep1"] = (new[] { 0f, 100f }, new[] { -20f, 20f }),
        ["ep2"] = (new[] { 0f, 100f }, new[] { -20f, 20f }),
    };
    class Needle { public Transform t; public string k; public float at, nose, shown = 999f, size = 1f; public Renderer[] tape; }
    static MaterialPropertyBlock block;
    class Board { public List<Needle> needles = new List<Needle>(); public RotorShaft rotor; public TurbineEngine[] eng = new TurbineEngine[2]; public bool failed; }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Aircraft, Board> boards = new System.Runtime.CompilerServices.ConditionalWeakTable<Aircraft, Board>();
    static FieldInfo craftOf;
    static float On((float[] v, float[] d) q, float x)
    {
        int n = q.v.Length; if (float.IsNaN(x) || x <= q.v[0]) return q.d[0];
        for (int i = 1; i < n; i++) if (x <= q.v[i]) return Mathf.Lerp(q.d[i - 1], q.d[i], (x - q.v[i - 1]) / (q.v[i] - q.v[i - 1]));
        return q.d[n - 1];
    }
    static Board Find(Aircraft a)
    {
        if (boards.TryGetValue(a, out var b)) return b; b = new Board(); boards.Add(a, b);
        // the pilot's dials hang on the cockpit, the gunner's on the nose: a part of its own once the game has taken the hull apart
        var seen = new HashSet<Transform>(); void Take(Component c)
        {
            if (c == null) return;
            foreach (var t in c.GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("HS_ndl_") || !seen.Add(t)) continue; var k = t.name.Substring(t.name.LastIndexOf('_') + 1); if (!Scale.ContainsKey(k)) continue;
                var n = new Needle { t = t, k = k, at = t.localEulerAngles.z };
                if (a.definition.jsonKey == "HS24P") { if (k == "hx" || k == "hy") n.size = 27.4f / 26f; else if (k == "ep1" || k == "ep2") n.size = 17.8f / 20f; } // its two sliding dials are of another size than those of the Mi-8
                b.needles.Add(n);
                if (k == "ball") { var l = new List<Renderer>(); foreach (var r in t.GetComponentsInChildren<Renderer>(true)) if (r.sharedMaterial != null && r.sharedMaterial.name.Contains("horizon")) l.Add(r); if (l.Count > 0) n.tape = l.ToArray(); }
            }
        }
        Take(a.cockpit); foreach (var p in a.partLookup) Take(p);
        // the game takes the hull apart when the aircraft appears: ask its own list of parts, not the main object
        foreach (var p in a.partLookup) { if (p == null) continue; if (b.rotor == null) b.rotor = p.GetComponentInChildren<RotorShaft>(true); var e = p.GetComponent<TurbineEngine>(); if (e == null) continue; if (p.name == "engine_L") b.eng[0] = e; else if (p.name == "engine_R") b.eng[1] = e; }
        return b;
    }
    // speed over the ground: 0 = to the right, 1 = forward
    static float Flat(Aircraft a, int way) { if (a.rb == null) return 0f; var f = Vector3.ProjectOnPlane(a.transform.forward, Vector3.up).normalized; return Vector3.Dot(a.rb.linearVelocity, way == 1 ? f : Vector3.Cross(Vector3.up, f)); }
    static float Hour() { var l = NetworkSceneSingleton<LevelInfo>.i; return l == null ? DateTime.Now.Hour + DateTime.Now.Minute / 60f : l.timeOfDay; }
    static float Value(Aircraft a, Board b, string k)
    {
        TurbineEngine e(int i) => b.eng[i] != null ? b.eng[i] : null; var up = a.transform.up; float height = a.transform.position.GlobalY();
        switch (k)
        {
            case "speed": return a.speed * 3.6f;
            case "alt": return Mathf.Repeat(Mathf.Max(height, 0f), 1000f);
            case "altk": return Mathf.Clamp(height, 0f, 10000f);
            case "radalt": return a.radarAlt;
            case "climb": return a.rb == null ? 0f : a.rb.linearVelocity.y;
            case "hdg": return Mathf.Repeat(a.transform.eulerAngles.y, 360f);
            case "nr": return b.rotor == null ? 0f : Mathf.Abs(b.rotor.GetRPMRatio()) * 100f;
            case "ng1": return e(0) == null ? 0f : e(0).GetRPMRatio() * 100f;
            case "ng2": return e(1) == null ? 0f : e(1).GetRPMRatio() * 100f;
            case "pw1": return e(0) == null || e(0).maxPower <= 0f ? 0f : e(0).currentPower / e(0).maxPower * 100f;
            case "pw2": return e(1) == null || e(1).maxPower <= 0f ? 0f : e(1).currentPower / e(1).maxPower * 100f;
            case "fuel": return a.GetFuelLevel() * 100f;
            case "g": return Vector3.Dot(a.accel + Vector3.up, up);
            // time of day in the mission, not of the computer
            case "ch": return Mathf.Repeat(Hour(), 12f);
            case "cm": return Mathf.Repeat(Hour(), 1f) * 60f;
            // battery 24 V, 27.5 V as soon as an engine drives the generators; the pumps sit on the main gearbox
            case "volt": return 24f + 3.5f * Mathf.Clamp01((Mathf.Max(Value(a, b, "ng1"), Value(a, b, "ng2")) - 40f) / 15f);
            case "hyd": return 64f * Mathf.Clamp01(Value(a, b, "nr") / 45f);
            // rotor pitch from the collective; exhaust heat and oil have no value in the game: they follow engine and rotor speed
            case "pitch": return 1f + 13f * Mathf.Clamp01(a.GetInputs().throttle);
            case "eg1": return Value(a, b, "ng1") * 4f + Value(a, b, "pw1") * 4f;
            case "eg2": return Value(a, b, "ng2") * 4f + Value(a, b, "pw2") * 4f;
            case "go": return 4f * Mathf.Clamp01(Value(a, b, "nr") / 60f);
            case "gt": return 20f + .5f * Value(a, b, "nr") + .1f * (Value(a, b, "pw1") + Value(a, b, "pw2"));
            case "o1": return 4f * Mathf.Clamp01(Value(a, b, "ng1") / 60f);
            case "o2": return 4f * Mathf.Clamp01(Value(a, b, "ng2") / 60f);
            case "ep1": return Value(a, b, "pw1");
            case "ep2": return Value(a, b, "pw2");
            case "turn": return a.rb == null ? 0f : a.rb.angularVelocity.y * Mathf.Rad2Deg;
            case "hx": return Flat(a, 0) * 3.6f;
            case "hy": return Flat(a, 1) * 3.6f;
            case "drift": { float x = Flat(a, 0), y = Flat(a, 1); return x * x + y * y < 4f ? 0f : Mathf.Atan2(x, y) * Mathf.Rad2Deg; }
            case "ball": return Mathf.Abs(a.transform.forward.y) > .98f ? 0f : Vector3.SignedAngle(Vector3.ProjectOnPlane(Vector3.up, a.transform.forward), up, a.transform.forward);
        }
        return 0f;
    }
    static void Dials(Cockpit __instance)
    {
        if (!(craftOf.GetValue(__instance) is Aircraft a) || !Dialled(a)) return; var b = Find(a); if (b.failed) return;
        try { Turn(a, b, 1f - Mathf.Exp(-7f * Time.deltaTime)); } catch (Exception e) { b.failed = true; Log.LogWarning("the dials stand still: " + e); }
    }
    static void Turn(Aircraft a, Board b, float part) // real needles are lazy: only part of the way each frame
    {
        foreach (var n in b.needles) { if (n.t == null) continue; float to = On(Scale[n.k], Value(a, b, n.k)) * n.size; bool across = n.k == "hx"; if (across || n.k == "hy" || n.k == "ep1" || n.k == "ep2") { n.at = Mathf.Lerp(n.at, to, part); n.t.localPosition = across ? new Vector3(-n.at * .001f, 0f, 0f) : new Vector3(0f, n.at * .001f, 0f); continue; } bool round = n.k == "alt" || n.k == "hdg" || n.k == "ball" || n.k == "ch" || n.k == "cm"; if (round) n.at = Mathf.LerpAngle(n.at, to, part); else { if (n.at > 180f && Scale[n.k].d[0] < 0f) n.at -= 360f; n.at = Mathf.Lerp(n.at, to, part); } n.t.localRotation = Quaternion.AngleAxis(n.at, Vector3.forward); if (n.tape != null) Tape(a, n, part); }
    }
    // nose up or down: the tape on the disc slides, 360 degrees = its whole height
    static void Tape(Aircraft a, Needle n, float part)
    {
        n.nose = Mathf.Lerp(n.nose, Mathf.Asin(Mathf.Clamp(a.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg, part); if (Mathf.Abs(n.nose - n.shown) < .02f) return; n.shown = n.nose;
        if (block == null) block = new MaterialPropertyBlock(); foreach (var r in n.tape) { if (r == null) continue; r.GetPropertyBlock(block); block.SetVector("_BaseMap_ST", new Vector4(1f, 1f, 0f, n.nose / 360f)); r.SetPropertyBlock(block); }
    }
    // for the test in the hidden game: sets the needles at once and tells what each one shows
    public static string Probe(Aircraft a) { var b = Find(a); Turn(a, b, 1f); var s = "needles " + b.needles.Count + " rotor " + (b.rotor != null) + " engines " + (b.eng[0] != null) + (b.eng[1] != null) + ":"; foreach (var n in b.needles) if (n.t != null) s += " " + n.t.name.Substring(7) + "=" + Value(a, b, n.k).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "@" + n.at.ToString("0") + (n.tape == null ? "" : "/nose" + n.nose.ToString("0")); return s; }

    static HarmonyMethod M(string n) => new HarmonyMethod(typeof(HipRules), n);

    // the key, the wheel menu and the computer pilot all come through here
    static bool Lever(Aircraft __instance) => !Ours(__instance) || __instance.gearState == LandingGear.GearState.Uninitialized || __instance == mine;
    static void Step(Aircraft __instance)
    {
        var a = __instance; if (!Ours(a) || a.rb == null || a.disabled) return; HipLeg.Move(a); if (!a.LocalSim) return;
        bool up = a.gearState == LandingGear.GearState.LockedRetracted, down = a.gearState == LandingGear.GearState.LockedExtended;
        if ((down && a.radarAlt > Up) || (up && a.radarAlt < Down)) { mine = a; try { a.SetGear(up); } finally { mine = null; } }
    }
    // fixed legs do not travel: straight from one state to the other
    static bool AtOnce(Aircraft __instance, bool gearDeployed)
    {
        if (!Ours(__instance) || __instance.gearState == LandingGear.GearState.Uninitialized) return true;
        __instance.SetGear(gearDeployed ? LandingGear.GearState.LockedExtended : LandingGear.GearState.LockedRetracted); return false;
    }
    // the game switches wheels off when they are "up"; these stay out and must carry her at any time
    static void Contacts(LandingGear __instance)
    {
        if (!(legCraft.GetValue(__instance) is Aircraft a) || !Ours(a)) return; if (!a.remoteSim) __instance.enabled = true; fold.SetValue(__instance, 0f);
    }
    // no wheel lamp, "lower gear" text or voices. The brake lamp stays: these wheels have brakes
    static bool Lamps(GearIndicator __instance)
    {
        if (!(lampCraft.GetValue(__instance) is Aircraft a) || !Ours(a)) return true;
        foreach (var f in new[] { lamp, text }) if (f.GetValue(__instance) is Behaviour b && b && b.enabled) b.enabled = false;
        if (brake.GetValue(__instance) is Behaviour l && l && inputs.GetValue(__instance) is ControlInputs i) { bool on = a.gearState == LandingGear.GearState.LockedExtended && ((a.speed < 1f && i.throttle < .1f) || i.brake > .02f); if (l.enabled != on) l.enabled = on; }
        return false;
    }
    static void NoLine(SystemStatusDisplay __instance)
    {
        if (!(panelCraft.GetValue(__instance) is Aircraft a) || !Ours(a)) return; foreach (var f in new[] { panelImg, panelTxt }) if (f.GetValue(__instance) is Behaviour b && b) b.enabled = false;
    }
}
