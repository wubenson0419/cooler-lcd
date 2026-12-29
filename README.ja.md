[繁體中文](README.md) | [English](README.en.md) | [简体中文](README.zh-CN.md) | **日本語**

# 水冷液晶（Cooler LCD）

ASUS TUF Gaming LC III 360 ARGB LCD の水冷ヘッド液晶向けの小さなオープンソースアプリです。純正の InfoHub の代わりに画面を表示します。

> ASUS とは無関係です。通信方式は機器の挙動を観察して推定したもので、上記の 1 機種でのみ確認しています。自己責任でご利用ください。

![画面](docs/screenshot-ja.png)

## できること

- 時刻、日付、CPU／GPU の温度と使用率、ポンプ回転数を、位置・大きさ・色まで自由に配置
- 背景は画像、GIF、動画、または別のモニターのリアルタイム表示（仮想ディスプレイドライバーと組み合わせるとサブ画面になります）
- 複数の保存、明るさと画質の調整、自動起動、管理者権限は不要
- 表示言語は繁體中文、简体中文、English、日本語

## 必要なもの

- Windows 10／11 と Microsoft WebView2 Runtime（ほとんどの PC に入っています）
- 対応水冷：USB ID `0B05:1C7B`
- CPU 温度には HWiNFO（Shared Memory Support を有効化）か Core Temp、ポンプ回転数には HWiNFO が必要
- GPU の値は現在 NVIDIA のみ対応
- 先に InfoHub を終了してください。同時に動かすと画面を取り合います

## インストールとビルド

Releases にインストーラーがあれば、`CoolerLCD.exe` をダウンロードしてダブルクリックします。コード署名がないため、Windows が警告を出すことがあります。自分でビルドする場合は Python 3 を入れて、プロジェクトのフォルダーで実行します：

```
python build.py
```

初回のビルドでは nuget.org から WebView2 SDK を取得します。出力は `out/CoolerLCD.exe` です。Linux／macOS では mono の `mcs` と .NET Framework 4.8 の参照アセンブリが必要です：

```
python3 build.py --refs /path/to/.NETFramework/v4.8
```

## 言語の追加

ソース内の繁体字中国語が翻訳のキーです。`lang/` に JSON を追加し、`build.py` の `LANGS` と `ui/page.html` の `LANGS` に言語コードを足してください。未翻訳の文字は中国語で表示されます。現在の简体中文、English、日本語は AI 翻訳です。修正を歓迎します。

## その他

- [通信仕様](PROTOCOL.en.md)
- ライセンス：MIT。サードパーティー： [LICENSE](LICENSE) · [THIRD-PARTY.md](THIRD-PARTY.md)
