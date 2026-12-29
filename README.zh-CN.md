[繁體中文](README.md) | [English](README.en.md) | **简体中文** | [日本語](README.ja.md)

# 水冷屏幕（Cooler LCD）

给 ASUS TUF Gaming LC III 360 ARGB LCD 水冷头屏幕用的开源小程序，用来代替原厂的 InfoHub 播放画面。

> 本项目与 ASUS 没有任何关系。通信方式是观察设备行为推出来的，只在上述一个型号上测试过，使用风险请自负。

![界面](docs/screenshot-zh-CN.png)

## 能做什么

- 时间、日期、处理器／显卡温度与使用率、水泵转速，位置、大小、颜色都能自己排
- 背景可用图片、GIF、视频，或另一个显示器的实时画面（配合虚拟显示器驱动就是副屏）
- 多组存档、亮度与画质调整、开机自启、不需要管理员权限
- 界面支持繁體中文、简体中文、English、日本語

## 需求

- Windows 10／11 与 Microsoft WebView2 Runtime（多数电脑已内置）
- 支持的水冷：USB ID `0B05:1C7B`
- 处理器温度需要 HWiNFO（开启 Shared Memory Support）或 Core Temp；水泵转速需要 HWiNFO
- 显卡数据目前只支持 NVIDIA
- 使用前请先关闭 InfoHub，两个程序会抢屏幕

## 安装与编译

如果 Releases 里有安装包，下载 `CoolerLCD.exe` 双击即可。程序没有数字签名，Windows 可能弹出警告。也可以自己编译：装好 Python 3 后在项目文件夹运行：

```
python build.py
```

首次编译会从 nuget.org 下载 WebView2 SDK，产物在 `out/CoolerLCD.exe`。Linux／macOS 需要 mono 的 `mcs` 和 .NET Framework 4.8 参考程序集：

```
python3 build.py --refs /path/to/.NETFramework/v4.8
```

## 添加语言

源码里的繁体中文就是翻译的键。在 `lang/` 加一个 JSON，再把语言代码加进 `build.py` 的 `LANGS` 和 `ui/page.html` 的 `LANGS` 列表。缺少的文字会显示中文。现有的简体中文、English、日本語是 AI 翻译的，欢迎指正。

## 其他

- [通信格式](PROTOCOL.md)
- 许可：MIT。第三方组件见 [LICENSE](LICENSE) · [THIRD-PARTY.md](THIRD-PARTY.md)
