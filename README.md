# CCZU Auto Login · 常州大学校园网自动认证

连接 **CCZU** 或 **CCZU-STU** 后，用自己的校园网账号检查联网状态，认证过期时按学校流程登录。两张网分别保存配置，已联网时跳过登录。非官方项目。

## 下载公开测试版

| 设备 | 下载 | 使用方式 |
| --- | --- | --- |
| Windows 11 x64 | **[下载安装程序 EXE](https://github.com/AlexZhang-IC/CCZU-Auto-Login/releases/download/v0.1.0-beta.1/CCZU-Setup.exe)** | 托盘运行，可随 Windows 登录启动，断线后退避重试 |
| Android 9 及以上 | **[下载已签名 APK](https://github.com/AlexZhang-IC/CCZU-Auto-Login/releases/download/v0.1.0-beta.1/CCZU-Android.apk)** | 打开应用后检测，**待实机验证** |
| iPhone / iPad | **[下载 CCZU.js](https://github.com/AlexZhang-IC/CCZU-Auto-Login/releases/download/v0.1.0-beta.1/CCZU.js)** · [配置教程](CCZU-Auto-Login-GitHub/apple/README.md) | Scriptable 配合系统快捷指令，**待实机验证** |

[查看 v0.1.0-beta.1 发布说明](https://github.com/AlexZhang-IC/CCZU-Auto-Login/releases/tag/v0.1.0-beta.1) · [下载 SHA-256 校验值](https://github.com/AlexZhang-IC/CCZU-Auto-Login/releases/download/v0.1.0-beta.1/SHA256SUMS.txt) · [测试记录](CCZU-Auto-Login-GitHub/TESTS.md)

> [!WARNING]
> 两个学校门户都使用 HTTP，账号密码在传输中可能被读取。CCZU 还会把凭据放入请求地址，网络设备或服务器可能记录。请只在可信校园网使用，确认接受风险后再保存。Windows 安装包未做代码签名，系统可能提示未知发布者。请核对下载来源和校验值。

## 第一次使用

| 当前 Wi-Fi | 填写内容 |
| --- | --- |
| **CCZU-STU** | 选择中国移动、中国电信或中国联通，填写学生网账号和密码。以后沿用所选运营商。 |
| **CCZU** | 填写一网通办账号和密码，无需选择运营商。 |

### Windows

1. 双击 `CCZU-Setup.exe`，按需勾选「登录 Windows 时自动运行」，点击「安装并打开」。只为当前用户安装，无需另装运行库。
2. 选择正在使用的校园网，填写并保存配置。双击系统托盘图标可再次打开设置。
3. 右击托盘图标，选择「立即检测并认证」查看结果。连接成功后，状态提示会在 **3 秒**后自动关闭。正常后台复查不会反复弹窗。

<p align="center">
  <img src="./CCZU-Auto-Login-GitHub/docs/student.png" width="48%" alt="CCZU-STU 设置，可选移动、电信或联通">
  <img src="./CCZU-Auto-Login-GitHub/docs/campus.png" width="48%" alt="CCZU 独立认证设置">
</p>
<p align="center">
  <img src="./CCZU-Auto-Login-GitHub/docs/status.png" width="358" alt="校园网已连接，三秒后关闭">
</p>

**更新或卸载**　先右击托盘图标选择「退出」，再运行安装程序。更新会保留配置，卸载时可选择是否清除本机凭据。退出和卸载均不会注销校园网。

### Android · 待实机验证

安装 APK 并连上校园网，打开应用。按系统提示授予读取 Wi-Fi 名称所需的位置权限。选择网络，填写信息，确认风险后点「加密保存」，再点「立即检测并认证」。以后打开应用即可检查，应用不常驻后台。移除前可点「清除此配置」，再从系统设置卸载。

### iPhone 和 iPad · 待实机验证

先安装 [Scriptable](https://apps.apple.com/app/scriptable/id1405459188)，将 `CCZU.js` 导入并命名为 `CCZU`，在 Scriptable 内运行一次完成配置。按[分步教程](CCZU-Auto-Login-GitHub/apple/README.md)创建快捷指令，手动验证后再设置加入校园 Wi-Fi 时运行。自动化由系统触发，已连网期间认证过期可手动运行。移除时先删除自动化，再在脚本中清除配置并删除脚本。

## 隐私与故障排查

- Windows 使用当前用户的 DPAPI，Android 使用 Android Keystore 保护本地凭据，苹果设备使用 Scriptable Keychain。请勿把密码写入脚本、快捷指令或仓库。
- 不认识的 Wi-Fi 会跳过认证。请遵守学校账号及设备限制，遇到验证码、用户协议或设备上限提示时，按学校页面的指引处理。
- 反馈问题请提供系统版本、网络名、运营商和脱敏后的状态文字。**不要上传账号、密码、完整请求地址、HAR 或密钥文件。**

## 源码与测试

[认证流程、重试策略和脚本安装](CCZU-Auto-Login-GitHub/README.md) · [Windows 源码](CCZU-Auto-Login-GitHub/src) · [Android 源码](CCZU-Auto-Login-GitHub/android) · [苹果脚本](CCZU-Auto-Login-GitHub/apple/CCZU.js)

- Windows 在仓库根目录用 Windows PowerShell 运行 `.\Build-Windows.ps1`，生成 `dist\CCZU-Setup.exe`。安装器源文件为 [WindowsSetup.cs](WindowsSetup.cs)。本版通过 49 项离线检查，另在隔离目录验证了安装、更新、自启动快捷方式、卸载及凭据保留和清除。
- Android 按[构建说明](CCZU-Auto-Login-GitHub/README.md)在 `CCZU-Auto-Login-GitHub` 目录内运行 `android\Build.ps1`。本版已验证 APK 签名，并通过 [18 项离线检查](AndroidChecks.java)。可用 JDK 17 将该文件与 `android/src/Portal.java` 一起编译，类路径加入 `org.json:json:20250517`，运行 `app.cczuautologin.mobile.AndroidChecks`。
- 在 `CCZU-Auto-Login-GitHub` 目录运行 `Test.cmd` 复测 Windows，运行 `node tests/apple.mjs` 复测苹果脚本。脚本模拟测试已通过。
- Windows 实网检查覆盖了在线状态查询和连接提示。为保留已有连接，未强制下线复测真实密码提交。手机端的权限、真实登录和自动化触发仍需在校园网实机验证。
