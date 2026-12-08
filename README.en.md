<div align="center">

<img src="docs/img/icon.png" alt="VRCT Companion Icon" width="160">

[![Release](https://img.shields.io/github/v/release/sun-angel2/vrct-companion)](https://github.com/sun-angel2/vrct-companion/releases)
[![Downloads](https://img.shields.io/github/downloads/sun-angel2/vrct-companion/total)](https://github.com/sun-angel2/vrct-companion/releases)
[![License](https://img.shields.io/github/license/sun-angel2/vrct-companion)](LICENSE)
[![Stars](https://img.shields.io/github/stars/sun-angel2/vrct-companion)](https://github.com/sun-angel2/vrct-companion/stargazers)
[![Gitee](https://img.shields.io/badge/Gitee-mirror-c71d23?logo=gitee)](https://gitee.com/he-yang-Arashi/vrct-companion)

[简体中文](README.md) | **English** | [日本語](README.ja.md)

### Show VRCT transcription and translation from another PC on the PC running VRChat.

</div>

## What it solves

**VRCT's local models compete with VRChat for the same VRAM, so running both on one machine costs frames. This tool moves recognition and translation to a second PC and leaves the main PC free to render.**

Built for people already using VRCT for live translation who lose frames the moment a model loads — or who happen to have an idle or low-spec machine that can do recognition and translation in the background.

- **Split the load**: the secondary PC runs VRCT and the model weights; the main PC runs SteamVR + VRChat
- **No VRAM cost**: native WinForms plus SteamVR overlays, no browser, near-zero VRAM on the desktop side
- **Subtitles on your wrist**: shown the moment you flip your wrist, following its rotation, original in purple and translation in white
- **Keeps you social**: displayed locally and in the headset only — never posted to the VRChat chatbox
- **Faithful passthrough**: WebSocket messages are forwarded unfiltered, so you see exactly what VRCT emits
- **Ready to run**: a single exe, no installer; UI in Simplified Chinese, Japanese and English

## Screenshots

<img src="docs/img/main_window.png" alt="Main window" width="80%">

*Desktop window: the message stream on the left, connection and display settings on the right. Run `VRCTOverlay.exe --demo` to preview the UI without VRCT.*

## Two-PC setup and audio streaming

- **Main PC (high performance)**: runs VRChat and VRCT Companion, handling rendering and subtitle display.
- **Secondary PC (a basic machine is enough)**: runs only VRCT and the local language-model weights. It can stay suspended and wake on demand, over LAN or WAN alike.
- **Audio stream**: VRCT on the secondary PC needs to "hear" VRChat on the main PC. Audio is forwarded inside the LAN and never leaves it.

  ```
  VRChat → OBS(distroAV) → NDI stream → secondary OBS(obs-audio-monitor) → virtual sound card → VRCT → WS → subtitles on the main PC
  ```

  1. **Main PC**: install OBS with the NDI plugin [distroAV](https://github.com/DistroAV/DistroAV) (formerly obs-ndi), capture VRChat's audio in OBS and turn on NDI output.
  2. **Secondary PC**: receive that stream with an NDI Source in OBS, then use [Exeldro/obs-audio-monitor](https://github.com/exeldro/obs-audio-monitor) to route its monitor output into a virtual sound card (VB-CABLE, Voicemeeter, or similar — a virtual microphone or a virtual speaker both work).
  3. **VRCT**: select that virtual device as its input. Recognition and translation flow back over WebSocket and are rendered as subtitles on the main PC.

  We won't go further into the wiring — just match the device names in each app's list.

- **WAN option**: [EasyTier](https://github.com/EasyTier/EasyTier) joins both machines into one virtual LAN, after which NDI and WebSocket work exactly as on a LAN. See the [EasyTier documentation](https://easytier.cn/); usage is not repeated here.

## Getting started

**Prerequisites**

- **Secondary PC**: VRCT installed and its bundled models working — both transcription and translation must produce output.
- **Main PC**: Windows 10/11 with SteamVR and VRChat installed. This tool needs no installer; just unzip it, and you do not need VRCT on the main PC.
- **Just want to see the UI**: run `VRCTOverlay.exe --demo` — no backend required.

**Three steps to connect**

1. **Secondary PC**: run VRCT → Settings → WebSocket server. Set the host to **an IP the secondary PC itself is reachable at** (e.g. `192.168.10.102`), port `2231`, and copy the token. Turn on transcription send/receive.
2. **Main PC**: download and unzip the [Release](https://github.com/sun-angel2/vrct-companion/releases), run `VRCTOverlay.exe` → Settings → Connection, and enter the IP, port and token above.
3. Speak on the secondary PC. The original text and translation appear on the main desktop immediately, and in VR once SteamVR is running.

## Using it in VR

- **Single-line subtitles** sit below your view, one message at a time: original in a smaller size, translation at normal size. The box grows with the text so long messages never overflow.
- **The multi-line panel** is anchored to your left wrist in a watch form (measured default pose `-9.2 / -6.5 / 30.9 cm`, rotation `111.5° / 15° / -64.7°`, scale `88%`). It follows your wrist rotation at full frame rate and shows the six most recent messages.
- **Show/hide**: flip your wrist (thumbstick down, grip root up) and it appears instantly; return to a normal grip (thumbstick up) and it disappears instantly. There is no fade transition, and debounce prevents flicker. Hand tracking is supported (palm up shows, palm down hides).
- **Colors**: original in purple, translation in white — clearly distinguishable, and the same in the desktop log.
- **Font**: Yu Gothic UI throughout (matching VRCT), with 2x supersampled textures for crisp glyph edges.
- **Tuning**: position and rotation sliders show offsets relative to the default pose as their zero point. Knobs move smoothly with snapping at multiples of five, plus wheel, arrow-key and direct numeric entry on the right. Every reset button returns to zero together.
- **Sample text toggle**: when on, sample text is sent to the headset every second (original and translation identical, following the UI language) so you can calibrate how it looks. When off, sending stops and existing messages fade out after their normal duration.
- **Other**: WebSocket messages pass through unfiltered. The UI is available in Simplified Chinese, Japanese and English. A multi-line display time of 0 means permanent, with the slider capped at 60 seconds.
- Aim your laser at an unlocked panel and hold the trigger or grip to drag it. In the settings page you can lock, reset, and adjust opacity, scale, display time and fade time.
- The desktop window is resizable and can be pinned on top manually for cropping with Desktop+.

<img src="docs/img/vr_wrist.png" alt="Wrist overlay concept" width="70%">

*Concept illustration, not an in-headset capture.*

## FAQ

- **Cannot connect**: the VRCT WS host must not be `127.0.0.1` or `0.0.0.0`; use an IP the secondary PC is reachable at, and check inbound firewall rules.
- **Connected but no messages**: the corresponding transcription switch in VRCT is off. Typed chat is not sent over WebSocket — test with voice.
- **Changing font or size**: use "Font & Size" at the top right of the main window; any installed font and 60%–200% scale, remembered automatically.

## Advanced

Full settings, the two-PC architecture, performance strategy, build instructions and config format: [docs/advanced.md](docs/advanced.md).

## Related

- Upstream: [misyaguziya/VRCT](https://github.com/misyaguziya/VRCT) — this tool reuses its WebSocket message protocol and Overlay(VR) interaction design.
- [VRCT documentation](https://misyaguziya.github.io/VRCT-Docs/)

## License

[MIT](LICENSE). This is an independent third-party companion tool with no affiliation to the VRCT project. VRChat and related marks are trademarks of VRChat Inc.; this project is not endorsed by VRChat Inc.