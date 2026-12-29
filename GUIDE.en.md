<div align="center">

<a href="GUIDE.md">繁體中文</a>　|　<b>English</b>　|　<a href="GUIDE.zh-CN.md">简体中文</a>　|　<a href="GUIDE.ja.md">日本語</a>

</div>

# Guide

Do everything on the Windows PC that has the cooler.

| Software | Needed? | What it is for |
|---|---|---|
| [Cooler LCD](https://github.com/wubenson0419/cooler-lcd/releases/latest) | Required | Drives the cooler screen |
| [HWiNFO](https://www.hwinfo.com/download/) | Recommended | CPU temperature, pump speed |
| [Core Temp](https://www.alcpu.com/CoreTemp/) | Optional | CPU temperature only, if you skip HWiNFO |
| [Virtual Display Driver](https://github.com/VirtualDrivers/Virtual-Display-Driver/releases) | Optional | Only for using the cooler as a second screen |
| [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) | Usually present | Only if the settings window does not open |

For the time, CPU load and NVIDIA GPU readings, the first one is enough.

## 1. Install Cooler LCD

1. Download `CoolerLCD.exe` from [Releases](https://github.com/wubenson0419/cooler-lcd/releases/latest) and double-click it.
2. If Windows shows a blue warning, make sure the file came from the page above, then choose "More info" > "Run anyway".
3. Tick "Run at startup" and click "Install".

After you close the window it keeps playing from the tray. Click the icon to open it again.

## 2. Deal with InfoHub

Two apps fight over one screen, so keep only one. Pick one way:

- **Close it automatically**: Settings > "When InfoHub is running" > "Close it automatically". It is closed again whenever it starts by itself.
- **Stop it launching**: in InfoHub, open the settings at the top right and turn off launch at startup.
- **Uninstall it**: Windows Settings > Apps > InfoHub.

If the app says it cannot close InfoHub, InfoHub is usually running as administrator. Use the second or third way.

## 3. Install HWiNFO

1. Download it from the [official site](https://www.hwinfo.com/download/) and install it.
2. On launch, tick "Sensors-only" and click Start.
3. Open the settings of the sensor window (gear), tick "Shared Memory Support" and click OK.
4. To have it ready after boot, also tick "Auto Start" and "Minimize Sensors on Startup".

> [!NOTE]
> In the free edition, Shared Memory Support turns itself off after 12 hours. When the pump shows "N/A", repeat step 3.

You can turn off individual readings: Settings > the five switches under "Update data". Items that are off are not read and not shown.

If HWiNFO shows the pump speed but this app does not, post a screenshot in [Issues](https://github.com/wubenson0419/cooler-lcd/issues).

## 4. Layout, background, saves

- **Layout**: click to select, drag to move, scroll to resize, arrow keys to nudge. `Ctrl+Z` undoes.
- **Background**: pictures, GIFs and videos. Videos use the first 60 seconds; convert to MP4 (H.264) if one does not open.
- **Saves**: Aurora, Sunset and Starry sky are included. Changes save into the current one, so click "Duplicate" first to keep the original.

## 5. Use it as a second screen

1. Download Virtual Driver Control from [Releases](https://github.com/VirtualDrivers/Virtual-Display-Driver/releases), open it and click Install.
2. On its Displays page add a square resolution such as 800 x 800 to avoid black bars.
3. In Windows Settings > System > Display, set the new screen to "Extend".
4. In Cooler LCD, open Background > Second screen and pick it.

When you do not need it, choose "Disconnect this display" in Windows display settings. Some games' anti-cheat may not accept virtual display drivers; this has not been tested.

## 6. Let AI design for you

1. In Cooler LCD, open Settings > AI design and turn on "Let AI design for you". It is off by default.
2. With Claude Desktop: click "Add to Claude", then Install in the window Claude opens.
   With another AI app: click "Copy settings", paste them into its MCP settings file and restart that app.
3. Tell the AI what you want, for example "Make a deep-sea style for my cooler screen with a bigger clock".

The copied settings look like this:

```json
{
  "mcpServers": {
    "cooler-lcd": {
      "command": "C:\\Users\\you\\AppData\\Local\\Programs\\CoolerLCD\\CoolerLCD.exe",
      "args": ["/mcp"]
    }
  }
}
```

- The AI only makes new styles or changes the ones it made. It can't change styles you made or edited by hand. To go back, pick your style in Saves.
- To use your own pictures or videos, add them in Background first. The AI then sees their file names.
- The AI sees style previews, names, background file names and temperatures, but never a mirrored monitor. Only software on this computer can connect.
- The feature is free. Usage counts toward your own AI account.
- Cooler LCD must be running. Restart the AI app after updating Cooler LCD.

## 7. Updates

Open Update and click "Check for updates". When there is a new version, click "Update to …". It is downloaded from GitHub, verified and installed; your saves are kept.

## Troubleshooting

| Problem | What to do |
|---|---|
| Cooler screen not found | Check the USB cable from the cooler to the motherboard, and that your model is supported |
| Flicker or black screen | Make sure InfoHub is closed. Set "Frame size" back to 10 KB and lower "Frame rate" |
| No temperature or pump speed | HWiNFO must be open with "Shared Memory Support" ticked |
| Picture is upside down | Settings > "Orientation" |
| Settings window does not open | Install the WebView2 Runtime |
| Update cannot reach GitHub | Check your network, or download from Releases and double-click; it replaces the old version |

## Uninstall

Windows Settings > Apps > Cooler LCD > Uninstall. Saves, imported files, shortcuts, the startup entry and both app folders are all deleted and cannot be restored. The installer you downloaded, HWiNFO and other software are left alone. If you added it to Claude, remove the extension in Claude's settings yourself.

---

[Back to the project page](README.en.md)
