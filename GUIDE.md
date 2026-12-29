<div align="center">

<b>繁體中文</b>　|　<a href="GUIDE.en.md">English</a>　|　<a href="GUIDE.zh-CN.md">简体中文</a>　|　<a href="GUIDE.ja.md">日本語</a>

</div>

# 使用教學

全部都在裝水冷的那台 Windows 電腦上做，手機不行。

| 軟體 | 要不要裝 | 用來做什麼 |
|---|---|---|
| [Cooler LCD](https://github.com/wubenson0419/cooler-lcd/releases/latest) | 必裝 | 控制水冷頭螢幕 |
| [HWiNFO](https://www.hwinfo.com/download/) | 建議 | 處理器溫度、水泵轉速 |
| [Core Temp](https://www.alcpu.com/CoreTemp/) | 選用 | 只要處理器溫度、不裝 HWiNFO 時用 |
| [Virtual Display Driver](https://github.com/VirtualDrivers/Virtual-Display-Driver/releases) | 選用 | 想把水冷頭當副螢幕才需要 |
| [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) | 通常已內建 | 設定視窗打不開才需要裝 |

只想看時間、處理器使用率和 NVIDIA 顯卡數據，裝第一個就夠了。

## 1. 安裝 Cooler LCD

1. 到 [Releases](https://github.com/wubenson0419/cooler-lcd/releases/latest) 下載 `CoolerLCD.exe`，點兩下。
2. Windows 跳出藍色警告時，確認檔案是從上面的頁面下載的，再按「其他資訊」→「仍要執行」。
3. 勾選「開機自動執行」，按「安裝」。

關掉視窗後它會留在右下角繼續播，點圖示可以再打開。

## 2. 處理原廠的 InfoHub

兩個程式會搶同一個螢幕，只能留一個。選一種做法：

- **自動關掉**：設定 →「InfoHub 開著時」→「自動關掉它」。之後它自己跑出來也會被關。
- **不讓它開機啟動**：打開 InfoHub，右上角設定裡把開機啟動關掉。
- **移除**：Windows 設定 → 應用程式 → 找到 InfoHub 解除安裝。

如果顯示「關不掉」，通常是 InfoHub 用系統管理員身分執行，請用第二或第三種。

## 3. 安裝 HWiNFO

1. 到 [官方網站](https://www.hwinfo.com/download/) 下載並安裝。
2. 打開時勾「Sensors-only」（只開感測器），按 Start。
3. 打開感測器視窗的設定（齒輪），勾選「Shared Memory Support」（共用資料），按 OK。
4. 想開機就能用，在同一個設定視窗勾選「Auto Start」（開機啟動）和「Minimize Sensors on Startup」（啟動時縮小）。

> [!NOTE]
> 免費版的 Shared Memory Support 滿 12 小時會自動關閉。水泵變成「讀不到」時，回到第 3 步再勾一次。

不想讀的項目可以個別關掉：設定 →「更新數據」下面的五個開關。關掉的不會讀，也不會顯示。

水泵轉速讀不到，但 HWiNFO 裡看得到時，把畫面截圖回報到 [Issues](https://github.com/wubenson0419/cooler-lcd/issues)。

## 4. 排版面、換背景、存檔

- **畫面**：點一下選取，拖著搬，滾輪改大小，方向鍵微調。`Ctrl+Z` 復原。
- **背景**：可以放圖片、GIF、影片。影片取前 60 秒，打不開就先轉成 MP4（H.264）。
- **存檔**：內建極光、日落、星空三個範例。改動會自動存進現在這一個，想留著原本的，先按「複製一個新的」。

## 5. 當副螢幕用

1. 到 [Releases](https://github.com/VirtualDrivers/Virtual-Display-Driver/releases) 下載 Virtual Driver Control，打開後按 Install 安裝驅動。
2. 在它的 Displays 頁加一個正方形解析度，例如 800 x 800，比較不會有黑邊。
3. Windows 設定 → 系統 → 顯示器，把新螢幕設成「延伸」。
4. Cooler LCD →「背景」→「副螢幕」，選新的那個。

暫時不用時，在 Windows 顯示器設定選「中斷此顯示器的連線」。有些遊戲的反作弊可能不接受虛擬螢幕驅動，這部分沒有測過。

## 6. 讓 AI 幫你設計

1. Cooler LCD →「設定」→「AI 設計」，打開「讓 AI 幫你設計」。預設是關的。
2. 有裝 Claude 桌面版：按「加進 Claude」，在 Claude 跳出的視窗按安裝。
   別的 AI 軟體：按「複製設定」，貼到它的 MCP 設定檔，再重開那個軟體。
3. 直接跟 AI 說，例如「幫水冷螢幕做一個深海感覺的樣式，時間大一點」。

複製出來的設定長這樣：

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

- AI 只會開新樣式，或改它自己做的。你做的、或你動手改過的，它都改不到。想換回來，到「存檔」點一下就好。
- 要用自己的圖片或影片，先在「背景」放進來，AI 就看得到檔名。
- AI 會看到樣式的預覽圖、名稱、素材檔名和溫度，看不到副螢幕的畫面。只有這台電腦上的軟體連得到。
- 這個功能不收費，用量算在你自己的 AI 帳號。
- Cooler LCD 要開著。更新 Cooler LCD 後，AI 軟體要重開一次。

## 7. 更新

「更新」頁按「檢查更新」。有新版時按「更新到 …」，會從 GitHub 下載、核對後安裝，存檔都會留著。

## 常見問題

| 狀況 | 怎麼辦 |
|---|---|
| 找不到水冷螢幕 | 檢查水冷頭接到主機板的 USB 線，並確認是支援的型號 |
| 畫面一直閃、變黑 | 確認 InfoHub 已關閉。設定裡把「每張大小」調回 10 KB、「流暢度」調低 |
| 溫度或水泵讀不到 | HWiNFO 要開著，而且「Shared Memory Support」有打勾 |
| 畫面上下顛倒 | 設定 →「畫面方向」 |
| 設定視窗打不開 | 安裝 WebView2 Runtime |
| 更新說連不上 | 檢查網路，或到 Releases 手動下載再點兩下，會直接蓋過舊版 |

## 移除

Windows 設定 → 應用程式 → Cooler LCD → 解除安裝。存檔、素材、捷徑和開機設定會全部刪掉，連資料夾都不留，無法復原。你當初下載的安裝檔、HWiNFO 和其他軟體都不會動。有加進 Claude 的話，擴充功能要到 Claude 的設定裡自己移除。

---

[回到專案說明](README.md)
