# Advanced

[简体中文](advanced.md) | **English** | [日本語](advanced.ja.md)

## Two-PC architecture

```
┌────────────────────────────┐      WebSocket       ┌────────────────────────────┐
│ Secondary PC / server       │  ws://<IP>:2231/?token │ Main PC (VR machine)       │
│ VRCT + local model weights  │ ───────────────────▶ │ SteamVR + VRChat           │
│ transcription / translation │  LAN / WAN / cloud    │ + VRCT Companion           │
└────────────────────────────┘                      └────────────────────────────┘
```

Message types: `SENT` (microphone), `RECEIVED` (speaker / OCR), `CHAT` (typed; VRCT 3.6.x does not broadcast it).
Fields: `message`, `translation[]`, `dst_languages`; this tool picks the Simplified Chinese translation.

The secondary PC must "hear" VRChat on the main PC in order to transcribe. The audio chain stays inside the LAN:

```
VRChat → OBS(distroAV) → NDI stream → secondary OBS(obs-audio-monitor) → virtual sound card → VRCT
```

Install OBS with the NDI plugin [distroAV](https://github.com/DistroAV/DistroAV) on the main PC, capture VRChat's audio and enable NDI output; receive that NDI source with OBS on the secondary PC and route its monitor output through [Exeldro/obs-audio-monitor](https://github.com/exeldro/obs-audio-monitor) into a virtual sound card (VB-CABLE, Voicemeeter, etc.), then select it as VRCT's input. Across the internet, [EasyTier](https://github.com/EasyTier/EasyTier) can join the two machines into a virtual LAN; see its [documentation](https://easytier.cn/).

## Overlay(VR) settings

| Setting | Description |
|---|---|
| Enable single-line / multi-line | Single-line sits below the HMD and shows the latest message only; multi-line sits on the wrist and shows the six most recent |
| Tracker | HMD / left hand / right hand |
| Position X/Y/Z, rotation X/Y/Z | Centimetres / degrees; shown as offsets relative to the default pose |
| Lock | Once locked, the overlay cannot be grabbed in VR |
| Opacity / UI scale | 0–100% / 50–200% |
| Display time / fade time | Seconds; 0 = permanent / no fade (multi-line slider up to 60 s, single-line 30 s) |
| Translation only | Hides the original line |
| Sample text | Sends sample text every second, for testing without voice input |

Grabbing in VR: aim the laser at an unlocked panel, hold the trigger or side button and drag; the position is saved on release.

## Wrist panel behaviour

The multi-line panel follows VRCT's `transform_handle` device-relative transform and is anchored to the forearm with `SetOverlayTransformTrackedDeviceRelative`, so it **rotates with your arm and wrist**; following is done by the SteamVR compositor at full frame rate.

- **Size**: 0.33 m wide, half-size text, height grows with the number of lines so every character stays inside the panel.
- **Default pose**: (-9.2, -6.5, 30.9) cm, rotation (111.5°, 15°, -64.7°), UI scale 88%; the panel tilts toward your head when you flip your wrist.
- **Zero baseline**: position and rotation sliders treat each tracker's default pose as zero and display relative offsets only; reset returns to zero, and every reset button stays in sync.
- **Show/hide**: driven purely by controller orientation. Thumbstick down (grip root up — flipping your wrist to look at a watch) shows it; thumbstick up (normal grip) hides it. The test is the world vertical component of the controller's +Y axis: ≤ -0.25 shows, ≥ -0.05 hides, with hysteresis and 0.05 s / 0.3 s hold debounce. **Both directions switch instantly, with no fade.** In a normal grip the dot product is negative and the panel hides itself, so it never blocks the world. No empty panel is rendered when there are no messages.
- **Hand tracking**: a hand takes the left/right hand role, and the first valid pose self-calibrates the palm normal axis and sign assuming palm-down. Palm up shows, palm down hides — the same logic as controllers.
- **Colors**: original in purple (196, 140, 255), translation in white (245, 246, 248); the desktop log uses the same colors.
- **Font**: Yu Gothic UI throughout (matching VRCT), with 2x supersampled overlay textures and AntiAliasGridFit for crisp glyph edges.
- **Single-line**: one message at a time, original in smaller light type plus translation at normal size, auto-growing to fit the whole message.

## Sample text and message passthrough

- **Sample text toggle** (mirrors VRCT): when on, sample text is sent to the headset every second, with original and translation identical and following the UI language (示例文本 / サンプルテキスト / Sample text). When off, sending stops and existing messages fade out after their normal display time.
- **Full WebSocket passthrough**: no keyword filtering — whatever VRCT emits is what you see, so legitimate messages are never dropped.
- **UI language**: Simplified Chinese / Japanese / English, persisted on line 11 of the config; switching rebuilds the settings and font dialogs.

## Performance strategy

- Desktop: native WinForms with GDI software rendering, no browser engine, near-zero VRAM for the window.
- VR: the overlay texture is re-uploaded as PNG only when a new message arrives; opacity and fade run on the GPU via `SetOverlayAlpha` rather than being redrawn every frame.
- Polling at 10 Hz; the orientation test is a single dot product and costs almost nothing.

## Build

The bundled csc (.NET Framework 4.x) is enough — no Visual Studio required:

```
csc /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 ^
  /out:VRCTOverlay.exe /r:System.dll /r:System.Drawing.dll ^
  /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll ^
  Program.cs openvr_api.cs
```

`openvr_api.cs` / `openvr_api.dll` are Valve's official OpenVR bindings and runtime.
Screenshot debug mode: `VRCTOverlay.exe --demo` (injects sample messages).

## Configuration file

`vrctplugin.cfg` next to the exe (gitignored; contains the token, do not commit), one entry per line:

```
1   Window X
2   Window Y
3   Font size (px)
4   Host
5   Port
6   Token
7   Translation only (0/1)
8   Single-line parameters CSV
9   Multi-line parameters CSV
10  Font name
11  UI language index (0 zh-CN / 1 ja / 2 en)
```

Overlay parameter CSV has 13 fields: `enabled, tracker, px, py, pz, rx, ry, rz, locked, opacity, scale, display, fade` (metres / degrees / seconds).

## Cropping with Desktop+

The window is borderless, resizable from all edges and corners, maximizes on title-bar double-click, and can be pinned on top manually. Crop away the title bar and keep just the log area to pin it in a corner of your view.