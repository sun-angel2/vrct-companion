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
腕表策略（搬 VRCT `transform_handle`/`update_launcher_visibility`）：多行框（0.33m 宽、字号减半）以 **`SetOverlayTransformTrackedDeviceRelative` 锁定左手**（基准 RotZ180：面板面=控制器 +Z、平面含握把/前臂轴 Y，即**与手臂平行**；翻腕根部朝上时 +Z 朝脸、文字上方向=-Y 朝肘正立；偏移沿握把轴 -Y 向肘 18cm（小臂上，远离手掌）；仅在换设备/拖拽时重设，跟随由 SteamVR 合成器全帧率完成，无逐帧抖动）；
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