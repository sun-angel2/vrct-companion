# VRCT Companion（VRCT 附属字幕工具）

原生 Windows 单 exe 的 [VRCT](https://github.com/misyaguziya/VRCT) 附属工具：
通过 WebSocket 把**另一台机器**上 VRCT 的转录/翻译消息流，实时送到运行 SteamVR + VRChat 的主机，
在桌面显示完整日志、在 SteamVR 内以 Overlay 显示单行/手腕多行字幕。
**不向 VRChat 聊天框推送任何内容**，不嵌浏览器，显存占用≈0。

---

## 一、解决的痛点

**问题：VR 机和模型机抢同一块显卡。**
VRCT 的本地转写/翻译模型（Whisper 等权重）要吃显存和 GPU 算力；而 VRChat + SteamVR 本身已是显存大户。
单機运行时两者互相挤占：掉帧、爆显存、识别变慢，VR 体验直接受损。

**方案：双机（或多机）负载均衡，模型与 VR 彻底分离。**

```
┌────────────────────────────┐        WebSocket         ┌────────────────────────────┐
│  副机 / 服务器（算力机）      │  ws://<副机IP>:2231/?token │  主机（VR 机）               │
│  VRCT + 本地模型权重         │ ───────────────────────▶ │  SteamVR + VRChat            │
│  只跑转写/翻译，不跑 VR       │   局域网 / 公网 / 云服务器   │  + VRCT Companion（本工具）   │
│  显存全部留给模型            │                          │  显存全部留给 VRChat          │
└────────────────────────────┘                          └────────────────────────────┘
```

- **跨设备消息流**：转写原文 + 译文（含多语言）经 VRCT 自带 WebSocket 服务器跨机传输，局域网、公网、云服务器部署权重均可。
- **双显卡型负载均衡**：一台只负责 VR/VRChat 渲染，另一台只负责大模型权重推理，互不抢显存。
- **VR 友好显示**：主机侧不用开浏览器/Edge 看字幕（浏览器合成器吃显存），本工具纯原生 GDI 软渲染 + SteamVR 原生 Overlay，桌面窗口显存≈0。
- **体面**：不走 VRCT"推送到 VRChat 聊天框"那条路，字幕只出现在你自己的桌面窗口和 VR Overlay 里，别人看不到。
- **体验对齐 VRCT**：桌面主界面、Overlay(VR) 设置项、腕表翻腕显示、激光抓取拖动等与 VRCT 原生一致。

## 二、特性

- 纯原生 C# WinForms + GDI 软渲染；单 exe + 一个 OpenVR dll，免安装、免 Visual Studio 运行
- WebSocket 断线 3 秒自动重连；主机/端口/Token 可配置并记忆
- 桌面主界面对齐 VRCT 美术：侧栏开关、接收/发送标签、原文灰小字 + 译文白粗字、输入测试条
- SteamVR Overlay(VR) 全套设置：单行(HMD)/多行(手腕)、Tracker(HMD/左/右)、位置/旋转滑条与重置、锁定、不透明度、UI 缩放、显示时长、淡出、只显示译文、测试文本
- 腕表策略：手腕 Overlay 仅在翻腕朝向头部时显示（与 VRCT 原生一致）
- VR 内激光指向 + 扳机/侧键抓取拖动改位置，松手自动保存
- 消息字体可选（系统已安装字体）+ 字号 60%–200%，持久化
- 性能策略：Overlay 贴图仅新消息时重传 PNG；透明度/淡出走 `SetOverlayAlpha`（GPU 侧），不逐帧重绘

## 三、使用说明

### 1. 副机（算力机）配置 VRCT
1. 安装并运行 [VRCT](https://github.com/misyaguziya/VRCT)，加载本地转写/翻译模型权重。
2. 打开 VRCT 设置 → **WebSocket 服务器**：
   - **主机**：填副机自己的 IP（局域网如 `192.168.10.102`；公网/服务器填对应可达 IP）。
     ⚠️ 不能填 `127.0.0.1`（只监听本机）或 `0.0.0.0`（VRCT 判非法）。
   - **端口**：默认 `2231`。
   - **Token**：复制界面上的访问令牌。
3. 开启需要的转写开关（麦克风转写发送 / 扬声器转写接收），否则 WS 不广播对应消息。
4. 放行防火墙入站端口（局域网互信可关防火墙）。
5. 说话测试：VRCT 主界面出现原文+译文即模型链路正常。

### 2. 主机（VR 机）运行本工具
1. 把 `VRCTOverlay.exe` 与 `openvr_api.dll` 放同一目录，双击运行（无需安装）。
2. 点右上/侧栏 **配置 → 连接**：填副机 IP、端口、Token；修改后自动重连，状态条显示"已连接"。
   地址自动拼为 `ws://主机:端口/?token=…`，全部记忆，下次启动自动恢复。
3. 副机说话 → 主机桌面日志实时出现"接收/发送 + 时间 + 原文 + 译文"。

### 3. 桌面界面怎么用
- 侧栏开关：单行 Overlay / 多行 Overlay / 只显示译文 / 置顶窗口（仿 VRCT 拨动开关）。
- 日志区：滚轮回看历史，右键清屏/立即重连/配置；自动跟随最新消息。
- 底部输入框：回车发送**本地测试**消息（不会进 VRChat），用于无语音时调试显示。
- 右上"字体字号"：选系统字体 + 60%–200% 字号，桌面与 VR 贴图同步生效。
- 窗口：标题栏拖动、双击最大化、四边/四角拖拽缩放；─ □ ✕ 齐全，方便 Desktop+ 裁剪钉住。

### 4. SteamVR 内怎么用
1. 主机启动 SteamVR（本工具以背景应用接入，自动重连）。
2. **单行**：默认贴 HMD 下方，只显示最新一条接收消息；**多行**：默认贴左手腕。
3. **翻腕看表**：手腕面板只有翻腕朝向头部时才显示，自然垂手自动隐藏（VRCT 同款策略）。
4. **改位置**：激光指向未锁定的面板，按住扳机或侧键拖动，松手自动保存；也可在配置页滑条精调/重置。
5. 配置 → Overlay(VR)：Tracker 切换、位置/旋转、锁定、不透明度、UI 缩放、显示时长（0=常驻）、淡出（0=不渐隐）、只显示译文、发送测试文本。

### 5. Desktop+ 裁剪建议
窗口无边框可缩放、可置顶；裁掉标题栏只留日志区即可钉在视野角落；显存≈0 不影响 VRChat 帧率。

## 四、配置记忆

exe 同目录 `vrctplugin.cfg`（已 gitignore，含 Token，勿提交）：
窗口位置、字号、主机/端口/Token、只显示译文、单行/多行 Overlay 参数、字体名。

## 五、编译

无需 Visual Studio，系统自带 csc（.NET Framework 4.x）：

```
csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 ^
  /out:VRCTOverlay.exe /r:System.dll /r:System.Drawing.dll ^
  /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll ^
  Program.cs openvr_api.cs
```

`openvr_api.cs` / `openvr_api.dll` 为 Valve 官方 OpenVR 绑定与运行时。

## 六、关联项目

- 上游本体：[misyaguziya/VRCT](https://github.com/misyaguziya/VRCT) —— VRChat 聊天框翻译/转写工具（本工具复用其 WebSocket 消息协议与 Overlay(VR) 交互设计）
- VRCT 文档：[WebSocket 集成](https://misyaguziya.github.io/VRCT-Docs/docs/3.5.0/feature-guide/websocket-integration/) · [Overlay(VR) 设置](https://misyaguziya.github.io/VRCT-Docs/docs/config-vr/) · [VR UI 交互](https://misyaguziya.github.io/VRCT-Docs/docs/feature-guide/vr-ui/)
- 本项目为独立第三方附属工具，与 VRCT 官方无隶属关系。

## 许可
MIT