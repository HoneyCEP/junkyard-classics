// Computer pilots of the Super Hip (HS8G) holding the laser on their RK-2V Barrier missiles until impact.
// The game's AIHeloCombatState has no activeLaserGuidedMissiles wait (unlike AIPilotCombatModes for jets):
// it clears targetList every 2.5 s to fire another salvo and clears it again when ammo reaches 0, dropping the laser
// long before a 25-second Barrier reaches 7.5 km. Touches only AI-flown HS8G with live HS8G_RK2V missiles in the air.
// Drop into FlightTrio/plugin/ and call HipBarrier.On(h, Logger) from HipRules.Awake().
using System; using System.Reflection; using HarmonyLib; using UnityEngine;
public static class HipBarrier
{
    const string CRAFT = "HS8G", MISSILE = "HS8G_RK2V";
    static FieldInfo fCraft, fTarget, fKnown, fDist, fDest, fReact, fReactTime, fBreak;
    static MethodInfo mSetMode; static object modeMissiles;

    public static void On(Harmony h, BepInEx.Logging.ManualLogSource log)
    {
        var ai = typeof(AIHeloCombatState); var bs = typeof(PilotBaseState);
        fCraft = AccessTools.Field(bs, "aircraft"); fDest = AccessTools.Field(bs, "destination"); fReact = AccessTools.Field(bs, "reactingToMissiles");
        fTarget = AccessTools.Field(ai, "currentTarget"); fKnown = AccessTools.Field(ai, "targetKnownPosition"); fDist = AccessTools.Field(ai, "targetDist");
        fReactTime = AccessTools.Field(ai, "missileReactTime"); fBreak = AccessTools.Field(ai, "breakOffTimer");
        mSetMode = AccessTools.Method(ai, "SetCombatMode");
        var modeType = AccessTools.Inner(ai, "CombatMode");
        var mUse = AccessTools.Method(ai, "UseMissiles"); var mAssess = AccessTools.Method(ai, "AssessHQTargets"); var mChoose = AccessTools.Method(ai, "ChooseCombatMode");
        if (fCraft == null || fDest == null || fReact == null || fTarget == null || fKnown == null || fDist == null || fReactTime == null || fBreak == null || mSetMode == null || modeType == null || mUse == null || mAssess == null || mChoose == null)
        { log.LogWarning("the game has changed: Super Hip AI will not hold laser for Barrier"); return; }
        modeMissiles = Enum.Parse(modeType, "UsingMissiles");
        HarmonyMethod M(string n) => new HarmonyMethod(typeof(HipBarrier), n);
        h.Patch(mUse, prefix: M(nameof(BeforeUse)));
        h.Patch(mAssess, prefix: M(nameof(BeforeAssess)));
        h.Patch(mChoose, prefix: M(nameof(BeforeChoose)));
    }

    static bool Holding(AIHeloCombatState s, out Aircraft a, out Unit live)
    {
        live = null; a = fCraft.GetValue(s) as Aircraft;
        if (a == null || a.disabled || a.Player != null || a.definition == null || a.definition.jsonKey != CRAFT) return false;
        var st = a.weaponManager != null ? a.weaponManager.currentWeaponStation : null;
        if (st != null && st.SalvoInProgress) return false;
        var list = a.weaponManager != null ? a.weaponManager.GetTargetList() : null;
        if (list == null || list.Count == 0) return false;
        for (int i = 0; i < list.Count; i++) { var u = list[i]; if (u != null && !u.disabled) { live = u; break; } }
        if (live == null) return false;
        var all = UnitRegistry.allUnits;
        for (int i = 0; i < all.Count; i++)
        {
            var m = all[i] as Missile;
            if (m != null && !m.disabled && m.owner == a && m.definition != null && m.definition.jsonKey == MISSILE) return true;
        }
        return false;
    }

    static bool BeforeUse(AIHeloCombatState __instance)
    {
        if (!Holding(__instance, out var a, out var live)) return true;
        var pos = live.GlobalPosition(); float dist = (float)fDist.GetValue(__instance);
        if (dist <= 0f || dist > 20000f) dist = FastMath.Distance(pos, a.GlobalPosition());
        fTarget.SetValue(__instance, live); fKnown.SetValue(__instance, pos);
        fDest.SetValue(__instance, pos + Vector3.up * dist * 0.0005f * 12.5f);
        return false;
    }

    static bool BeforeAssess(AIHeloCombatState __instance) => !Holding(__instance, out _, out _);

    static bool BeforeChoose(AIHeloCombatState __instance)
    {
        if (!Holding(__instance, out var a, out var live)) return true;
        if (fReact.GetValue(__instance) != null && (float)fReactTime.GetValue(__instance) <= 0f) return true;
        if ((float)fBreak.GetValue(__instance) > 0f) return true;
        fTarget.SetValue(__instance, live); fKnown.SetValue(__instance, live.GlobalPosition());
        mSetMode.Invoke(__instance, new[] { modeMissiles });
        return false;
    }
}
