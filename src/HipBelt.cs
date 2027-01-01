// The covered belt of the Super Hip's Yak-B door guns: 14 links lie on a soft curve from the guide on the arm to the feed mouth and follow the gun. Only to look at.
using System; using System.Linq; using HarmonyLib; using UnityEngine;
public class HipBelt : MonoBehaviour
{
    static BepInEx.Logging.ManualLogSource Log; Transform eye, mouth; Transform[] link; Quaternion was = new Quaternion(0, 0, 0, 0); // dot 0: the first look always lays the belt
    public static void On(Harmony h, BepInEx.Logging.ManualLogSource log) { Log = log; h.Patch(AccessTools.Method(typeof(Hardpoint), "SpawnMount"), postfix: new HarmonyMethod(typeof(HipBelt), nameof(Hung))); }
    static void Hung(Hardpoint __instance)
    {
        try
        {
            var t = __instance.transform; var e = t == null ? null : t.Find("HS_belt_eye"); if (e == null) return; // only the Super Hip's two door posts have a guide
            bool yak = t.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r => r.name == "HS_yak_belt"); string feed = "dgun_" + t.name.Substring(t.name.Length - 1) + "_feed"; // the grenade gun has its own box: no belt from the floor
            if (__instance.part != null) foreach (var r in __instance.part.GetComponentsInChildren<MeshRenderer>(true)) if (r.name.Contains(feed)) r.forceRenderingOff = !yak;
            foreach (var r in t.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name == "HS_yak_belt" && r.GetComponent<HipBelt>() == null)
            { var b = r.gameObject.AddComponent<HipBelt>(); b.eye = e; b.link = r.bones; b.mouth = r.transform.parent.GetComponentsInChildren<Transform>(true).First(q => q.name == "HS_yak_mouth"); b.Lay(); }
        }
        catch (Exception e) { Log.LogWarning("belt: " + e.Message); }
    }
    void LateUpdate()
    {
        if (mouth == null || eye == null) { enabled = false; return; }
        var q = Quaternion.Inverse(eye.rotation) * mouth.rotation; if (Mathf.Abs(Quaternion.Dot(q, was)) > .9999995f) return; was = q; Lay(); // nothing to do while the gun stands still
    }
    // all in the frame of the post, so that the links are right however the helicopter moves
    void Lay()
    {
        var h = transform; Vector3 a = h.InverseTransformPoint(eye.position), b = h.InverseTransformPoint(mouth.position), x0 = h.InverseTransformDirection(eye.right), x1 = h.InverseTransformDirection(mouth.right); if (Vector3.Dot(x0, x1) < 0) x1 = -x1;
        float k = (b - a).magnitude * 1.05f; Vector3 u = h.InverseTransformDirection(eye.forward) * k, v = h.InverseTransformDirection(mouth.forward) * k; int n = link.Length;
        for (int i = 0; i < n; i++)
        {
            float t = (i + .5f) / n, t2 = t * t, t3 = t2 * t; var p = (2 * t3 - 3 * t2 + 1) * a + (t3 - 2 * t2 + t) * u + (3 * t2 - 2 * t3) * b + (t3 - t2) * v;
            var d = ((6 * t2 - 6 * t) * (a - b) + (3 * t2 - 4 * t + 1) * u + (3 * t2 - 2 * t) * v).normalized; var x = Vector3.ProjectOnPlane(Vector3.Slerp(x0, x1, t2 * (3 - 2 * t)), d).normalized;
            link[i].localPosition = p; link[i].localRotation = Quaternion.LookRotation(d, Vector3.Cross(d, x));
        }
    }
}
