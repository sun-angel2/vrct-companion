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
腕表策略（搬 VRCT `transform_handle` 设备相对变换）：多行框（0.33m 宽、字号减半、**按文本行数自动加高保证全部文字入框**）以 `SetOverlayTransformTrackedDeviceRelative` 锚定实测默认位 (-9.2,-6.5,30.9)cm、rot(111.5°,15°,-64.7°)、UI 缩放 88%（翻腕时面板朝头斜立）；**位置/旋转滑条以各轨道默认姿态为 0 基准**（显示相对偏移，重置归零）；字体统一 **Yu Gothic UI**（与 VRCT 一致）；Overlay 贴图 2x 超采样 + AntiAliasGridFit 保证字缘锐利；滑条圆球平滑跟随+5 倍数磁吸+滚轮/方向键微调+右侧数值框手输；，如腕表固定在小臂上、**随手臂/手腕转动**，跟随由 SteamVR 合成器全帧率完成；显隐=摇杆朝向+debounce，**显示/隐藏均瞬间无动画**；原文柔蓝 (138,180,248)、译文暖琥珀 (255,213,145) 彩色区分（桌面日志同色）；单行一次一条消息（原文小字号浅色+翻译正常字号）、按文本自动加高完整入框；**示例文本开关**（仿 VRCT）：开=按 1s 间隔持续发送示例文本（原文=译文=当前 UI 语言：示例文本/サンプルテキスト/Sample text）到头显，关=停发、存量按默认显示时长/淡出自然消失；WS 消息**全量透传不过滤**；UI 语言三档（简体中文/日本語/English）持久化于 cfg；多行显示时长 0=常驻、滑条上限 60s（单行照旧 30s）；**手势追踪适配**：手占用左右手 role，首个有效姿态按掌心朝下自校准掌法线轴/符号，掌心朝上=翻腕显示、朝下隐藏，与手柄同逻辑；
显隐=摇杆朝向（+Y 世界竖直分量 ≤-0.25 显示、≥-0.05 隐藏，滞回）+ 0.05s/0.3s 持续 debounce + 0.25s alpha 渐变（仿 VRCT 防闪烁）；无消息时不渲染空框；
显隐仅看手柄朝向：摇杆朝下（手柄根部朝上，即翻腕看表）→ 显示；摇杆朝上（正手）→ 隐藏（控制器 +Y 的世界竖直分量 ≤-0.25 显示、≥-0.05 隐藏，滞回防抖）；无消息时不渲染空框；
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