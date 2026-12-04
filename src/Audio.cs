using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Nodes.Audio;

namespace FoolSfx;

public static class Audio
{
    static readonly Dictionary<string, AudioStreamWav> Cache = new(StringComparer.OrdinalIgnoreCase);
    static AudioStreamPlayer _player;
    static string _modDir;
    static float _bgmVolume = 1f;
    static bool _bgmMuted;
    static string _lastScene = "";
    static string _currentKey = "";

    const float GainDb = 6.02f;

    public static string ModDir => _modDir ??= ResolveModDir();

    static string ResolveModDir()
    {
        try
        {
            var loc = typeof(Audio).Assembly.Location;
            if (!string.IsNullOrEmpty(loc)) return Path.GetDirectoryName(loc);
        }
        catch { }
        return AppContext.BaseDirectory;
    }

    public static void Init()
    {
        var tree = Engine.GetMainLoop() as SceneTree;
        if (tree == null) { Log.Error("拿不到 SceneTree，音频无法挂载"); return; }

        _player = new AudioStreamPlayer { Bus = "Master", VolumeDb = GainDb };
        tree.Root.AddChild(_player);

        _player.Finished += OnPlaybackFinished;

        try { tree.Connect("tree_changed", Callable.From(OnSceneChanged)); }
        catch (Exception e) { Log.Error("场景信号挂载失败: " + e.Message); }

        StartSceneWatch(tree);
        Log.Info("播放器已挂载，音量 +6dB，mod 目录 = " + ModDir);
    }

    /// <summary>第四段自然播完 → 恢复 BGM（只对 all3 生效）。</summary>
    static void OnPlaybackFinished()
    {
        try
        {
            if (_currentKey != "all3") return;
            _currentKey = "";
            if (!_bgmMuted) return;
            Log.Info("[BGM] 第四段播完 -> 恢复");
            RestoreBgm();
        }
        catch (Exception e) { Log.Error("OnPlaybackFinished: " + e.Message); }
    }

    static void StartSceneWatch(SceneTree tree)
    {
        try
        {
            var t = tree.CreateTimer(0.5, false);
            t.Timeout += () => { OnSceneChanged(); StartSceneWatch(tree); };
        }
        catch (Exception e) { Log.Error("场景轮询失败: " + e.Message); }
    }

    static void OnSceneChanged()
    {
        try
        {
            string name = "";
            var tree = Engine.GetMainLoop() as SceneTree;
            if (tree != null && tree.CurrentScene != null) name = tree.CurrentScene.Name.ToString();

            if (name == _lastScene) return;
            _lastScene = name;

            if (name.Contains("MainMenu") || name.Contains("CharacterSelect")
                || name.Contains("Settings") || name.Contains("Credits") || name.Contains("Modding"))
            {
                Stop();
                RestoreBgm();
                Log.Info("[Scene] " + name + " -> stop audio, restore bgm");
            }
        }
        catch { }
    }

    static void ApplyBgmVolume(float v)
    {
        try
        {
            var inst = NAudioManager.Instance;
            if (inst != null) inst.SetBgmVol(v);
        }
        catch (Exception e) { Log.Error("SetBgmVol 失败: " + e.Message); }
    }

    /// <summary>在场景树里找 NRunMusicController（局内音乐控制器）。</summary>
    static NRunMusicController FindMusicController()
    {
        try
        {
            var tree = Engine.GetMainLoop() as SceneTree;
            return FindNode(tree?.Root, typeof(NRunMusicController)) as NRunMusicController;
        }
        catch { return null; }
    }

    static Node FindNode(Node root, Type t)
    {
        if (root == null) return null;
        if (t.IsInstanceOfType(root)) return root;
        foreach (var c in root.GetChildren())
        {
            var r = FindNode(c as Node, t);
            if (r != null) return r;
        }
        return null;
    }

    /// <summary>是否处于静音 BGM 状态（UpdateMusic 抑制用）。</summary>
    public static bool BgmMuted => _bgmMuted;

    /// <summary>掐掉局内 BGM：停音乐事件 + 压全局音量 + 抑制重播（见 Probes）。</summary>
    public static void StopBgm()
    {
        _bgmMuted = true;
        ApplyBgmVolume(0f);
        try
        {
            var mc = FindMusicController();
            if (mc != null)
            {
                mc.StopMusic();
                Log.Info("[BGM] StopMusic + vol 0（重播已抑制）");
                return;
            }
            Log.Info("[BGM] 没找到 NRunMusicController，只压了音量");
        }
        catch (Exception e) { Log.Error("[BGM] StopMusic: " + e.Message); }
    }

    /// <summary>恢复局内 BGM：解除抑制 + 恢复音量 + 让控制器重新选曲。</summary>
    public static void RestoreBgm()
    {
        _bgmMuted = false;
        ApplyBgmVolume(_bgmVolume);
        try
        {
            var mc = FindMusicController();
            if (mc != null)
            {
                var mi = typeof(NRunMusicController).GetMethod("UpdateMusic",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (mi != null)
                {
                    var args = new object[mi.GetParameters().Length];
                    mi.Invoke(mc, args);
                    Log.Info("[BGM] UpdateMusic 恢复");
                    return;
                }
            }
        }
        catch (Exception e) { Log.Error("[BGM] Restore: " + e.Message); }
    }

    public static void Stop()
    {
        try { if (_player != null) _player.Stop(); } catch { }
    }

    /// <summary>掐掉第四段并立刻接回原本的 BGM（点击结束回合时用）。</summary>
    public static void CutAndRestoreBgm()
    {
        Stop();
        RestoreBgm();
        Log.Info("[Cut] 停第四段 + 恢复 BGM");
    }

    /// <summary>延迟 delaySec 秒后：掐 BGM + 播第四段。</summary>
    public static void PlayAll3After(double delaySec)
    {
        try
        {
            var tree = Engine.GetMainLoop() as SceneTree;
            if (tree == null) { StopBgm(); Play("all3", true, false); return; }

            var t = tree.CreateTimer(delaySec, false);
            t.Timeout += () =>
            {
                try
                {
                    Log.Info("[All3] 三种音效播放完毕，接第四段");
                    StopBgm();
                    Play("all3", true, false);
                }
                catch (Exception e) { Log.Error("[All3] 异常: " + e); }
            };
        }
        catch (Exception e) { Log.Error("PlayAll3After 失败: " + e.Message); }
    }

    public static void Play(string key, bool interrupt = true, bool stopGameSfx = true)
    {
        if (_player == null) return;
        var stream = Load(key);
        if (stream == null) { Log.Error("找不到音频文件: " + key + ".wav"); return; }
        if (interrupt)
        {
            try { _player.Stop(); } catch { }
            if (stopGameSfx) StopGameSfx();
        }
        _player.Stream = stream;
        _player.VolumeDb = GainDb;
        _currentKey = key;
        _player.Play();
    }

    static void StopGameSfx()
    {
        try
        {
            var inst = NDebugAudioManager.Instance;
            if (inst != null) inst.StopAll();
        }
        catch (Exception e) { Log.Error("StopAll 失败: " + e.Message); }
    }

    static AudioStreamWav Load(string key)
    {
        if (Cache.TryGetValue(key, out var cached)) return cached;
        var path = Path.Combine(ModDir, key + ".wav");
        if (!File.Exists(path))
        {
            path = Path.Combine(ModDir, key + ".WAV");
            if (!File.Exists(path)) return null;
        }
        var stream = ParseWav(File.ReadAllBytes(path));
        if (stream != null) Cache[key] = stream;
        return stream;
    }

    static AudioStreamWav ParseWav(byte[] data)
    {
        if (data.Length < 44 || data[0] != 'R' || data[1] != 'I' || data[2] != 'F' || data[3] != 'F') return null;

        int channels = 1, rate = 44100, bits = 16;
        int dataOffset = -1, dataLen = 0;

        int pos = 12;
        while (pos + 8 <= data.Length)
        {
            var id = System.Text.Encoding.ASCII.GetString(data, pos, 4);
            var size = BitConverter.ToInt32(data, pos + 4);
            if (id == "fmt " && pos + 8 + 16 <= data.Length)
            {
                channels = BitConverter.ToInt16(data, pos + 10);
                rate = BitConverter.ToInt32(data, pos + 12);
                bits = BitConverter.ToInt16(data, pos + 22);
            }
            else if (id == "data") { dataOffset = pos + 8; dataLen = size; break; }
            pos += 8 + size + (size & 1);
        }

        if (dataOffset < 0 || dataLen <= 0) return null;
        dataLen = Math.Min(dataLen, data.Length - dataOffset);

        byte[] pcm;
        if (bits == 16)
        {
            pcm = new byte[dataLen];
            Array.Copy(data, dataOffset, pcm, 0, dataLen);
        }
        else if (bits == 24)
        {
            int frames = dataLen / 3;
            pcm = new byte[frames * 2];
            for (int i = 0; i < frames; i++)
            {
                int o = dataOffset + i * 3;
                int v = data[o] | (data[o + 1] << 8) | (data[o + 2] << 16);
                if ((v & 0x800000) != 0) v -= 0x1000000;
                short s = (short)(v >> 8);
                pcm[i * 2] = (byte)(s & 0xFF);
                pcm[i * 2 + 1] = (byte)((s >> 8) & 0xFF);
            }
        }
        else if (bits == 8)
        {
            pcm = new byte[dataLen * 2];
            for (int i = 0; i < dataLen; i++)
            {
                short s = (short)((data[dataOffset + i] - 128) << 8);
                pcm[i * 2] = (byte)(s & 0xFF);
                pcm[i * 2 + 1] = (byte)((s >> 8) & 0xFF);
            }
        }
        else return null;

        return new AudioStreamWav
        {
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = rate,
            Stereo = channels >= 2,
            Data = pcm
        };
    }
}