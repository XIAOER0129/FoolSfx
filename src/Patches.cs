using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Nodes.Audio;

namespace FoolSfx;

/// <summary>
/// 三旋律计数。三种都响过 → 2.5 秒后（三音效播完）播第四段。
/// </summary>
internal static class MelodyTracker
{
    static bool _wa, _cho, _ki, _fired;

    public static void Reset()
    {
        _wa = _cho = _ki = false;
        _fired = false;
        Log.Info("[Melody] 计数清零（新回合）");
    }

    public static void Add(string kind)
    {
        if (kind == "wa") _wa = true;
        else if (kind == "cho") _cho = true;
        else if (kind == "ki") _ki = true;

        Log.Info($"[Melody] wa={_wa} cho={_cho} ki={_ki}");

        if (_wa && _cho && _ki && !_fired)
        {
            _fired = true;
            Log.Info("[Melody] 三种集齐，2.5 秒后接第四段");
            Audio.PlayAll3After(2.5);
        }
    }
}

/// <summary>
/// 临时音效通道：
/// - enemy_turn  → 点击结束回合：掐断第四段 + 接回原本 BGM
/// - player_turn → 新回合：清零 + 掐音效 + 恢复 BGM
/// - fool/wah|cho|ki → 兜底替换
/// </summary>
[HarmonyPatch(typeof(NDebugAudioManager), "Play")]
internal static class Patch_Play
{
    [HarmonyPrefix]
    private static bool Prefix(NDebugAudioManager __instance, string streamName)
    {
        try
        {
            if (string.IsNullOrEmpty(streamName)) return true;

            if (streamName.Contains("enemy_turn"))
            {
                Audio.CutAndRestoreBgm();
                return true;
            }

            if (streamName.Contains("player_turn"))
            {
                MelodyTracker.Reset();
                Audio.Stop();
                Audio.RestoreBgm();
                return true;
            }

            if (streamName.Contains("fool/wah")) { Audio.Play("wah"); return false; }
            if (streamName.Contains("fool/cho")) { Audio.Play("cho"); return false; }
            if (streamName.Contains("fool/ki"))  { Audio.Play("ki");  return false; }
        }
        catch (Exception e) { Log.Error("Patch_Play 异常: " + e); }
        return true;
    }
}

/// <summary>
/// 主通路：FMOD 事件 fugitive_wa|cho|ki。
/// 只做替换 + 计数，不碰 BGM。
/// </summary>
[HarmonyPatch]
internal static class Patch_PlayOneShot
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        var t = AccessTools.TypeByName("MegaCrit.Sts2.Core.Nodes.Audio.NAudioManager");
        if (t == null) yield break;
        foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            if (m.Name == "PlayOneShot") yield return m;
        }
    }

    [HarmonyPrefix]
    private static bool Prefix(string path)
    {
        try
        {
            if (string.IsNullOrEmpty(path)) return true;

            if (path.Contains("fugitive_wa"))
            {
                Log.Info("[Hit] fugitive_wa -> wah.wav");
                MelodyTracker.Add("wa");
                Audio.Play("wah", true, false);
                return false;
            }
            if (path.Contains("fugitive_cho"))
            {
                Log.Info("[Hit] fugitive_cho -> cho.wav");
                MelodyTracker.Add("cho");
                Audio.Play("cho", true, false);
                return false;
            }
            if (path.Contains("fugitive_ki"))
            {
                Log.Info("[Hit] fugitive_ki -> ki.wav");
                MelodyTracker.Add("ki");
                Audio.Play("ki", true, false);
                return false;
            }
        }
        catch (Exception e) { Log.Error("Patch_PlayOneShot 异常: " + e); }
        return true;
    }
}

/// <summary>打出稀有卡 哇啾叽 → 掐 BGM 直接放第四段。</summary>
[HarmonyPatch(typeof(CardModel), "OnPlayWrapper")]
internal static class Patch_OnPlayWrapper
{
    [HarmonyPostfix]
    private static void Postfix(CardModel __instance)
    {
        try
        {
            if (__instance == null) return;
            if (__instance is WahChoKi)
            {
                Log.Info("[Card] WahChoKi -> 掐 BGM + all3.wav");
                Audio.StopBgm();
                Audio.Play("all3", true, false);
            }
        }
        catch (Exception e) { Log.Error("Patch_OnPlayWrapper 异常: " + e); }
    }
}
