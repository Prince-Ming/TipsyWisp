# TipsyWisp · 微醺小幽灵

Windows 桌宠旁的一杯粉色气泡酒。液面表示 ChatGPT / Codex 的 5 小时剩余额度，杯垫表示每周剩余。把鼠标移到酒杯上即可查看百分比和北京时间重置时间。

## 下载安装

**[下载 TipsyWisp v1.0.0 · Windows x64 ZIP](https://github.com/Prince-Ming/TipsyWisp/raw/main/downloads/TipsyWisp-v1.0.0-win-x64.zip)** · Windows 10/11 · .NET Framework 4.8 · 免编译

1. 解压上面的压缩包。里面有酒杯启动器、中文说明和许可文件。
2. 如果还没有桌宠，请从[原作者发布页](https://github.com/NagasakiS0y0/pukeygoddess-pet/releases/tag/v1.6.1)下载 `pukeygoddess-pet-win-x64-standalone.exe`，和 `TipsyWisp.exe` 放在同一文件夹。
3. 双击 `TipsyWisp.exe`。已安装兼容桌宠的用户也可以在弹窗中选择自己的桌宠程序。

下载包未签名，不含游戏美术或桌宠本体。配合上游原版运行时沿用原版配色。需要玫瑰粉校色时，请按下方步骤构建。

<details><summary>校验 ZIP 的 SHA-256</summary>

```text
365E098808B836E43F0532E8C37A83611863872CCA16A807466A9B66CD897900
```

</details>

![酒杯、悬浮数字和记分板，使用演示数据](Preview.png)

## 使用

- 在托盘菜单切换左下角记分板和贴身飘字，调整酒杯大小、位置和环绕距离。
- 全屏或识别到游戏时暂停显示。也可以手动开启游戏模式或添加窗口化游戏。
- 可选玫瑰粉校色版会保留深色描边，调整发色和服装色调。建议从 100% 或 124% 亮度开始。
- 退出旧版桌宠和酒杯后运行 `dist\TipsyWisp.exe`。若只构建了启动器，可选择已有的上游桌宠程序。

## 从源码构建

Windows x64，PowerShell 和 .NET Framework 4.8。只编译酒杯和启动器时运行

```powershell
.\build.ps1
```

同时构建校色版需安装 .NET 10 SDK，并下载解压 [NagasakiS0y0 的桌宠 v1.6.1 源码](https://github.com/NagasakiS0y0/pukeygoddess-pet/tree/v1.6.1)。把参数换成包含 src 目录的上游根目录。

```powershell
.\build.ps1 -Upstream 'D:\Projects\pukeygoddess-pet-1.6.1'
```

脚本在 build 目录内创建独立副本，覆盖三个校色相关源码文件并输出到 dist。原上游目录保持不变。生成的桌宠需要 .NET 10 Desktop Runtime。可用以下指令生成演示图，不需要登录账号。

```powershell
.\dist\TipsyWisp.exe --preview demo.png
```

## 额度与本地设置

ChatGPT 读数依赖本机已登录的 Codex 及其 app-server，约每分钟刷新。Gemini 读数依赖可选的 `agy usage --json`，自动查询失败后可以在托盘手动重试。外部工具更新可能影响可用性，缺失数据不代表额度为零。

偏好、代理和启动路径等保存在 `%LOCALAPPDATA%\TipsyWisp`。请勿公开这些文件。启动器会调整桌宠的亮度和全屏偏好。可选的随 ChatGPT 启动功能使用当前用户的 Windows 启动项和后台监听程序，可在托盘菜单关闭。

## 来源与许可

非官方爱好者项目，与游戏开发者、OpenAI 或 Google 无隶属关系。TipsyWisp 代码采用 [MIT](LICENSE)。PetColor 中的桌宠改动基于 [pukeygoddess-pet](https://github.com/NagasakiS0y0/pukeygoddess-pet)，保留[上游 MIT 许可及素材声明](UPSTREAM-LICENSE.txt)。角色与动画素材属于《酒鬼女神的酒诡》相关权利人，未随本仓库分发。
