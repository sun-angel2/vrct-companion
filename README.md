# VRCT Companion（VRCT 附属字幕工具）

原生 Windows 单 exe 的 VRCT 附属工具：通过 WebSocket 接收副机 VRCT 的转录/翻译，
在主机桌面显示完整日志，并在 SteamVR 内以 Overlay 形式显示单行/手腕多行字幕。
面向 VRChat + Desktop+ / SteamVR 场景，**不向 VRChat 聊天框推送任何内容**。

## 特性
- 纯原生 C# WinForms + GDI 软渲染，桌面窗口显存占用≈0；不嵌浏览器
- WebSocket 自动断线重连（3 秒）；主机/端口/Token 可配置并记忆
- 桌面主界面对齐 VRCT 美术：侧栏开关、接收/发送标签、原文灰小字+译文白粗字、输入测试条
- SteamVR Overlay(VR) 全套设置：单行(HMD)/多行(手腕)、Tracker 选择、位置/旋转滑条与重置、
  锁定、不透明度、UI 缩放、显示时长、淡出、只显示译文、测试文本
- 腕表策略：手腕 Overlay 仅在翻腕朝向头部时显示，与 VRCT 原生体验一致
- VR 内激光指向 + 扳机/侧键抓取拖动改位置，松手自动保存
- 性能策略：贴图仅在新消息时重传 PNG；透明度/淡出走 `SetOverlayAlpha`（GPU 侧），不逐帧重绘
- 消息字体可选（系统已安装字体）+ 字号 60%–200%，持久化

## 运行
直接运行 `VRCTOverlay.exe`（需同目录 `openvr_api.dll`）。
首次使用在「配置 → 连接」填写运行 VRCT 的机器 IP、端口（默认 2231）与 Token。
VRCT 侧 WebSocket 主机需填副机自身局域网 IP（不能填 127.0.0.1 / 0.0.0.0）。

## 编译
无需 Visual Studio，使用系统自带 csc（.NET Framework 4.x）：

```
csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 ^
  /out:VRCTOverlay.exe /r:System.dll /r:System.Drawing.dll ^
  /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll ^
  Program.cs openvr_api.cs
```

`openvr_api.cs` / `openvr_api.dll` 为 Valve 官方 OpenVR 绑定与运行时。

## 配置记忆
exe 同目录 `vrctplugin.cfg`（已 gitignore，含 Token，勿提交）：
窗口位置、字号、主机/端口/Token、只显示译文、单行/多行 Overlay 参数、字体名。

## 许可
MIT