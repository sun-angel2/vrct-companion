# 进阶说明

**简体中文** | [English](advanced.en.md) | [日本語](advanced.ja.md)

## 双机架构

```
┌────────────────────────────┐      WebSocket       ┌────────────────────────────┐
│ 副机 / 服务器（算力机）       │  ws://<IP>:2231/?token │ 主机（VR 机）                │
│ VRCT + 本地模型权重          │ ───────────────────▶ │ SteamVR + VRChat            │
│ 只跑转写 / 翻译              │  局域网 / 公网 / 云     │ + VRCT Companion            │
└────────────────────────────┘                      └────────────────────────────┘
```

消息类型：`SENT`（麦克风）、`RECEIVED`（扬声器 / OCR）、`CHAT`（打字，VRCT 3.6.x 不广播）。
字段：`message`、`translation[]`、`dst_languages`；本工具自动挑选简体中文译文。

副机需"听到"主机中的 VRChat 才能转写，音频链路在局域网内完成：

```
VRChat → OBS(distroAV) → NDI 流 → 副机 OBS(obs-audio-monitor) → 虚拟声卡 → VRCT
```

主机装 OBS 与 NDI 插件 [distroAV](https://github.com/DistroAV/DistroAV)，采集 VRChat 音频并开 NDI 输出；副机用 OBS 接收该 NDI 源，经 [Exeldro/obs-audio-monitor](https://github.com/exeldro/obs-audio-monitor) 把监听输出送入虚拟声卡（VB-CABLE、Voicemeeter 等），VRCT 的输入设备选它即可。跨公网时可用 [EasyTier](https://github.com/EasyTier/EasyTier) 组建虚拟局域网，详见其[官方文档](https://easytier.cn/)。

## Overlay(VR) 设置项

| 设置 | 说明 |
|---|---|
| 启用单行 / 多行 | 单行贴 HMD 下方，只显示最新一条；多行贴手腕，显示最近 6 条 |
| Tracker | HMD / 左手 / 右手 |
| 位置 X/Y/Z、旋转 X/Y/Z | 厘米 / 度；以默认姿态为 0 基准显示相对偏移 |
| 锁定 | 锁定后 VR 内不可抓取 |
| 不透明度 / UI 缩放 | 0–100% / 50–200% |
| 显示时长 / 淡出时长 | 秒；0 = 常驻 / 不渐隐（多行滑条上限 60s，单行 30s） |
| 只显示译文 | 隐藏原文行 |
| 示例文本 | 按 1s 间隔持续发送示例文本，用于无语音时调试 |

VR 内抓取：激光指向未锁定的面板，按住扳机或侧键拖动，松手自动保存。

## 腕表策略

多行框沿用 VRCT `transform_handle` 的设备相对变换，以 `SetOverlayTransformTrackedDeviceRelative` 锚定小臂，**随手臂与手腕转动**，跟随由 SteamVR 合成器以全帧率完成。

- **尺寸**：0.33 m 宽，字号减半，按文本行数自动加高，保证全部文字入框。
- **默认姿态**：(-9.2, -6.5, 30.9) cm，旋转 (111.5°, 15°, -64.7°)，UI 缩放 88%；翻腕时面板朝头部斜立。
- **零基准**：位置与旋转滑条以各轨道的默认姿态作为 0 基准，只显示相对偏移，重置即归零；各重置按钮数值同步。
- **显隐**：仅看手柄朝向。摇杆朝下（手柄根部朝上，即翻腕看表）显示；摇杆朝上（正手）隐藏。判据为控制器 +Y 的世界竖直分量，≤ -0.25 显示、≥ -0.05 隐藏，带滞回与 0.05s / 0.3s 持续防抖。**显示与隐藏均瞬间切换，无渐变**。正手或垂手时点积为负，自动隐藏，不遮挡世界内容。无消息时不渲染空框。
- **手势追踪**：手占用左右手 role，首个有效姿态按掌心朝下自校准掌法线轴与符号；掌心朝上=显示，朝下=隐藏，与手柄同逻辑。
- **配色**：原文紫 (196, 140, 255)，译文白 (245, 246, 248)，桌面日志同色。
- **字体**：统一 Yu Gothic UI（与 VRCT 一致），Overlay 贴图 2 倍超采样并启用 AntiAliasGridFit，保证字缘锐利。
- **单行**：一次一条消息，原文小字号浅色 + 译文正常字号，按文本自动加高完整入框。

## 示例文本与消息透传

- **示例文本开关**（仿 VRCT）：开启后按 1s 间隔持续向头显发送示例文本，原文与译文相同，并随 UI 语言切换（示例文本 / サンプルテキスト / Sample text）；关闭即停止发送，存量消息按默认显示时长自然淡出。
- **WS 全量透传**：不设关键字过滤，VRCT 输出什么就显示什么，避免误伤正常内容。
- **UI 语言**：简体中文 / 日本語 / English 三档，持久化于配置第 11 行；切换语言时重建设置窗与字体弹窗。

## 性能策略

- 桌面：原生 WinForms + GDI 软渲染，无浏览器内核，窗口显存占用接近 0。
- VR：Overlay 贴图仅在新消息到达时重传 PNG；透明度与淡出经 `SetOverlayAlpha` 在 GPU 侧完成，不逐帧重绘。
- 轮询 10 Hz；朝向判定为单次点积，开销可忽略。

## 编译

系统自带 csc（.NET Framework 4.x），无需 Visual Studio：

```
csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 ^
  /out:VRCTOverlay.exe /r:System.dll /r:System.Drawing.dll ^
  /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll ^
  Program.cs openvr_api.cs
```

`openvr_api.cs` / `openvr_api.dll` 为 Valve 官方 OpenVR 绑定与运行时。
调试截图模式：`VRCTOverlay.exe --demo`（注入示例消息）。

## 配置文件

exe 同目录 `vrctplugin.cfg`（已 gitignore，含 Token，勿提交），按行：

```
1  窗口 X
2  窗口 Y
3  字号 px
4  主机
5  端口
6  Token
7  只显示译文 (0/1)
8  单行参数 CSV
9  多行参数 CSV
10 字体名
11 UI 语言索引 (0 简中 / 1 日 / 2 英)
```

Overlay 参数 CSV 共 13 字段：`enabled, tracker, px, py, pz, rx, ry, rz, locked, opacity, scale, display, fade`（米 / 度 / 秒）。

## Desktop+ 裁剪

窗口无边框，四边四角可拖拽缩放，标题栏双击最大化，可手动置顶；裁掉标题栏只留日志区，即可钉在视野角落。