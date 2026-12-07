<div align="center">

<img src="docs/img/icon.png" alt="VRCT Companion Icon" width="160">

[![Release](https://img.shields.io/github/v/release/sun-angel2/vrct-companion)](https://github.com/sun-angel2/vrct-companion/releases)
[![Downloads](https://img.shields.io/github/downloads/sun-angel2/vrct-companion/total)](https://github.com/sun-angel2/vrct-companion/releases)
[![License](https://img.shields.io/github/license/sun-angel2/vrct-companion)](LICENSE)
[![Gitee](https://img.shields.io/badge/Gitee-mirror-c71d23?logo=gitee)](https://gitee.com/he-yang-Arashi/vrct-companion)

[简体中文](README.md) | **English**

### Show VRCT transcription & translation from another PC on the PC running VRChat.

<img src="docs/img/main_window.png" alt="Main window" width="80%">

</div>

## What it solves

VRCT's local models compete with VRChat for the same GPU's VRAM.
This tool splits the work across **two machines**: a secondary PC (LAN / WAN / server) runs VRCT and the model weights; the main PC runs SteamVR + VRChat plus this tool.
Results travel over WebSocket and are displayed in a native window and SteamVR overlays — no browser, near-zero VRAM, nothing sent to the VRChat chatbox.

## Two-PC deployment & audio streaming

- **Main PC (high-performance)**: runs VRChat and VRCTcompanion (this tool); handles rendering and overlay display.
- **Secondary PC (basic spec)**: runs only VRCT and the local LM weights; can stay on standby and wake on demand; LAN or WAN both work.
- **Audio stream**: VRCT on the secondary PC needs to "hear" VRChat on the main PC. Reference setup: OBS + NDI plugin on the main PC outputs VRChat audio as an NDI stream; the secondary PC receives it over NDI and feeds it to VRCT as input — LAN audio forwarding via NDI passthrough.
- **WAN option**: [EasyTier](https://github.com/EasyTier/EasyTier) pulls both devices into one virtual LAN so NDI and WS work exactly as on LAN; see the [EasyTier docs](https://easytier.cn/) for usage — not covered here.

## Quick start (3 steps)

1. **Secondary PC**: run VRCT → Settings → WebSocket server; set host to **the secondary PC's own IP** (e.g. `192.168.10.102`), port `2231`, copy the token; enable transcription send/receive.
2. **Main PC**: download the [Release](https://github.com/sun-angel2/vrct-companion/releases), unzip, run `VRCTOverlay.exe` → Settings → Connection; enter the IP, port and token.
3. Speak on the secondary PC; the original text and its translation appear on the main PC, and in VR once SteamVR is running.

## In VR

- **Sample text** toggle: on = sample text sent to the headset every 1 s (original = translation, following the UI language: 示例文本 / サンプルテキスト / Sample text); off = stop sending and let existing messages fade out naturally; WS messages pass through unfiltered; three UI languages; multi-line display time 0 = permanent, slider up to 60 s (single-line unchanged).
- **Single-line** overlay below your view, one message at a time (original in small light type + translation in clear normal type), auto-growing so the whole message fits; **multi-line** panel anchored watch-style at the measured default pose on your left wrist (-9.2/-6.5/30.9 cm, rotation 111.5/15/-64.7°, scale 88%), rotating with your wrist and followed at full frame rate; position/rotation sliders use the default pose as their zero baseline, with smooth knob motion, magnetic snapping, wheel/arrow-key nudging and manual numeric entry; unified Yu Gothic UI font (same as VRCT) and 2x supersampled textures for crisp glyph edges: shown instantly when you flip your wrist (thumbstick down, grip root up), hidden instantly in a normal pose (thumbstick up), no fade animations, debounce against flicker, **hand-tracking supported (palm up shows / palm down hides)**; original in purple vs translation in white for clear separation; the panel grows with the text so long lines never overlap.
- Point your laser at an unlocked panel and hold trigger/grip to drag it; lock, reset, opacity, scale, display duration and fade are configurable.
- The desktop window is resizable and topmost-friendly for Desktop+ cropping.

<img src="docs/img/vr_wrist.png" alt="Wrist overlay concept" width="70%">

*Concept illustration, not an in-headset capture.*

## FAQ

- **Cannot connect**: VRCT's WS host must not be `127.0.0.1` or `0.0.0.0`; use the secondary PC's reachable IP and check inbound firewall rules.
- **Connected but no messages**: the corresponding transcription switch in VRCT is off; typed chat messages are not broadcast over WebSocket — test with voice.
- **Font / size**: top-right "Font & Size" button; any installed font, 60%–200%, persisted.

## Advanced

Full settings, architecture, performance strategy, build instructions and config format: [docs/advanced.md](docs/advanced.md) (Chinese).

## Related

- Upstream: [misyaguziya/VRCT](https://github.com/misyaguziya/VRCT) — this tool reuses its WebSocket message protocol and Overlay(VR) interaction design.
- [VRCT documentation](https://misyaguziya.github.io/VRCT-Docs/)

## License

[MIT](LICENSE). Independent third-party companion, not affiliated with VRCT.
VRChat and related marks are trademarks of VRChat Inc.; this project is not endorsed by VRChat Inc.