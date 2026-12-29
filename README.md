**繁體中文** | [English](README.en.md) | [简体中文](README.zh-CN.md) | [日本語](README.ja.md)

# 水冷螢幕（Cooler LCD）

給 ASUS TUF Gaming LC III 360 ARGB LCD 水冷頭螢幕用的開源小程式，用來取代原廠的 InfoHub 播放畫面。

> 本專案和 ASUS 沒有任何關係。通訊方式是觀察裝置行為推出來的，只在上述一個型號測過，使用風險請自負。

![畫面](docs/screenshot-zh-TW.png)

## 可以做什麼

- 時間、日期、處理器／顯卡溫度與使用率、水泵轉速，位置、大小、顏色都能自己排
- 背景可用圖片、GIF、影片，或另一個螢幕的即時畫面（搭配虛擬螢幕驅動就是副螢幕）
- 多組存檔、亮度與畫質調整、開機自動執行、不需要系統管理員
- 介面支援繁體中文、简体中文、English、日本語

## 需求

- Windows 10／11 與 Microsoft WebView2 Runtime（多數電腦已內建）
- 支援的水冷：USB ID `0B05:1C7B`
- 處理器溫度需要 HWiNFO（開啟 Shared Memory Support）或 Core Temp；水泵轉速需要 HWiNFO
- 顯卡數據目前只支援 NVIDIA
- 使用前請先關閉 InfoHub，兩個程式會搶螢幕

## 安裝與編譯

如果本頁右側的 Releases 有安裝檔，下載 `CoolerLCD.exe` 點兩下即可。執行檔沒有數位簽章，Windows 可能跳出警告。也可以自己編譯：安裝 Python 3 後在專案資料夾執行：

```
python build.py
```

第一次編譯會從 nuget.org 下載 WebView2 SDK，成品在 `out/CoolerLCD.exe`。Linux／macOS 需要 mono 的 `mcs` 和 .NET Framework 4.8 參考組件：

```
python3 build.py --refs /path/to/.NETFramework/v4.8
```

## 新增語言

原始碼裡的繁體中文就是翻譯的鍵。在 `lang/` 加一個 JSON，再把語言代碼加進 `build.py` 的 `LANGS`、`ui/page.html` 的 `LANGS` 清單。缺的字串會顯示中文。目前的简体中文、English、日本語是 AI 翻譯的，歡迎修正。

## 其他

- [通訊格式](PROTOCOL.md)
- 授權：MIT。第三方元件見 [LICENSE](LICENSE) · [THIRD-PARTY.md](THIRD-PARTY.md)
