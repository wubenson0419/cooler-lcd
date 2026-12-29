<div align="center">

<a href="README.md">繁體中文</a>　|　<a href="README.en.md">English</a>　|　<b>简体中文</b>　|　<a href="README.ja.md">日本語</a>

<img src="docs/hero.webp" alt="水冷屏幕" width="100%">

<sub>示意图。外框是画的，屏幕内容由程序实际生成，三种都内置在存档里</sub>

# 水冷屏幕

把 ASUS TUF LC III 水冷头上的屏幕，变成你自己排的时钟和监控面板

<img alt="平台: Windows 10 | 11" src="https://img.shields.io/badge/%E5%B9%B3%E5%8F%B0-Windows%2010%20%7C%2011-2f81f7?style=flat-square">
<a href="LICENSE"><img alt="许可: MIT" src="https://img.shields.io/badge/%E8%AE%B8%E5%8F%AF-MIT-2da44e?style=flat-square"></a>
<img alt="界面: 4 种语言" src="https://img.shields.io/badge/%E7%95%8C%E9%9D%A2-4%20%E7%A7%8D%E8%AF%AD%E8%A8%80-8957e5?style=flat-square">
<a href="https://github.com/wubenson0419/cooler-lcd/releases/latest"><img alt="下载: 最新版" src="https://img.shields.io/badge/%E4%B8%8B%E8%BD%BD-%E6%9C%80%E6%96%B0%E7%89%88-d29922?style=flat-square"></a>

</div>

## 功能

| | |
|---|---|
| **自己排版面** | 时间、日期、处理器与显卡温度、使用率、水泵转速，都能移动和改样子 |
| **什么都能当背景** | 图片、GIF、视频，或另一个显示器的实时画面 |
| **多组存档** | 一键切换，改了自动存 |
| **让 AI 帮你设计** | 跟 Claude 等支持 MCP 的 AI 说想要的样子，它会另外开一个新样式 |
| **从 GitHub 更新** | 有新版会通知，点了更新才下载，核对过才安装 |
| **四种语言** | 繁體中文、English、简体中文、日本語 |

<table>
<tr>
<td width="50%"><img src="docs/edit-zh-CN.webp" alt="排版面"></td>
<td width="50%"><img src="docs/save-zh-CN.webp" alt="存档"></td>
</tr>
<tr>
<td align="center"><b>排版面</b><br><sub>拖着就能搬，大小、颜色、字体都能改</sub></td>
<td align="center"><b>存档</b><br><sub>内置三个范例，做好的样子可以随时切换</sub></td>
</tr>
</table>

## 开始使用

1. 到 [Releases](https://github.com/wubenson0419/cooler-lcd/releases) 下载 `CoolerLCD.exe`
2. 关掉原厂的 InfoHub，或在设置里选「自动关掉它」
3. 双击安装，不需要管理员权限

完整步骤看 [使用教学](GUIDE.zh-CN.md)，包括 HWiNFO、副屏和常见问题。

> [!NOTE]
> 程序没有数字签名，Windows 可能会弹出警告。

## 需求

| 项目 | 需要 | 说明 |
|---|---|---|
| 系统 | Windows 10／11 | 需要 Microsoft WebView2 Runtime，多数电脑已内置 |
| 水冷 | ASUS TUF Gaming LC III 360 ARGB LCD | USB ID `0B05:1C7B`，目前只测过这一款 |
| 处理器温度 | HWiNFO 或 Core Temp | HWiNFO 要开启 Shared Memory Support |
| 水泵转速 | HWiNFO | 同上 |
| 显卡数据 | NVIDIA 显卡 | 其他品牌还不支持 |

## 自己编译

安装 Python 3，在项目文件夹运行：

```
python build.py
```

第一次会从 nuget.org 下载 WebView2 SDK，产物在 `out/CoolerLCD.exe`。

<details>
<summary>在 Linux 或 macOS 编译</summary>

需要 mono 的 `mcs` 和 .NET Framework 4.8 参考程序集：

```
python3 build.py --refs /path/to/.NETFramework/v4.8
```

</details>

<details>
<summary>文件结构</summary>

```
cooler-lcd/
├── src/      主程序：画面、传感器、安装、更新
├── ui/       设置窗口
├── lang/     翻译
├── assets/   图标和范例图
└── build.py  编译脚本
```

</details>

<details>
<summary>添加语言</summary>

源码里的繁体中文就是翻译的键。在 `lang/` 加一个 JSON，再把语言代码加进 `build.py` 和 `ui/page.html` 的 `LANGS`。没翻到的字会显示中文。现有的英文、简体中文、日文由 AI 翻译，欢迎指正。

</details>

## 声明

> [!WARNING]
> 本项目与 ASUS 没有任何关系。通信方式是观察设备行为推出来的，使用风险请自负。

<div align="center">

[通信格式](PROTOCOL.md)　·　[MIT 许可](LICENSE)　·　[第三方组件](THIRD-PARTY.md)

</div>
