using System;
using System.IO;

namespace FoolSfx;

/// <summary>简单日志：写 mod 目录下的 foolsfx.log，方便在没有控制台时排查。</summary>
public static class Log
{
    static readonly object Gate = new();
    static string FilePath => Path.Combine(Audio.ModDir ?? AppContext.BaseDirectory, "foolsfx.log");

    public static void Info(string msg) => Write("INFO", msg);
    public static void Error(string msg) => Write("ERROR", msg);

    static void Write(string level, string msg)
    {
        var line = $"[{DateTime.Now:HH:mm:ss.fff}] [{level}] {msg}";
        try { Godot.GD.Print(line); } catch { }
        try
        {
            lock (Gate) File.AppendAllText(FilePath, line + Environment.NewLine);
        }
        catch { }
    }
}
