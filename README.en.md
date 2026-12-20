# 🍊 OrangeDesk

**Check off tasks right on your Windows desktop.** Press **Win + D** to see what’s left. Once the last task’s eight-second undo window closes, the list disappears.

[Download OrangeDesk.exe](https://github.com/wdnmdwzn/OrangeDesk/releases/latest/download/OrangeDesk.exe) · [Optional wallpaper](https://github.com/wdnmdwzn/OrangeDesk/releases/latest/download/window.png) · [简体中文](README.md)

![Three tasks checked off on a sunlit wall until the wallpaper is clear](docs/demo.gif)

*The demo uses sample tasks and shortens the wait. OrangeDesk leaves your wallpaper file untouched.*

## Getting started

1. Run **OrangeDesk.exe**. No installation, account or internet connection is required. The app interface is in Simplified Chinese.
2. Type a task and press **Enter**. To set a reminder, click the clock before saving.
3. Close the window and press **Win + D**. Click a checkbox to finish a task. Click again within eight seconds to undo.
4. Click the orange in the system tray to reopen the list. Use **···** to change the list position, switch text colors or enable startup at sign-in.

Unfinished tasks carry over to the next day. Snooze reminders for ten minutes, catch up on missed reminders after waking or restarting, and restore finished items from **完成记录** (History).

<p>
  <img src="docs/example.png" width="340" alt="待办 · Tasks" align="top">
  <img src="docs/history.png" width="340" alt="完成记录 · History" align="top">
</p>

## Compatibility and privacy

Tested on Windows 11. The list appears on the primary display. Multi-monitor and mixed-DPI setups have not been verified on hardware.

Tasks and history are stored in plain text in `%LOCALAPPDATA%\OrangeDesk`. Desktop items and reminders may be visible during screen sharing. To quit and stop reminders, right-click the tray icon and select **退出并停止提醒**. Back up the data folder after quitting. The previous save is kept as `tasks.xml.bak`.

## Build and test

Run from the repository root on Windows with Windows PowerShell, the .NET Framework 4.x compiler and WPF. Tests use temporary data and write example screenshots and a test log in the working directory. Exit code 0 means success.

```powershell
powershell.exe -NoProfile -File .\src\build.ps1
$test = Start-Process .\OrangeDesk.exe -ArgumentList '--test' -WindowStyle Hidden -Wait -PassThru
$test.ExitCode
Get-Content .\test.log
```

## License

The code is licensed under [MIT](LICENSE). The illustrations and wallpaper are covered by [separate artwork terms](ASSETS.md).
