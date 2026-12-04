using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;

namespace FoolSfx;

/// <summary>
/// mod 入口。游戏扫描带 [ModInitializer] 的类，调用指定名字的静态方法。
/// </summary>
[ModInitializer(nameof(Init))]
public static class Entry
{
    public static void Init()
    {
        Log.Info("=== FoolSfx 载入 ===");
        try
        {
            Audio.Init();

            var harmony = new Harmony("local.foolsfx");
            harmony.PatchAll(typeof(Entry).Assembly);
            Log.Info("Harmony 补丁已应用");

            Probes.Apply(harmony);
        }
        catch (Exception e)
        {
            Log.Error("初始化失败: " + e);
        }
    }
}
