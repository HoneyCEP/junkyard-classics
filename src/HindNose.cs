// Mi-24: the nose follows the gun picked in the shop. Both noses are built into the craft; the lists of their pieces lie in "HS_nose_sets" under the gun's place (made by mi24p/ed_unity24.py).
// Without this file the 30 mm nose simply stays. Also turns the two rubber fans on the windscreen frames.
using System; using HarmonyLib; using UnityEngine;
public class HindNose : MonoBehaviour
{
    static BepInEx.Logging.ManualLogSource Log; static System.Reflection.FieldInfo first, second;
    Aircraft a; readonly Transform[] fans = new Transform[2]; readonly float[] speed = new float[2]; internal bool turret; internal int shown, hidden;
    public static void On(Harmony h, BepInEx.Logging.ManualLogSource log)
    {
        Log = log; first = AccessTools.Field(typeof(ColorableMount), "colorableRenderers"); second = AccessTools.Field(typeof(ColorableMount), "skinnableRenderers"); var show = AccessTools.Method(typeof(Hardpoint), "ShowPylon", new[] { typeof(bool) });
        if (first == null || second == null || show == null) { log.LogWarning("the game has changed: the Mi-24 keeps the 30 mm nose"); return; }
        h.Patch(show, postfix: new HarmonyMethod(typeof(HindNose), nameof(Shown)));
    }
    static void Shown(Hardpoint __instance, bool weaponLoaded)
    {
        try
        {
            var t = __instance.transform; if (t == null || t.name != "HS_nose_gun") return; var hold = t.Find("HS_nose_sets"); if (hold == null) return; var c = hold.GetComponent<ColorableMount>(); if (c == null) return;
            var m = __instance.GetMount(); var w = weaponLoaded ? m.WeaponMount : null; bool ball = w != null && w.jsonKey == "HS24P_BallYak"; int on = Put(first.GetValue(c) as Renderer[], !ball), off = Put(second.GetValue(c) as Renderer[], ball);
            var a = __instance.part == null ? null : __instance.part.parentUnit as Aircraft; if (a == null) return; if (!a.TryGetComponent<HindNose>(out var n)) { n = a.gameObject.AddComponent<HindNose>(); n.Begin(a, t); } n.turret = ball; n.shown = ball ? off : on; n.hidden = ball ? on : off;
        }
        catch (Exception e) { Log.LogWarning("nose: " + e.Message); }
    }
    static int Put(Renderer[] l, bool on) { int k = 0; if (l != null) foreach (var r in l) if (r != null) { r.enabled = on; k++; } return k; }
    void Begin(Aircraft craft, Transform gun) { a = craft; foreach (var t in a.GetComponentsInChildren<Transform>(true)) if (t.name == "HS_fan_P_axis") fans[0] = t; else if (t.name == "HS_fan_G_axis") fans[1] = t; if (fans[0] == null || fans[1] == null) Log.LogWarning("a cabin fan is missing"); }
    bool Running() { if (a == null || a.disabled) return false; foreach (var e in a.engineStates) { var o = e as UnityEngine.Object; if (o != null && e.GetRPMRatio() > .3f) return true; } return false; }
    void Update()
    {
        bool on = Running(); for (int i = 0; i < 2; i++) // they start with the engines and coast down slowly; the two never run quite alike
        { speed[i] = Mathf.MoveTowards(speed[i], on ? 1 : 0, Time.deltaTime / (on ? 5f : 9f) * (i == 0 ? 1 : .8f)); if (speed[i] > 0 && fans[i] != null) fans[i].Rotate(0, 0, -620 * (i == 0 ? 1 : .92f) * Mathf.SmoothStep(0, 1, speed[i]) * Time.deltaTime, Space.Self); }
    }
    public static string Probe(Unit u) { var n = u == null ? null : u.GetComponent<HindNose>(); return n == null ? "none" : $"{(n.turret ? "turret" : "30mm")} shown={n.shown} hidden={n.hidden} fan={n.speed[0]:F1}"; }
}
