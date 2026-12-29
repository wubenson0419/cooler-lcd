<div align="center">

<a href="GUIDE.md">繁體中文</a>　|　<a href="GUIDE.en.md">English</a>　|　<b>简体中文</b>　|　<a href="GUIDE.ja.md">日本語</a>

</div>

# 使用教学

全部都在装水冷的那台 Windows 电脑上做，手机不行。

| 软件 | 要不要装 | 用来做什么 |
|---|---|---|
| [Cooler LCD](https://github.com/wubenson0419/cooler-lcd/releases/latest) | 必装 | 控制水冷头屏幕 |
| [HWiNFO](https://www.hwinfo.com/download/) | 建议 | 处理器温度、水泵转速 |
| [Core Temp](https://www.alcpu.com/CoreTemp/) | 可选 | 只要处理器温度、不装 HWiNFO 时用 |
| [Virtual Display Driver](https://github.com/VirtualDrivers/Virtual-Display-Driver/releases) | 可选 | 想把水冷头当副屏才需要 |
| [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) | 通常已内置 | 设置窗口打不开才需要装 |

只想看时间、处理器使用率和 NVIDIA 显卡数据，装第一个就够了。

## 1. 安装 Cooler LCD

1. 到 [Releases](https://github.com/wubenson0419/cooler-lcd/releases/latest) 下载 `CoolerLCD.exe`，双击。
2. Windows 弹出蓝色警告时，确认文件是从上面的页面下载的，再点「更多信息」→「仍要运行」。
3. 勾选「开机自动运行」，点「安装」。

关掉窗口后它会留在右下角继续播，点图标可以再打开。

## 2. 处理原厂的 InfoHub

两个程序会抢同一个屏幕，只能留一个。选一种做法：

- **自动关掉**：设置 →「InfoHub 开着时」→「自动关掉它」。之后它自己跑出来也会被关。
- **不让它开机启动**：打开 InfoHub，右上角设置里把开机启动关掉。
- **卸载**：Windows 设置 → 应用 → 找到 InfoHub 卸载。

如果显示「关不掉」，通常是 InfoHub 用管理员身份运行，请用第二或第三种。

## 3. 安装 HWiNFO

1. 到 [官方网站](https://www.hwinfo.com/download/) 下载并安装。
2. 打开时勾「Sensors-only」（只开传感器），点 Start。
3. 打开传感器窗口的设置（齿轮），勾选「Shared Memory Support」（共享数据），点 OK。
4. 想开机就能用，在同一个设置窗口勾选「Auto Start」（开机启动）和「Minimize Sensors on Startup」（启动时最小化）。

> [!NOTE]
> 免费版的 Shared Memory Support 满 12 小时会自动关闭。水泵变成「读不到」时，回到第 3 步再勾一次。

不想读的项目可以单独关掉：设置 →「更新数据」下面的五个开关。关掉的不会读，也不会显示。

水泵转速读不到，但 HWiNFO 里看得到时，把画面截图反馈到 [Issues](https://github.com/wubenson0419/cooler-lcd/issues)。

## 4. 排版面、换背景、存档

- **画面**：点一下选取，拖着搬，滚轮改大小，方向键微调。`Ctrl+Z` 复原。
- **背景**：可以放图片、GIF、视频。视频取前 60 秒，打不开就先转成 MP4（H.264）。
- **存档**：内置极光、日落、星空三个范例。改动会自动存进现在这一个，想留着原本的，先点「复制一个新的」。

## 5. 当副屏用

1. 到 [Releases](https://github.com/VirtualDrivers/Virtual-Display-Driver/releases) 下载 Virtual Driver Control，打开后点 Install 安装驱动。
2. 在它的 Displays 页加一个正方形分辨率，例如 800 x 800，比较不会有黑边。
3. Windows 设置 → 系统 → 屏幕，把新屏幕设成「扩展」。
4. Cooler LCD →「背景」→「副屏幕」，选新的那个。

暂时不用时，在 Windows 屏幕设置选「断开此显示器连接」。有些游戏的反作弊可能不接受虚拟显示器驱动，这部分没有测过。

## 6. 让 AI 帮你设计

1. Cooler LCD →「设置」→「AI 设计」，打开「让 AI 帮你设计」。默认是关的。
2. 装了 Claude 桌面版：点「添加到 Claude」，在 Claude 弹出的窗口点安装。
   别的 AI 软件：点「复制设置」，粘贴到它的 MCP 配置文件，再重开那个软件。
3. 直接跟 AI 说，例如「帮水冷屏幕做一个深海感觉的样式，时间大一点」。

复制出来的设置长这样：

```json
{
  "mcpServers": {
    "cooler-lcd": {
      "command": "C:\\Users\\你的名字\\AppData\\Local\\Programs\\CoolerLCD\\CoolerLCD.exe",
      "args": ["/mcp"]
    }
  }
}
```

- AI 只会开新样式，或改它自己做的。你做的、或你动手改过的，它都改不到。想换回来，到「存档」点一下就好。
- 要用自己的图片或视频，先在「背景」放进来，AI 就看得到文件名。
- AI 会看到样式的预览图、名称、素材文件名和温度，看不到副屏的画面。只有这台电脑上的软件连得到。
- 这个功能不收费，用量算在你自己的 AI 账号。
- Cooler LCD 要开着。更新 Cooler LCD 后，AI 软件要重开一次。

## 7. 更新

「更新」页点「检查更新」。有新版时点「更新到 …」，会从 GitHub 下载、核对后安装，存档都会留着。

## 常见问题

| 状况 | 怎么办 |
|---|---|
| 找不到水冷屏幕 | 检查水冷头接到主板的 USB 线，并确认是支持的型号 |
| 画面一直闪、变黑 | 确认 InfoHub 已关闭。设置里把「每张大小」调回 10 KB、「流畅度」调低 |
| 温度或水泵读不到 | HWiNFO 要开着，而且「Shared Memory Support」有打勾 |
| 画面上下颠倒 | 设置 →「画面方向」 |
| 设置窗口打不开 | 安装 WebView2 Runtime |
| 更新说连不上 | 检查网络，或到 Releases 手动下载再双击，会直接盖过旧版 |

## 卸载

Windows 设置 → 应用 → Cooler LCD → 卸载。存档、素材、快捷方式和开机设置会全部删掉，连文件夹都不留，无法恢复。你当初下载的安装包、HWiNFO 和其他软件都不会动。有添加到 Claude 的话，扩展要到 Claude 的设置里自己移除。

---

[回到项目说明](README.zh-CN.md)
