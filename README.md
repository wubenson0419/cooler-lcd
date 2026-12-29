<div align="center">

<b>繁體中文</b>　|　<a href="README.en.md">English</a>　|　<a href="README.zh-CN.md">简体中文</a>　|　<a href="README.ja.md">日本語</a>

<img src="docs/hero.webp" alt="水冷螢幕" width="100%">

<sub>示意圖。外框是畫的，螢幕內容由程式實際產生，三種都內建在存檔裡</sub>

# 水冷螢幕

把 ASUS TUF LC III 水冷頭上的螢幕，變成你自己排的時鐘和監控面板

<img alt="平台: Windows 10 | 11" src="https://img.shields.io/badge/%E5%B9%B3%E5%8F%B0-Windows%2010%20%7C%2011-2f81f7?style=flat-square">
<a href="LICENSE"><img alt="授權: MIT" src="https://img.shields.io/badge/%E6%8E%88%E6%AC%8A-MIT-2da44e?style=flat-square"></a>
<img alt="介面: 4 種語言" src="https://img.shields.io/badge/%E4%BB%8B%E9%9D%A2-4%20%E7%A8%AE%E8%AA%9E%E8%A8%80-8957e5?style=flat-square">
<a href="https://github.com/wubenson0419/cooler-lcd/releases/latest"><img alt="下載: 最新版" src="https://img.shields.io/badge/%E4%B8%8B%E8%BC%89-%E6%9C%80%E6%96%B0%E7%89%88-d29922?style=flat-square"></a>

</div>

## 功能

| | |
|---|---|
| **自己排版面** | 時間、日期、處理器與顯卡溫度、使用率、水泵轉速，都能搬動和改樣子 |
| **什麼都能當背景** | 圖片、GIF、影片，或另一個螢幕的即時畫面 |
| **多組存檔** | 一鍵切換，改了自動存 |
| **讓 AI 幫你設計** | 跟 Claude 等支援 MCP 的 AI 說想要的樣子，它會另外開一個新樣式 |
| **從 GitHub 更新** | 有新版會通知，按下更新才下載，核對過才安裝 |
| **四種語言** | 繁體中文、English、简体中文、日本語 |

<table>
<tr>
<td width="50%"><img src="docs/edit-zh-TW.webp" alt="排版面"></td>
<td width="50%"><img src="docs/save-zh-TW.webp" alt="存檔"></td>
</tr>
<tr>
<td align="center"><b>排版面</b><br><sub>拖著就能搬，大小、顏色、字型都能改</sub></td>
<td align="center"><b>存檔</b><br><sub>內建三個範例，做好的樣子可以隨時切換</sub></td>
</tr>
</table>

## 開始使用

1. 到 [Releases](https://github.com/wubenson0419/cooler-lcd/releases) 下載 `CoolerLCD.exe`
2. 關掉原廠的 InfoHub，或在設定裡選「自動關掉它」
3. 點兩下安裝，不需要系統管理員

完整步驟看 [使用教學](GUIDE.md)，包括 HWiNFO、副螢幕和常見問題。

> [!NOTE]
> 程式沒有數位簽章，Windows 可能會跳出警告。

## 需求

| 項目 | 需要 | 說明 |
|---|---|---|
| 系統 | Windows 10／11 | 要有 Microsoft WebView2 Runtime，多數電腦已內建 |
| 水冷 | ASUS TUF Gaming LC III 360 ARGB LCD | USB ID `0B05:1C7B`，目前只測過這一款 |
| 處理器溫度 | HWiNFO 或 Core Temp | HWiNFO 要開啟 Shared Memory Support |
| 水泵轉速 | HWiNFO | 同上 |
| 顯卡數據 | NVIDIA 顯示卡 | 其他品牌還不支援 |

## 自己編譯

安裝 Python 3，在專案資料夾執行：

```
python build.py
```

第一次會從 nuget.org 下載 WebView2 SDK，成品在 `out/CoolerLCD.exe`。

<details>
<summary>在 Linux 或 macOS 編譯</summary>

需要 mono 的 `mcs` 和 .NET Framework 4.8 參考組件：

```
python3 build.py --refs /path/to/.NETFramework/v4.8
```

</details>

<details>
<summary>檔案結構</summary>

```
cooler-lcd/
├── src/      主程式：畫面、感測器、安裝、更新
├── ui/       設定視窗
├── lang/     翻譯
├── assets/   圖示和範例圖
└── build.py  編譯腳本
```

</details>

<details>
<summary>新增語言</summary>

原始碼裡的繁體中文就是翻譯的鍵。在 `lang/` 加一個 JSON，再把語言代碼加進 `build.py` 和 `ui/page.html` 的 `LANGS`。沒翻到的字會顯示中文。目前的英文、簡體中文、日文由 AI 翻譯，歡迎修正。

</details>

## 聲明

> [!WARNING]
> 本專案和 ASUS 沒有任何關係。通訊方式是觀察裝置行為推出來的，使用風險請自負。

<div align="center">

[通訊格式](PROTOCOL.md)　·　[MIT 授權](LICENSE)　·　[第三方元件](THIRD-PARTY.md)

</div>
