<div align="center">

<img src="docs/img/icon.png" alt="VRCT Companion Icon" width="160">

[![Release](https://img.shields.io/github/v/release/sun-angel2/vrct-companion)](https://github.com/sun-angel2/vrct-companion/releases)
[![Downloads](https://img.shields.io/github/downloads/sun-angel2/vrct-companion/total)](https://github.com/sun-angel2/vrct-companion/releases)
[![License](https://img.shields.io/github/license/sun-angel2/vrct-companion)](LICENSE)
[![Stars](https://img.shields.io/github/stars/sun-angel2/vrct-companion)](https://github.com/sun-angel2/vrct-companion/stargazers)
[![Gitee](https://img.shields.io/badge/Gitee-镜像仓库-c71d23?logo=gitee)](https://gitee.com/he-yang-Arashi/vrct-companion)

**简体中文** | [English](README.en.md)

### 把另一台电脑上 VRCT 的转写与翻译，实时显示在你跑 VRChat 的这台电脑上。

<img src="docs/img/main_window.png" alt="主界面" width="80%">

</div>

## 它解决什么问题

VRCT 的本地模型和 VRChat 抢同一块显卡的显存。
本工具让**两台机器分工**：副机（局域网/公网/服务器）只跑 VRCT 与模型权重，主机跑 SteamVR + VRChat + 本工具；
翻译结果经 WebSocket 传到主机，用原生窗口和 SteamVR Overlay 显示——不开浏览器、不占显存、不往 VRChat 聊天框发消息。

## 双机部署与音频流

- **主机（高性能电脑）**：运行 VRChat 与 VRCTcompanion（本工具），负责渲染与 Overlay 显示。
- **副机（基础配置）**：只跑 VRCT 与本地 LM 权重，可长期待机、随用随醒；局域网或公网接入均可。
- **音频流**：副机上的 VRCT 需要"听到"主机里的 VRChat。参考方案：主机 OBS + NDI 插件把 VRChat 音频输出为 NDI 流，副机经 NDI 接收并喂给 VRCT 作为输入，局域网内完成音频转发（NDI 局域网透传）。
- **公网可选**：用 [EasyTier](https://github.com/EasyTier/EasyTier) 把两台设备拉进同一虚拟局域网，NDI 与 WS 照局域网方式工作；用法参考 [EasyTier 官方文档](https://easytier.cn/)，此处不赘述。

## 快速开始（3 步）

1. **副机**：运行 VRCT → 设置 → WebSocket 服务器，主机填**副机自己的 IP**（如 `192.168.10.102`），端口 `2231`，复制 Token；打开转写发送/接收开关。
2. **主机**：下载 [Release](https://github.com/sun-angel2/vrct-companion/releases) 解压，运行 `VRCTOverlay.exe` → 配置 → 连接，填入上面的 IP、端口、Token。
3. 副机说话，主机桌面即出现原文 + 译文；启动 SteamVR 后 VR 内同步显示。

## VR 里怎么用

- **示例文本**开关：开=按 1s 间隔持续发送示例文本（原文与译文相同，随 UI 语言：示例文本/サンプルテキスト/Sample text），关=停发、存量按默认淡出自然消失；WS 消息全量透传；UI 语言三档可切换；多行显示时长 0=常驻、滑条上限 60s（单行照旧）。
- **单行**字幕在视野下方，一次一条消息（原文小字浅色+翻译正常清晰字号）、按文本自动加高完整入框；**多行**框如腕表锚定左腕实测默认位（-9.2/-6.5/30.9cm、旋转 111.5/15/-64.7°、缩放 88%）、随腕转动、全帧率跟随；位置/旋转滑条以默认姿态为 0 基准，圆球平滑+磁吸+滚轮/方向键微调+数值框手输；字体统一 Yu Gothic UI（同 VRCT），贴图 2x 超采样字缘锐利：**翻腕（摇杆朝下、手柄根部朝上）瞬间显示，正手（摇杆朝上）瞬间隐藏**，无渐变动画、防抖防闪烁，**兼容手势追踪（掌心朝上显示/朝下隐藏）**；原文紫/译文白区分；面板按文本量自动加高，长句不叠字。
- 激光指向面板、按住扳机或侧键即可拖动位置；配置页可锁定、重置、调透明度/缩放/显示时长/淡出。
- 桌面窗口可缩放、可置顶，方便 Desktop+ 裁剪钉住。

<img src="docs/img/vr_wrist.png" alt="手腕字幕示意（概念图）" width="70%">

*手腕 Overlay 概念示意，非实机截图。*

## 常见问题

- **连不上**：VRCT 的 WS 主机不能填 `127.0.0.1` 或 `0.0.0.0`，必须填副机自身可达 IP；检查防火墙入站。
- **连上但没消息**：VRCT 里对应的转写开关没开；打字框消息不走 WebSocket，请用语音测试。
- **想改字体/字号**：主界面右上「字体字号」，选择系统字体与 60%–200% 字号，自动记忆。

## 进阶

完整设置项、双机架构、性能策略、编译方法与配置文件格式见 [docs/advanced.md](docs/advanced.md)。

## 关联项目

- 上游本体：[misyaguziya/VRCT](https://github.com/misyaguziya/VRCT)（本工具复用其 WebSocket 消息协议与 Overlay(VR) 交互设计）
- [VRCT 官方文档](https://misyaguziya.github.io/VRCT-Docs/)

## 许可

[MIT](LICENSE)。本项目为独立第三方附属工具，与 VRCT 官方无隶属关系；
VRChat 及其相关标识为 VRChat Inc. 的商标，本项目未获其背书。