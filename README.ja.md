<div align="center">

<a href="README.md">繁體中文</a>　|　<a href="README.en.md">English</a>　|　<a href="README.zh-CN.md">简体中文</a>　|　<b>日本語</b>

<img src="docs/hero.webp" alt="水冷液晶" width="100%">

<sub>イメージ図。外枠は描いたもの、画面の内容は実際の出力です。3 種類とも保存データとして付属します</sub>

# 水冷液晶

ASUS TUF LC III 水冷ヘッドの液晶を、自分で配置できる時計とモニターパネルに

<img alt="対応: Windows 10 | 11" src="https://img.shields.io/badge/%E5%AF%BE%E5%BF%9C-Windows%2010%20%7C%2011-2f81f7?style=flat-square">
<a href="LICENSE"><img alt="ライセンス: MIT" src="https://img.shields.io/badge/%E3%83%A9%E3%82%A4%E3%82%BB%E3%83%B3%E3%82%B9-MIT-2da44e?style=flat-square"></a>
<img alt="表示: 4 言語" src="https://img.shields.io/badge/%E8%A1%A8%E7%A4%BA-4%20%E8%A8%80%E8%AA%9E-8957e5?style=flat-square">
<a href="https://github.com/wubenson0419/cooler-lcd/releases/latest"><img alt="ダウンロード: 最新版" src="https://img.shields.io/badge/%E3%83%80%E3%82%A6%E3%83%B3%E3%83%AD%E3%83%BC%E3%83%89-%E6%9C%80%E6%96%B0%E7%89%88-d29922?style=flat-square"></a>

</div>

## 機能

| | |
|---|---|
| **自由なレイアウト** | 時刻、日付、CPU と GPU の温度・使用率、ポンプ回転数を好きな場所と見た目に |
| **背景も自由** | 画像、GIF、動画、または別のモニターのリアルタイム表示 |
| **複数の保存** | ワンクリックで切り替え、変更は自動保存 |
| **AI にデザインしてもらう** | Claude など MCP 対応の AI にほしい見た目を伝えると、新しいスタイルを作成 |
| **GitHub から更新** | 新しい版を通知。押したときだけダウンロードし、検証してからインストール |
| **4 つの言語** | 繁體中文、English、简体中文、日本語 |

<table>
<tr>
<td width="50%"><img src="docs/edit-ja.webp" alt="レイアウト"></td>
<td width="50%"><img src="docs/save-ja.webp" alt="保存"></td>
</tr>
<tr>
<td align="center"><b>レイアウト</b><br><sub>ドラッグで移動。大きさ、色、フォントも変更可能</sub></td>
<td align="center"><b>保存</b><br><sub>サンプル 3 種類付き。いつでも切り替え可能</sub></td>
</tr>
</table>

## 使い方

1. [Releases](https://github.com/wubenson0419/cooler-lcd/releases) から `CoolerLCD.exe` をダウンロード
2. 純正の InfoHub を終了するか、設定で「自動で終了する」を選択
3. ダブルクリックでインストール。管理者権限は不要

詳しい手順は [使い方ガイド](GUIDE.ja.md) へ。HWiNFO、サブ画面、よくある問題も載せています。

> [!NOTE]
> コード署名がないため、Windows が警告を出すことがあります。

## 必要なもの

| 項目 | 必要 | 説明 |
|---|---|---|
| システム | Windows 10／11 | Microsoft WebView2 Runtime が必要（ほとんどの PC に入っています） |
| 水冷 | ASUS TUF Gaming LC III 360 ARGB LCD | USB ID `0B05:1C7B`。確認済みはこの機種のみ |
| CPU 温度 | HWiNFO または Core Temp | HWiNFO は Shared Memory Support を有効化 |
| ポンプ回転数 | HWiNFO | 同上 |
| GPU の値 | NVIDIA のグラフィックカード | 他社製は未対応 |

## 自分でビルド

Python 3 を入れて、プロジェクトのフォルダーで実行：

```
python build.py
```

初回は nuget.org から WebView2 SDK を取得します。出力は `out/CoolerLCD.exe` です。

<details>
<summary>Linux / macOS でのビルド</summary>

mono の `mcs` と .NET Framework 4.8 の参照アセンブリが必要です：

```
python3 build.py --refs /path/to/.NETFramework/v4.8
```

</details>

<details>
<summary>ファイル構成</summary>

```
cooler-lcd/
├── src/      本体：描画、センサー、インストール、更新
├── ui/       設定画面
├── lang/     翻訳
├── assets/   アイコンとサンプル画像
└── build.py  ビルドスクリプト
```

</details>

<details>
<summary>言語の追加</summary>

ソース内の繁体字中国語が翻訳のキーです。`lang/` に JSON を追加し、`build.py` と `ui/page.html` の `LANGS` に言語コードを足してください。未翻訳の文字は中国語で表示されます。現在の英語、簡体字中国語、日本語は AI 翻訳です。修正を歓迎します。

</details>

## 免責事項

> [!WARNING]
> ASUS とは無関係です。通信方式は機器の挙動を観察して推定したものです。自己責任でご利用ください。

<div align="center">

[通信仕様](PROTOCOL.en.md)　·　[MIT ライセンス](LICENSE)　·　[サードパーティー](THIRD-PARTY.md)

</div>
