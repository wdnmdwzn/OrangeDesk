# 🍊 橘子清单 OrangeDesk

**把待办写在 Windows 壁纸上，做完就让它消失。**

按 **Win + D** 回到桌面，点方框划掉一件事。最后一项完成后，等 8 秒撤销时间过去，桌面就只剩下你原来的壁纸。

[下载 OrangeDesk.exe](https://github.com/wdnmdwzn/OrangeDesk/releases/latest/download/OrangeDesk.exe) · [配套壁纸「窗边午后」](https://github.com/wdnmdwzn/OrangeDesk/releases/latest/download/window.png) · [使用说明](docs/guide.zh-CN.md) · [English](README.en.md)

![在窗边午后的墙面上依次勾掉三条待办，清单随之消失](docs/demo.gif)

*演示用示例任务生成，缩短了等待时间。壁纸可选，程序不会替换或改写你的壁纸。*

## 开始使用

1. 下载并双击运行 **OrangeDesk.exe**。无需安装或登录。想用配套壁纸，可以下载后右键设为桌面背景。
2. 写下一件事，按 **Enter** 保存。需要提醒时，先点时钟选好时间。
3. 关掉管理窗口，按 **Win + D** 回到桌面。点方框完成，误点后 8 秒内再点一次即可撤销。
4. 单击托盘里的橘子图标重新打开清单。右上角 **···** 可以调整位置、切换文字颜色或开启登录自启。

## 提醒与回顾

今天没做完的事明天还在。提醒响起时，可以直接完成，或推迟 10 分钟。关机、休眠或退出期间错过的提醒会在下次启动或唤醒后补上。完成记录按天归档，点「恢复」就能把任务放回桌面。

<p>
  <img src="docs/example.png" width="340" alt="待办 · Tasks" align="top">
  <img src="docs/history.png" width="340" alt="完成记录 · History" align="top">
</p>

## 系统与数据

- 在 Windows 11 上测试，清单显示在主屏。多显示器和混合缩放尚未实机验证。界面为简体中文。
- 任务与历史以明文保存在 `%LOCALAPPDATA%\OrangeDesk`，无需联网。分享屏幕时请留意桌面内容和弹窗。
- 关闭窗口会保留提醒。要完全退出，右键托盘图标，选择「退出并停止提醒」。备份和恢复步骤见[使用说明](docs/guide.zh-CN.md)。

## 从源码构建

使用 Windows PowerShell 和系统自带的 .NET Framework 4.x 编译器及 WPF。在仓库根目录运行以下命令，生成的 EXE 在根目录。自测使用临时数据，在当前目录写入示例截图和 `test.log`，退出码为 0 表示通过。

```powershell
powershell.exe -NoProfile -File .\src\build.ps1
$test = Start-Process .\OrangeDesk.exe -ArgumentList '--test' -WindowStyle Hidden -Wait -PassThru
$test.ExitCode
Get-Content .\test.log
```

## 许可

代码采用 [MIT 许可证](LICENSE)。插画、壁纸及其在演示图中的图像内容单独保留权利，详见[素材说明](ASSETS.md)。
