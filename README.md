# 老北京愚者 · FoolSfx

> **下载：** [FoolSfx-v0.2.0.zip](https://github.com/XIAOER0129/FoolSfx/releases/download/v0.2.0/FoolSfx-v0.2.0.zip) （约 4 MB，含 dll + 4 个 wav + 说明）


《杀戮尖塔 2》角色「愚者」(The Fool) 的音效替换 Mod。
把游戏原版的 **哇 / 啾 / 叽** 三个旋律音效换成《门楼》片段，并加上一整套按回合、按场景联动的播放逻辑。

---

## 一、装什么

把下面这些文件放进游戏的 mods 目录：

```
mods\FoolSfx\
  ├─ FoolSfx.dll       ← mod 本体（必需）
  ├─ FoolSfx.json      ← mod 清单（必需）
  ├─ wah.wav           ← 哇
  ├─ cho.wav           ← 啾
  ├─ ki.wav            ← 叽
  └─ all3.wav          ← 第四段（三旋律集齐时播放）
```

**mods 目录位置**（Steam 版）：

```
D:\Steam\steamapps\common\Slay the Spire 2\mods\FoolSfx\
```

> 注意：`%APPDATA%\SlayTheSpire2\mods` **不会被扫描**，必须放在游戏安装目录下。

## 二、怎么用

启动游戏，用愚者开局，正常出牌即可，没有额外按键。

## 三、功能

### 1. 三个旋律音效替换

| 游戏原事件 | 替换成 | 音量 |
|---|---|---|
| `event:/sfx/characters/fugitive/fugitive_wa` | `wah.wav` | +6 dB（约 200%） |
| `event:/sfx/characters/fugitive/fugitive_cho` | `cho.wav` | 同上 |
| `event:/sfx/characters/fugitive/fugitive_ki` | `ki.wav` | 同上 |

（`fugitive` 是愚者的内部代号，不是另一个角色。）

### 2. 三旋律集齐 → 播第四段

同一回合内三种旋律都响过之后：

```
第三个音效播完（延迟 2.5 秒）
  → 掐掉当前 BGM
  → 播放 all3.wav（约 20.5 秒）
  → 播完自动恢复 BGM
```

### 3. 点击结束回合 → 立刻掐断第四段

如果第四段还在响，点结束回合时会：

```
停止第四段 → 立刻把原本的 BGM 接回来
```

### 4. 场景联动

| 场景 | 行为 |
|---|---|
| 新回合开始 | 清空旋律计数、停掉正在播的音频、恢复 BGM |
| 回到主菜单 / 选人 / 设置 | 停掉音频、恢复 BGM |
| 打稀有卡「哇啾叽」 | 掐 BGM 直接播第四段 |

## 四、技术原理

全部通过 Harmony 补丁挂到游戏的以下入口：

| 目标 | 用途 |
|---|---|
| `NAudioManager.PlayOneShot(path, ...)` | **主通路**：拦 `fugitive_wa/cho/ki`，替换成 mod 里的 wav |
| `NDebugAudioManager.Play(streamName)` | 兜底通道 + `player_turn` / `enemy_turn` 回合事件 |
| `CardModel.OnPlayWrapper(...)` | 出牌后处理「哇啾叽」稀有卡 |
| `NRunMusicController.UpdateMusic()` | 静音期间抑制 BGM 重播 |

音频由 mod 自己的 `AudioStreamPlayer` 播放，直接从 mod 目录读 wav，不经过游戏的资源系统，所以改音效不需要动 pck。

`Audio` 支持解析 8 / 16 / 24 bit PCM WAV，统一转成 16 bit 提交给 Godot。

## 五、自己编译

需要：

- .NET SDK（能编译 `net9.0` 即可）
- 游戏目录里的 `sts2.dll`、`GodotSharp.dll`、`0Harmony.dll`

编译：

```cmd
cd src
dotnet build -c Release
```

产物在 `bin\Release\net9.0\FoolSfx.dll`，连同 `FoolSfx.json` 和 4 个 wav 一起放回 mods 目录。

`rebuild_all.cmd` 是一键脚本：编译 → 同步到 `deploy\` → 装进 mods 目录。

> 工程文件 `FoolSfx.csproj` 里写的是本机路径，换机器需要改 `HintPath`。

## 六、已知限制

1. **只对愚者生效**：`fugitive_*` 是愚者专属事件，其他角色的旋律不受影响。
2. **第四段的恢复靠事件**：第四段自然播完时会收到播放器的 `Finished` 事件恢复 BGM；如果中途被其他音效打断，BGM 会在下一次「新回合 / 结束回合 / 回主菜单」时恢复。
3. **`src` 里的源码比 `FoolSfx.dll` 新一轮**：源码里还包含「BGM 抑制」的改动，但未重新编译验证。想用最新源码就自己 `dotnet build` 一次。
4. **音量写死 +6 dB**：觉得不够或太响，改 `src\Audio.cs` 里的 `GainDb` 常量。
5. **BGM 静音依赖游戏 API**：`NRunMusicController.StopMusic()` + `UpdateMusic()` 抑制 + 全局音量三者同时作用，不同游戏版本行为可能变化。

## 七、调试

mod 会在自己目录下写 `foolsfx.log`，关键日志：

| 日志 | 含义 |
|---|---|
| `[Hit] fugitive_wa -> wah.wav` | 命中并替换 |
| `[Melody] wa=True cho=True ki=True` | 旋律计数 |
| `[Melody] 三种集齐，2.5 秒后接第四段` | 集齐 |
| `[All3] 三种音效播放完毕，接第四段` | 第四段开始 |
| `[BGM] StopMusic + vol 0（重播已抑制）` | 掐 BGM |
| `[BGM] UpdateMusic 被抑制（保持静音）` | 游戏试图重播但被拦住 |
| `[BGM] 第四段播完 -> 恢复` | 第四段结束，恢复 |
| `[Cut] 停第四段 + 恢复 BGM` | 点击结束回合时的掐断 |
| `[Scene] MainMenu -> stop audio, restore bgm` | 回主菜单 |

出问题先看这个文件。

## 八、文件和来源

```
FoolSfx.dll / FoolSfx.json      mod 本体（编译产物）
wah.wav / cho.wav / ki.wav      三旋律片段（剪自《门楼》）
all3.wav                        第四段（约 20.5 秒）
src\                            完整源码（C# / .NET 9）
```

音频原始素材与剪辑工程见同目录的「杀戮尖塔2-愚者音效」文件夹。
