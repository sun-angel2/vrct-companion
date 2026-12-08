<div align="center">

<img src="docs/img/icon.png" alt="VRCT Companion Icon" width="160">

[![Release](https://img.shields.io/github/v/release/sun-angel2/vrct-companion)](https://github.com/sun-angel2/vrct-companion/releases)
[![Downloads](https://img.shields.io/github/downloads/sun-angel2/vrct-companion/total)](https://github.com/sun-angel2/vrct-companion/releases)
[![License](https://img.shields.io/github/license/sun-angel2/vrct-companion)](LICENSE)
[![Stars](https://img.shields.io/github/stars/sun-angel2/vrct-companion)](https://github.com/sun-angel2/vrct-companion/stargazers)
[![Gitee](https://img.shields.io/badge/Gitee-镜像仓库-c71d23?logo=gitee)](https://gitee.com/he-yang-Arashi/vrct-companion)

**简体中文** | [English](README.en.md) | [日本語](README.ja.md)

### 把另一台电脑上 VRCT 的转写与翻译，实时显示在你跑 VRChat 的这台电脑上。

</div>

## 它解决什么问题

**VRCT 的本地模型和 VRChat 抢同一块显卡的显存，同机同跑必然掉帧——本工具把识别与翻译挪到另一台电脑，主机只负责渲染。**

适合这样的场景：已经在用 VRCT 做实时翻译，但一开模型帧数就掉；或者手头正好有一台闲置／低配机器，想让它在后台专职跑识别与翻译。

- **双机分工**：副机跑 VRCT 与模型权重，主机跑 SteamVR + VRChat，互不争抢
- **零显存负担**：原生 WinForms + SteamVR Overlay，不开浏览器，窗口显存占用接近 0
- **腕上字幕**：翻腕即现、随腕转动，原文紫／译文白一眼分清，不挡画面
- **不打扰社交**：只在本机与头显显示，绝不往 VRChat 聊天框发消息
- **如实透传**：WS 消息全量转发不做过滤，VRCT 输出什么就显示什么
- **开箱即用**：单个 exe，免安装；界面支持简体中文／日本語／English

## 界面一览

<img src="docs/img/main_window.png" alt="主界面" width="80%">

*桌面窗口：左侧是收发的消息流，右侧是连接与显示参数。运行 `VRCTOverlay.exe --demo` 可在没有 VRCT 的情况下先看界面。*

## 双机部署与音频流

- **主机（高性能电脑）**：运行 VRChat 与 VRCT Companion，负责渲染与字幕显示。
- **副机（基础配置即可）**：只跑 VRCT 与本地语言模型权重，可长期待机、随用随醒，局域网或公网接入均可。
- **音频流**：副机上的 VRCT 需要"听到"主机里的 VRChat，音频在局域网内完成转发，不经过公网。

  ```
  VRChat → OBS(distroAV) → NDI 流 → 副机 OBS(obs-audio-monitor) → 虚拟声卡 → VRCT → WS → 主机字幕
  ```

  1. **主机**：装 OBS，加装 NDI 插件 [distroAV](https://github.com/DistroAV/DistroAV)（即原 obs-ndi），把 VRChat 的音频采集进 OBS 并开启 NDI 输出。
  2. **副机**：用 OBS 的 NDI Source 接收这一路，再配 [Exeldro/obs-audio-monitor](https://github.com/exeldro/obs-audio-monitor) 把它的监听输出指定到虚拟声卡（VB-CABLE、Voicemeeter 一类，虚拟麦克风或虚拟扬声器都行）。
  3. **VRCT**：输入设备选这块虚拟声卡，识别与翻译结果照常经 WebSocket 回到主机渲染成字幕。

  具体接线不再展开，按各自软件的设备列表对号入座即可。

- **公网可选**：用 [EasyTier](https://github.com/EasyTier/EasyTier) 将两台设备拉入同一虚拟局域网，NDI 与 WebSocket 即可按局域网方式工作。用法见 [EasyTier 官方文档](https://easytier.cn/)，此处不再展开。

## 快速开始

**准备**

- **副机**：装好 VRCT 本体，并跑通它自带的模型（转写和翻译都要能出结果）。
- **主机**：Windows 10/11，装好 SteamVR 与 VRChat。本工具免安装，解压即用，也不需要在主机上装 VRCT。
- **只想先看界面**：直接运行 `VRCTOverlay.exe --demo`，不必连任何后端。

**三步接通**

1. **副机**：运行 VRCT → 设置 → WebSocket 服务器，主机地址填**副机自身可达 IP**（如 `192.168.10.102`），端口 `2231`，复制 Token；打开转写发送／接收开关。
2. **主机**：下载 [Release](https://github.com/sun-angel2/vrct-companion/releases) 解压，运行 `VRCTOverlay.exe` → 配置 → 连接，填入上述 IP、端口与 Token。
3. 副机说话，主机桌面即刻出现原文与译文；启动 SteamVR 后，VR 内同步显示。

## VR 内使用

- **单行字幕**位于视野下方，一次显示一条消息：原文小字号、译文正常字号，并随文本量自动加高，长句不会溢框。
- **多行面板**呈腕表形态锚定在左腕（默认实测位 `-9.2 / -6.5 / 30.9 cm`，旋转 `111.5° / 15° / -64.7°`，缩放 `88%`），随手腕转动、全帧率跟随，最多显示最近 6 条。
- **显隐**：翻腕（摇杆朝下、手柄根部朝上）瞬间显示，正手（摇杆朝上）瞬间隐藏，无渐变过渡，带防抖避免闪烁；兼容手势追踪（掌心朝上显示、朝下隐藏）。
- **配色**：原文紫、译文白，色差清晰，桌面日志同色。
- **字体**：统一 Yu Gothic UI（与 VRCT 一致），贴图 2 倍超采样，字缘锐利不虚。
- **调参**：位置、旋转滑条以默认姿态为 0 基准显示相对偏移，圆球平滑移动并有 5 倍数吸附，支持滚轮、方向键微调与右侧数值框直接输入；各重置按钮同步归零。
- **示例文本开关**：开启后按 1 秒间隔持续向头显发送示例文本（原文与译文相同，随 UI 语言显示），便于校准显示效果；关闭即停止发送，存量消息按默认时长自然淡出。
- **其他**：WS 消息全量透传不做过滤；UI 语言支持简体中文／日本語／English 三档；多行显示时长设为 0 表示常驻，滑条上限 60 秒。
- 激光指向未锁定的面板，按住扳机或侧键即可拖动位置；配置页可锁定、重置，并调整不透明度、缩放、显示时长与淡出时长。
- 桌面窗口可缩放、可手动置顶，方便配合 Desktop+ 裁剪钉住。

<img src="docs/img/vr_wrist.png" alt="手腕字幕示意（概念图）" width="70%">

*手腕 Overlay 概念示意，非实机截图。*

## 常见问题

- **连不上**：VRCT 的 WS 主机不能填 `127.0.0.1` 或 `0.0.0.0`，须填副机自身可达 IP；同时检查防火墙入站规则。
- **连上但没消息**：VRCT 中对应的转写开关未开启；打字框内容不走 WebSocket，请用语音测试。
- **想改字体或字号**：主界面右上角「字体字号」，可选系统字体与 60%–200% 字号，自动记忆。

## 进阶

完整设置项、双机架构、性能策略、编译方法与配置文件格式见 [docs/advanced.md](docs/advanced.md)。

## 关联项目

- 上游本体：[misyaguziya/VRCT](https://github.com/misyaguziya/VRCT)（本工具复用其 WebSocket 消息协议与 Overlay(VR) 交互设计）
- [VRCT 官方文档](https://misyaguziya.github.io/VRCT-Docs/)

## 许可

[MIT](LICENSE)。本项目为独立第三方附属工具，与 VRCT 官方无隶属关系；VRChat 及其相关标识为 VRChat Inc. 的商标，本项目未获其背书。