<div align="center">

<a href="README.md">繁體中文</a>　|　<b>English</b>　|　<a href="README.zh-CN.md">简体中文</a>　|　<a href="README.ja.md">日本語</a>

<img src="docs/hero.webp" alt="Cooler LCD" width="100%">

<sub>Illustration. The housing is drawn; the screen contents are real output, and all three designs ship as saves</sub>

# Cooler LCD

Turn the screen on the ASUS TUF LC III cooler into a clock and monitoring panel you design yourself

<img alt="platform: Windows 10 | 11" src="https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-2f81f7?style=flat-square">
<a href="LICENSE"><img alt="license: MIT" src="https://img.shields.io/badge/license-MIT-2da44e?style=flat-square"></a>
<img alt="interface: 4 languages" src="https://img.shields.io/badge/interface-4%20languages-8957e5?style=flat-square">
<a href="https://github.com/wubenson0419/cooler-lcd/releases/latest"><img alt="download: latest" src="https://img.shields.io/badge/download-latest-d29922?style=flat-square"></a>

</div>

## Features

| | |
|---|---|
| **Your own layout** | Time, date, CPU and GPU temperature and load, pump speed: move and restyle each one |
| **Any background** | Pictures, GIFs, videos, or a live view of another monitor |
| **Multiple saves** | Switch with one click; changes save automatically |
| **Let AI design for you** | Tell Claude or any AI app that supports MCP what you want; it makes a new style |
| **Updates from GitHub** | Notifies you, downloads only when you click, verifies before installing |
| **Four languages** | 繁體中文, English, 简体中文, 日本語 |

<table>
<tr>
<td width="50%"><img src="docs/edit-en.webp" alt="Layout"></td>
<td width="50%"><img src="docs/save-en.webp" alt="Saves"></td>
</tr>
<tr>
<td align="center"><b>Layout</b><br><sub>Drag to move; change size, color and font</sub></td>
<td align="center"><b>Saves</b><br><sub>Three samples included; switch designs any time</sub></td>
</tr>
</table>

## Getting started

1. Download `CoolerLCD.exe` from [Releases](https://github.com/wubenson0419/cooler-lcd/releases)
2. Close the vendor app InfoHub, or choose "Close it automatically" in Settings
3. Double-click to install; no administrator needed

See the [guide](GUIDE.en.md) for full steps, including HWiNFO, second screen and troubleshooting.

> [!NOTE]
> The app is not code-signed, so Windows may show a warning.

## Requirements

| Item | Needs | Notes |
|---|---|---|
| System | Windows 10/11 | Microsoft WebView2 Runtime, already present on most PCs |
| Cooler | ASUS TUF Gaming LC III 360 ARGB LCD | USB ID `0B05:1C7B`; the only model tested |
| CPU temperature | HWiNFO or Core Temp | Enable Shared Memory Support in HWiNFO |
| Pump speed | HWiNFO | Same as above |
| GPU readings | NVIDIA graphics card | Other brands are not supported yet |

## Build it yourself

Install Python 3, then run in the project folder:

```
python build.py
```

The first build downloads the WebView2 SDK from nuget.org. The result is `out/CoolerLCD.exe`.

<details>
<summary>Building on Linux or macOS</summary>

You need mono's `mcs` and the .NET Framework 4.8 reference assemblies:

```
python3 build.py --refs /path/to/.NETFramework/v4.8
```

</details>

<details>
<summary>Project layout</summary>

```
cooler-lcd/
├── src/      Program: rendering, sensors, installer, updates
├── ui/       Settings window
├── lang/     Translations
├── assets/   Icon and sample pictures
└── build.py  Build script
```

</details>

<details>
<summary>Adding a language</summary>

The Traditional Chinese strings in the source are the translation keys. Add a JSON file in `lang/`, then add the code to `LANGS` in `build.py` and `ui/page.html`. Missing strings appear in Chinese. The current English, Simplified Chinese and Japanese texts are AI translations; corrections are welcome.

</details>

## Disclaimer

> [!WARNING]
> Not affiliated with ASUS. The protocol was worked out by observing the device. Use at your own risk.

<div align="center">

[Protocol](PROTOCOL.en.md)　·　[MIT license](LICENSE)　·　[Third-party components](THIRD-PARTY.md)

</div>
