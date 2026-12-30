# Inko Mix
**v0.8.0-beta.1 · Windows 11 · 中文 / [English](#english)**

用同一副耳机同时听手机和电脑的声音。Windows 通过蓝牙接收手机媒体，混合电脑应用的声音，再发送至默认音频输出。

Mix phone and PC audio in one headset. Adjust each side independently.

[下载 Windows 便携版 · Download for Windows](https://github.com/cj12357/InkoMix/releases/tag/v0.8.0-beta.1)

<p align="center">
  <img src="docs/images/windows-mixer.png" width="620" alt="左图手机 60%、电脑 0%，右图手机 0%、电脑 50%。Phone at 60% with PC at zero, then PC at 50% with phone at zero.">
  <br>
  <sub>早期测试版实机截图 · Windows screenshots from v0.6 and v0.7</sub>
</p>

<details>
<summary>查看调音、静音和暂停动图 · Watch the controls in action</summary>

<p align="center">
  <img src="docs/images/controls.gif" width="260" alt="调低手机音量，静音并恢复手机，再暂停并恢复电脑播放。Lower the phone volume, mute and unmute the phone, then pause and resume the PC player.">
  <br>
  <sub>v0.8 操作示意动画 · Simulated v0.8 controls</sub>
</p>

上下拖动调音量。点击设备图标后，出现 **▶** 表示已暂停，出现**斜线**表示仅静音，播放进度仍在继续。再次点击可尝试恢复。

Drag vertically to adjust volume. Click a device icon to pause. **▶** means playback has paused. A **slash** means the audio is muted while playback continues. Click again to resume or unmute.

</details>

## 快速使用
1. 在 Releases 下载便携版并完整解压。程序未签名。先调低系统音量。
2. 将手机与 Windows 配对，把耳机连接电脑并设为默认输出。
3. 运行 InkoMix.exe，点左上角蓝牙键，在手机上选择电脑作为媒体输出并开始播放。
4. 左侧调手机，右侧调电脑。点击设备图标尝试暂停，再点恢复。斜线表示只静音，播放进度继续。Esc 收至托盘，右键托盘图标可退出。

## 测试范围与已知限制
- 蓝牙适配器及驱动须支持接收媒体音频。双蓝牙传输可能增加延迟。输出设备掉线后可能短暂外放。
- 电脑滑块会统一调节活跃应用的音量，可能提高原本音量很低的应用。建议先调低主音量。正常退出会尝试恢复，强制结束可能保留改动。
- 手机控制通常只能静音。暂停与恢复、锁屏释放和解锁重连依赖设备与播放器，尚待更多实机反馈。电话和独占模式不在支持范围内。
- 设备标识和偏好保存在 %LOCALAPPDATA%\\InkoMix。反馈前请检查诊断记录和截图，遮盖设备名等个人信息。

## English
Listen to phone and PC audio through one headset. Pair your phone with Windows 11, connect your headset to the PC and make it the default output. Start at low volume. Unzip the portable release, launch InkoMix.exe, click Bluetooth, and select the PC as your phone’s audio output.

Left controls phone audio. Right sets active PC apps to a common volume, which can raise quiet apps. Click a device icon to request pause or resume. A slash means mute only, common on phones. Esc hides the panel. Right-click the tray icon to quit.

This unsigned beta needs compatible Bluetooth audio drivers. Latency, session detection, player controls and automatic reconnection vary. Speakers may briefly play after a headset disconnects. Quit normally to let the app attempt to restore audio levels. Calls and exclusive audio are unsupported. Review diagnostics and remove personal device names before sharing.

## Build / 构建
Windows with a .NET SDK, .NET Framework 4.8 targeting pack and NuGet access. Build from the repository root.

```powershell
dotnet build src/InkoMix.csproj -c Release
dotnet run --project tests/Tests.csproj
```

The console checks cover mixer logic, input gestures, language and animation calculations. They do not exercise physical Bluetooth hardware or the Windows UI.
