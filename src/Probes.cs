using System;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Nodes.Audio;

namespace FoolSfx;

/// <summary>
/// 诊断探针 + BGM 重播抑制。手动挂载，失败不影响主补丁。
/// </summary>
internal static class Probes
{
    public static void Apply(Harmony harmony)
    {
        TryPatch(harmony, "TmpSfx.GetPath",
            AccessTools.Method(typeof(TmpSfx), "GetPath"),
            postfix: nameof(GetPathPostfix));

        TryPatchMusicSuppress(harmony);
    }

    /// <summary>拦截 NRunMusicController.UpdateMusic：静音期间禁止重播。</summary>
    static void TryPatchMusicSuppress(Harmony harmony)
    {
        try
        {
            var t = AccessTools.TypeByName("MegaCrit.Sts2.Core.Nodes.Audio.NRunMusicController");
            if (t == null) { Log.Error("[Probe] NRunMusicController 不存在"); return; }

            var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;
            int count = 0;
            foreach (var m in t.GetMethods(flags))
            {
                if (m.Name != "UpdateMusic") continue;
                harmony.Patch(m, prefix: new HarmonyMethod(
                    typeof(Probes).GetMethod(nameof(UpdateMusicPrefix), BindingFlags.Static | BindingFlags.NonPublic)));
                count++;
            }
            Log.Info("[Probe] UpdateMusic 抑制已挂载 x" + count);
        }
        catch (Exception e)
        {
            Log.Error("[Probe] UpdateMusic 挂载失败: " + e.Message);
        }
    }

    private static bool UpdateMusicPrefix()
    {
        try
        {
            if (Audio.BgmMuted)
            {
                Log.Info("[BGM] UpdateMusic 被抑制（保持静音）");
                return false;
            }
        }
        catch { }
        return true;
    }

    private static void TryPatch(Harmony harmony, string label, MethodBase target, string prefix = null, string postfix = null)
    {
        if (target == null) { Log.Error("[Probe] 目标方法不存在: " + label); return; }
        try
        {
            harmony.Patch(target,
                prefix: prefix == null ? null : new HarmonyMethod(typeof(Probes).GetMethod(prefix, BindingFlags.Static | BindingFlags.NonPublic)),
                postfix: postfix == null ? null : new HarmonyMethod(typeof(Probes).GetMethod(postfix, BindingFlags.Static | BindingFlags.NonPublic)));
            Log.Info("[Probe] 已挂: " + label);
        }
        catch (Exception e)
        {
            Log.Error("[Probe] 挂载失败 " + label + ": " + e.Message);
        }
    }

    private static void GetPathPostfix(object __result)
    {
        try { Log.Info("[TmpSfx.GetPath] -> " + __result); } catch { }
    }
}
