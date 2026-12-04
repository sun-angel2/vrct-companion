# 进阶说明

## 双机架构

```
┌────────────────────────────┐      WebSocket       ┌────────────────────────────┐
│ 副机 / 服务器（算力机）       │  ws://<IP>:2231/?token │ 主机（VR 机）                │
│ VRCT + 本地模型权重          │ ───────────────────▶ │ SteamVR + VRChat            │
│ 只跑转写/翻译               │  局域网 / 公网 / 云     │ + VRCT Companion            │
└────────────────────────────┘                      └────────────────────────────┘
```

消息类型：`SENT`（麦克风）、`RECEIVED`（扬声器/OCR）、`CHAT`（打字，VRCT 3.6.x 不广播）。
字段：`message`、`translation[]`、`dst_languages`；本工具自动挑选简体中文译文。

## Overlay(VR) 设置项

| 设置 | 说明 |
|---|---|
| 启用单行 / 多行 | 单行贴 HMD 下方只显示最新接收消息；多行贴手腕显示最近 6 条 |
| Tracker | HMD / 左手 / 右手 |
| 位置 X/Y/Z、旋转 X/Y/Z | 厘米 / 度，滑条精调，可重置 |
| 锁定 | 锁定后 VR 内不可抓取 |
| 不透明度 / UI 缩放 | 0–100% / 50–200% |
| 显示时长 / 淡出时长 | 秒；0 = 常驻 / 不渐隐 |
| 只显示译文 | 隐藏原文行 |
| 发送测试文本 | 无语音时调试显示 |

VR 内抓取：激光指向未锁定面板，按住扳机或侧键拖动，松手自动保存。
腕表策略（仿 VRCT 默认，取自其 config 的 OVERLAY_LARGE_LOG_SETTINGS：LeftHand、位置/旋转≈0）：多行面板与手柄同向（面板法线 = 控制器 +Z）；
仅当翻腕使手柄根部朝上、+Z 朝向头部（似看手表）时显示——面板世界法线与"面板→HMD"向量点积 ≥0.5 显示、≤0.35 隐藏（滞回防抖）；
正常正手/垂手姿势点积为负，自动隐藏，不遮挡世界内容。

## 性能策略

- 桌面：原生 WinForms + GDI 软渲染，无浏览器内核，窗口显存占用≈0。
- VR：Overlay 贴图仅在新消息到达时重传 PNG；透明度与淡出通过 `SetOverlayAlpha` 在 GPU 侧完成，不逐帧重绘。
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
窗口 X、窗口 Y、字号 px、主机、端口、Token、只显示译文(0/1)、单行参数 CSV、多行参数 CSV、字体名。
Overlay CSV 13 字段：enabled,tracker,px,py,pz,rx,ry,rz,locked,opacity,scale,display,fade（米/度/秒）。

## Desktop+ 裁剪

窗口无边框、四边四角可拖拽缩放、标题栏双击最大化、可置顶；
裁掉标题栏只留日志区即可钉在视野角落。