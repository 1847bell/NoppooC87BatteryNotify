# NOPPOO C87Pro 电量托盘

一款在 Windows 系统托盘持续显示 NOPPOO C87Pro 键盘电量百分比的小工具。

程序通过标准 Windows HID API 直接查询 2.4G 接收器，运行时不需要官方驱动、
USBPcap、Wireshark 或其他第三方 HID 组件。

> [!IMPORTANT]
> 本项目仅在 NOPPOO C87Pro 的 2.4G 模式下做过实机测试。其他采用相同固件、使用相同接收器 USB ID 和 HID 电量协议的键盘理论上可通用，实际兼容性尚未验证。蓝牙和有线模式不在支持范围内。

## 功能

- 显示键盘电量百分比，键盘关闭或失去连接时显示离线
- 在“数字”和“图标+数字”两种显示方式之间切换
- 支持立即刷新、预设刷新间隔和 1 至 1440 分钟的自定义间隔
- 自动保存显示方式和刷新间隔
- 可选当前用户开机启动
- 自动适配 Windows 任务栏的明暗主题

## 截图

| 托盘菜单 | 自定义刷新间隔 |
| --- | --- |
| ![托盘菜单显示键盘电量](image/screenshots/tray-menu.png) | ![自定义电量刷新间隔](image/screenshots/refresh-interval.png) |

## 使用

运行前请安装 .NET 10 Desktop Runtime（Windows x64），然后下载 `NoppooBattery.exe`。[下载 .NET 运行时](https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0) · [GitHub Releases](https://github.com/1847bell/NoppooC87BatteryNotify/releases)
启动后程序常驻系统托盘，Windows 可能会先把图标放入隐藏图标区域。

若读取失败，请退出键盘管理软件或断开网页驱动的设备连接后再刷新。

右键托盘图标可以立即刷新、调整刷新间隔、切换显示方式、设置开机启动或退出程序。
默认刷新间隔为 10 分钟，默认显示方式为“图标+数字”。设置文件位于：

```text
%LocalAppData%\NoppooBattery\settings.json
```

## 构建

需要安装 .NET 10 SDK。在仓库目录执行：

```powershell
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained false `
  -p:PublishSelfContained=false `
  -p:PublishSingleFile=true `
  -p:DebugType=None `
  -p:DebugSymbols=false `
  -o publish
```

发布完成后运行：

```powershell
.\publish\NoppooBattery.exe
```

## 实机测试

- 型号：NOPPOO C87Pro
- 固件版本：`ID913_V102`
- 连接方式：2.4G 接收器
- USB 硬件 ID：`USB\VID_3151&PID_4011`

电量和在线状态通过接收器的 `0xF7` 状态查询读取。

## 参考与感谢

本项目参考 sharkfin 的状态查询和电量字段说明。感谢该项目整理并公开 2.4G 接收器的 HID 协议。[dniminenn/sharkfin](https://github.com/dniminenn/sharkfin) · [2.4G 接收器协议](https://github.com/dniminenn/sharkfin/blob/master/docs/PROTOCOL.md#24-ghz-receiver)

## 协作开发

本项目由 [1847bell](https://github.com/1847bell) 与 OpenAI Codex 协作开发。

## 许可证

本项目使用 [GNU General Public License v3.0](LICENSE)。
