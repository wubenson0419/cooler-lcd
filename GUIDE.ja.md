<div align="center">

<a href="GUIDE.md">繁體中文</a>　|　<a href="GUIDE.en.md">English</a>　|　<a href="GUIDE.zh-CN.md">简体中文</a>　|　<b>日本語</b>

</div>

# 使い方ガイド

作業はすべて、水冷を取り付けた Windows PC で行います。

| ソフト | 必要か | 用途 |
|---|---|---|
| [Cooler LCD](https://github.com/wubenson0419/cooler-lcd/releases/latest) | 必須 | 水冷ヘッドの液晶を制御 |
| [HWiNFO](https://www.hwinfo.com/download/) | 推奨 | CPU 温度、ポンプ回転数 |
| [Core Temp](https://www.alcpu.com/CoreTemp/) | 任意 | HWiNFO を使わず CPU 温度だけ表示したい場合 |
| [Virtual Display Driver](https://github.com/VirtualDrivers/Virtual-Display-Driver/releases) | 任意 | サブ画面として使う場合のみ |
| [WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/) | 通常は導入済み | 設定画面が開かない場合のみ |

時刻、CPU 使用率、NVIDIA GPU の値だけなら、最初の 1 つで十分です。

## 1. Cooler LCD のインストール

1. [Releases](https://github.com/wubenson0419/cooler-lcd/releases/latest) から `CoolerLCD.exe` をダウンロードしてダブルクリックします。
2. Windows の青い警告が出たら、上のページから入手したファイルであることを確認し、「詳細情報」→「実行」を選びます。
3. 「起動時に自動実行」にチェックを入れて「インストール」を押します。

ウィンドウを閉じてもトレイで再生が続きます。アイコンをクリックすると再び開きます。

## 2. 純正の InfoHub への対処

2 つのアプリが 1 つの画面を取り合うため、どちらか一方だけにします。次のいずれかを選んでください。

- **自動で終了**：設定 →「InfoHub が起動中のとき」→「自動で終了する」。勝手に起動しても終了させます。
- **自動起動を止める**：InfoHub 右上の設定で、起動時の自動起動をオフにします。
- **アンインストール**：Windows の設定 → アプリ → InfoHub。

「終了できません」と出る場合、InfoHub が管理者権限で動いていることが多いので、2 番目か 3 番目の方法を使ってください。

## 3. HWiNFO のインストール

1. [公式サイト](https://www.hwinfo.com/download/) からダウンロードしてインストールします。
2. 起動時に「Sensors-only」にチェックを入れて Start を押します。
3. センサー画面の設定（歯車）で「Shared Memory Support」にチェックを入れて OK を押します。
4. PC 起動後すぐ使うには、同じ画面で「Auto Start」と「Minimize Sensors on Startup」にもチェックを入れます。

> [!NOTE]
> 無料版の Shared Memory Support は 12 時間で自動的にオフになります。ポンプが「取得不可」になったら手順 3 をもう一度行ってください。

読み取る項目は個別にオフにできます：設定 →「データを更新」の下にある 5 つのスイッチ。オフの項目は読まず、表示もしません。

HWiNFO にはポンプ回転数が出るのに表示されない場合は、[Issues](https://github.com/wubenson0419/cooler-lcd/issues) に画面を投稿してください。

## 4. レイアウト、背景、保存

- **レイアウト**：クリックで選択、ドラッグで移動、ホイールで大きさ、矢印キーで微調整。`Ctrl+Z` で元に戻します。
- **背景**：画像、GIF、動画。動画は最初の 60 秒を使います。開けない場合は MP4（H.264）に変換してください。
- **保存**：オーロラ、夕焼け、星空の 3 種類が付属します。変更は現在のものに保存されるので、元を残すには先に「複製する」を押します。

## 5. サブ画面として使う

1. [Releases](https://github.com/VirtualDrivers/Virtual-Display-Driver/releases) から Virtual Driver Control を入手し、開いて Install を押します。
2. Displays ページで 800 x 800 などの正方形の解像度を追加すると、黒い帯が出にくくなります。
3. Windows の設定 → システム → ディスプレイで、新しい画面を「拡張」にします。
4. Cooler LCD の「背景」→「サブ画面」で選びます。

使わないときは、Windows のディスプレイ設定で「このディスプレイを切断する」を選びます。ゲームのアンチチートが仮想ディスプレイドライバーを受け入れない可能性がありますが、未確認です。

## 6. AI にデザインしてもらう

1. Cooler LCD の「設定」→「AI デザイン」で「AI にデザインしてもらう」をオンにします。初期状態はオフです。
2. Claude デスクトップ版がある場合：「Claude に追加」を押し、Claude に出る画面でインストールします。
   ほかの AI アプリの場合：「設定をコピー」を押して MCP 設定ファイルに貼り付け、アプリを再起動します。
3. 「水冷の画面に深海風のスタイルを作って。時計は大きめで」のように伝えます。

コピーされる設定の例：

```json
{
  "mcpServers": {
    "cooler-lcd": {
      "command": "C:\\Users\\ユーザー名\\AppData\\Local\\Programs\\CoolerLCD\\CoolerLCD.exe",
      "args": ["/mcp"]
    }
  }
}
```

- AI は新しいスタイルを作るか、自分で作ったものだけを変更します。自分で作ったスタイルや手で直したスタイルは変更されません。元に戻すには「保存」で選びます。
- 自分の画像や動画を使うには、先に「背景」で追加します。AI にはファイル名が見えます。
- AI にはプレビュー、名前、素材のファイル名、温度が見えますが、サブ画面の内容は見えません。接続できるのはこのパソコン上のソフトだけです。
- この機能は無料です。使用量は自分の AI アカウントに計上されます。
- Cooler LCD を起動しておく必要があります。Cooler LCD を更新したら、AI アプリも再起動してください。

## 7. 更新

「更新」ページで「更新を確認」を押します。新しい版があれば「… に更新」を押すと、GitHub からダウンロードし、検証してからインストールします。保存データは残ります。

## よくある問題

| 症状 | 対処 |
|---|---|
| 水冷液晶が見つからない | 水冷ヘッドとマザーボードの USB ケーブル、対応機種かどうかを確認 |
| ちらつく、暗くなる | InfoHub が終了しているか確認。「1枚の容量」を 10 KB に戻し、「フレームレート」を下げる |
| 温度やポンプが出ない | HWiNFO を起動し、「Shared Memory Support」を有効にする |
| 上下が逆 | 設定 →「画面の向き」 |
| 設定画面が開かない | WebView2 Runtime をインストール |
| 更新で接続できない | ネットワークを確認するか、Releases から手動でダウンロードしてダブルクリック（上書きされます） |

## アンインストール

Windows の設定 → アプリ → Cooler LCD → アンインストール。保存データ、取り込んだファイル、ショートカット、自動起動の設定、アプリのフォルダーをすべて削除し、元に戻せません。ダウンロードしたインストーラー、HWiNFO、その他のソフトには触れません。Claude に追加した場合、拡張機能は Claude の設定から自分で削除してください。

---

[プロジェクト説明に戻る](README.ja.md)
