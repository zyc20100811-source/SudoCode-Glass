# SudoCode Glass

在 Windows 桌面上查看 [SudoCode](https://sudocode.chat/) 账户余额、累计请求、消费和各模型用量。可独立运行，也可跟随 ChatGPT 桌面窗口。非官方项目。

**[下载 Windows x64 版](https://github.com/zyc20100811-source/SudoCode-Glass/releases/latest)** · [余额接口说明](https://sudocode.chat/docs/claude-code)

<p><img src="./Motion.gif" width="320" alt="用量卡片、玻璃交互和通知模式演示">　<img src="./Orb.png" width="72" alt="侧边悬浮球"></p>

图中使用演示数据。

## 快速开始

1. 从 Releases 下载 `SudoCode-Glass-win-x64.zip`，完整解压到固定目录。需要 Windows 10/11 x64、.NET Framework 4.8 和 [Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。
2. 运行 `SudoCode.exe`，点击登录，在独立的 WebView2 窗口进入 SudoCode 账户概览。默认每两分钟刷新一次。
3. 可选关联一个 SudoCode API Key 来查看该 Key 的额度。请自行确认它和登录账户一致。账户统计涵盖整个账户，模型排行按控制台所选时段汇总。

## 桌面操作

| 操作 | 效果 |
| --- | --- |
| 点击模型用量 | 展开排行，点击右上角切换请求数和 Token，悬停查看占比 |
| 点击 ⋯ 左侧的圆圈竖线按钮 | 收起成自动贴边的悬浮球，拖动换边，单击还原 |
| 拖动标题栏 | 移动挂件并暂停跟随，在 ⋯ 菜单恢复 |
| 图片按钮或 ⋯ 菜单 | 选择本地图片、内置背景、通知卡片或纯透明模式 |
| ⋯ → 随 ChatGPT 启动 | 可选启用当前用户的启动快捷方式，关闭 ChatGPT 后保留挂件 |

联动程序 `SudoCodeLink.exe` 每三秒检查一次 ChatGPT 可见主窗口。移动或删除程序前请从菜单关闭联动，再退出挂件。玻璃折射作用于挂件背景，无需桌面截图。

## 数据与隐私

- 登录数据由独立 WebView2 配置保存。挂件从概览卡片和站点加载的 `/api/data/self` 读取统计。若站点改版或数据标为旧，请在控制台复核。
- 关联 Key 时通过 HTTPS 请求 `https://api.sudocode.chat/api/account/balance`，本机用 Windows DPAPI 按当前用户加密保存。点击 Key 额度可移除本地关联，站点上的 Key 仍然有效。
- 设置、浏览器数据和加密的 Key 位于 `%LOCALAPPDATA%\SudoCodeMeter`。请勿分享该目录、凭证或包含真实账户信息的截图。

## 从源码构建

在 Windows x64 上用 PowerShell 运行以下命令。

```powershell
.\build.ps1
```

脚本从 NuGet 下载并校验 Microsoft.Web.WebView2 1.0.2903.40，调用 .NET Framework 的 C# 编译器，运行离线界面和数据解析测试，并输出 `dist/SudoCode-Glass-win-x64.zip`。发行包中的 LICENSE.txt 和 NOTICE.txt 对应 Microsoft WebView2 依赖。

入口是 Widget.cs。Chart.cs 和 read.js 负责统计，Glass.cs、Fluid.cs、Motion.cs、Water.cs 和 Optics.cs 负责界面与动效，Orb.cs 和 Link.cs 分别管理悬浮球和联动启动。
