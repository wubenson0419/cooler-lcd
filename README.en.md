[繁體中文](README.md) | **English** | [简体中文](README.zh-CN.md) | [日本語](README.ja.md)

# Cooler LCD

A small open-source app for the LCD on the ASUS TUF Gaming LC III 360 ARGB LCD cooler. It replaces the vendor app InfoHub for driving the screen.

> Not affiliated with ASUS. The protocol was worked out by observing the device and has only been tested on the model above. Use at your own risk.

![Screenshot](docs/screenshot-en.png)

## Features

- Time, date, CPU/GPU temperature and load, pump speed: move, resize and recolor each item
- Background from a picture, GIF, video, or a live view of another monitor (with a virtual display driver it becomes a mini second screen)
- Multiple saves, brightness and quality controls, run at startup, no administrator needed
- Interface in 繁體中文, 简体中文, English and 日本語

## Requirements

- Windows 10/11 with the Microsoft WebView2 Runtime (already present on most PCs)
- Supported cooler: USB ID `0B05:1C7B`
- CPU temperature needs HWiNFO (Shared Memory Support enabled) or Core Temp; pump speed needs HWiNFO
- GPU readings currently support NVIDIA only
- Close InfoHub first, or the two apps fight over the screen

## Install and build

If there is an installer under Releases, download `CoolerLCD.exe` and double-click it. It is not code-signed, so Windows may warn you. Or build it yourself: install Python 3, then run in the project folder:

```
python build.py
```

The first build downloads the WebView2 SDK from nuget.org. The result is `out/CoolerLCD.exe`. On Linux/macOS you need mono's `mcs` and the .NET Framework 4.8 reference assemblies:

```
python3 build.py --refs /path/to/.NETFramework/v4.8
```

## Adding a language

The Traditional Chinese strings in the source are the translation keys. Add a JSON file in `lang/`, then add the code to `LANGS` in `build.py` and to the `LANGS` list in `ui/page.html`. Missing strings are shown in Chinese. The current Simplified Chinese, English and Japanese texts are AI translations; corrections are welcome.

## More

- [Protocol](PROTOCOL.en.md)
- License: MIT. Third-party components: [LICENSE](LICENSE) · [THIRD-PARTY.md](THIRD-PARTY.md)
