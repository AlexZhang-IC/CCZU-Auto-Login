# CCZU Auto Login

## 三端快速开始

**Windows 11 x64：** 下载并完整解压项目。新设备双击 `Install.cmd`；已安装可用 `Setup.cmd`。在托盘图标的设置中选择校园网和运营商，填写本人账号信息并保存启用，再检查连接状态。详细安装与卸载见下方“首次使用”。

**iPhone / iPad：** 方案使用 Scriptable 与系统快捷指令，不是原生 App。先在 App Store 安装 Scriptable，导入 `apple/CCZU.js`，在设备上配置账号，再按 [iPhone 和 iPad 接入指南](apple/README.md) 创建并试运行快捷指令，最后按需设置 Wi-Fi 自动化。脚本不常驻后台，自动化行为取决于系统版本。

**Android 9+：** 安装已签名的 `android/bin/CCZU-Android.apk`（如包内没有 APK，需先按下方构建说明自行构建）。连接 CCZU-STU 或 CCZU，打开应用并允许读取 Wi-Fi 名称（系统可能要求位置权限）；选择网络和运营商，填写账号、密码，了解 HTTP 明文传输风险后勾选并加密保存，再点击“立即检测并认证”。应用只在打开时检查，不常驻后台；请在校园网络上实测。

**Android 源码构建（Windows）：** 准备 JDK 和 Android SDK Platform 36、Build Tools 36.0.0，设置 `JAVA_HOME` 和 `ANDROID_HOME`。在项目根目录的 PowerShell 中首次运行 `.\android\Build.ps1 -NewKey`，后续运行 `.\android\Build.ps1`。输出为 `android/bin/CCZU-Android.apk`，脚本会验证签名。发布密钥保存在 `%LOCALAPPDATA%\CCZUAutoLogin-Publisher`，口令由当前 Windows 用户的 DPAPI 加密；安全保管密钥与口令，不要提交仓库。后续更新必须使用同一密钥，迁移前需在原用户环境中安全备份可恢复的密钥和口令。

常州大学校园网自动认证。CCZU-STU 可选择中国移动、中国电信或中国联通。Windows 11 x64 用户级托盘应用，使用系统自带 .NET Framework、WLAN API 和 DPAPI。无需安装 .NET SDK、Python 或浏览器扩展。仅供本人授权账号使用，遵守学校网络和设备数量限制。

| 网络 | 运营商 | 当前支持 |
| --- | --- | --- |
| CCZU-STU | 移动、电信、联通 | 自动认证。三家登录均已模拟，在线查询实测为电信 |
| CCZU | 无 | 独立的统一身份认证。已在实网验证页面、状态接口和配置，提交使用模拟测试 |

![学生网设置](docs/student.png) ![独立门户](docs/campus.png)

## 连接状态

成功联网后，右下角显示当前校园网和联网结果，3 秒后自动关闭，不会抢走当前应用的键盘焦点。底部绿色进度条显示剩余时间，托盘图标仍可查看状态。首次检测到已连接、重新联网、切换校园网、保存当前网络配置及手动检测成功时均会显示。正常后台复查不重复弹出。

![联网状态提示，示例数据](docs/status.png)

## CCZU 独立认证

学校[校园网络使用手册](https://nic.cczu.edu.cn/2024/0901/c1296a369018/page.htm)第 3.1 节列出的认证入口为 [172.16.1.52](http://172.16.1.52/)，账号密码与一网通办相同。手册说明首次登录成功后 48 小时内支持无感连接。两张网分别配置，CCZU 不需要运营商。

**传输风险** 门户采用 HTTP GET，账号密码会以可还原的形式出现在请求地址中。网络设备和服务器可能记录这些信息。只有信任当前校园网且接受这一风险时才启用。若不接受，保留 CCZU 未配置状态。程序不会把 CCZU-STU 的密码用于 CCZU。

## 首次使用

1. 如果已经安装，直接双击 **Setup.cmd**，等待最多约 5 秒。新电脑请先完整解压源码，双击 **Install.cmd**。安装脚本从源码编译，复制到 `%LOCALAPPDATA%\CCZUAutoLogin`，创建当前用户的启动文件夹快捷方式并运行。下次登录 Windows 后启动，登录系统前不运行。重复安装会更新本程序并保留已保存凭据。已有配置时直接运行托盘程序，不会再次打开设置页。旧版请先运行新版 Install.cmd。
2. 双击托盘图标，或右键选择“网络、运营商和账号”。选择对应的网络，分别保存。设置窗口关闭后，托盘程序继续检测。
   - **CCZU** 使用一网通办账号密码，按网页限制各最多 30 个字符。了解 HTTP 风险后勾选确认，点“保存 CCZU 配置”。已能上网时保存不会强制重新认证。
   - **CCZU-STU** 选择运营商，填写学校网页使用的账号密码，点“保存并启用”。只切换运营商时，两栏均留空即可复用学生网凭据。已在线时新选择在下次正常认证时生效。
3. 点击托盘第一行查看状态，或“立即检测并认证”重新检查。已在线时不会重复提交。退出仅结束当前进程，双击安装目录的 EXE 可恢复。重新运行已启动的 EXE 会唤起设置。
4. 双击 **Uninstall.cmd** 停止本应用并删除启动快捷方式、已安装程序和本机加密凭据，保留源码。不注销校园网。如只需要忘记密码，进入设置，选择目标网络并点“清除此网络配置”。

安装、测试与卸载脚本通过当前进程的 PowerShell 参数运行，不永久更改执行策略。也可在项目根目录用 Windows PowerShell 运行 `./manage.ps1 build`，以及 install、setup、test、live、uninstall 子命令。启动器成功时可能一闪而过，在终端运行可看输出。

## 安全边界

- 账号和密码一起用 Windows DPAPI CurrentUser 加密为安装目录下的 account.dpapi（CCZU-STU）或 campus-v3.dpapi（CCZU）。旧版双字段配置仅在 CCZU-STU 下按中国电信读取。旧版 campus.dpapi 不参与认证，卸载时连同其他配置移除。程序无请求日志，不输出门户原文，无浏览器密码提取。当前用户下的其他恶意程序仍可能读取凭据，登录时内存中会出现明文。
- **学校页面使用 HTTP，发送的账号密码没有传输加密。** SSID 和 IP 比对不能证明热点或服务器真实身份。只在信任的校园环境启用。禁止重定向，Windows 不使用系统 HTTP 代理，门户地址固定。没有通过外网探测发送账号或 IP 参数。不要把真实凭据、抓包、HAR、门户截图或本地安装目录提交到仓库。
- 不修改网络配置、不调用注销接口、不踢其他设备、不处理绕过验证码或强制确认。若门户要求额外操作，请自行前往学校页面。

## CCZU 实际协议依据

以 `http://172.16.1.52/` 提供的 a41.js、a40.js、各终端表单和实时配置为依据。只解析文本和指定回调的 JSON，客户端不执行下载的脚本。只按固定的学校主机、端口和路径发起请求，不采用动态跳转地址。

| 用途 | 方法和路径 | 校验 |
| --- | --- | --- |
| 状态 | GET `http://172.16.1.52/drcom/chkstatus` | 校验 JSONP 回调和终端 IP。result 为 1 时不登录，0 时还需验证外网 |
| 配置 | GET `http://172.16.1.52:801/eportal/portal/page/loadConfig` | 从入口读取本机 IPv4、VLAN 和门户提供的终端信息。按网页要求用 Base64 编码 IP 查询配置，核对 login_method 为 1，账号前后缀与 MD5 处理均未启用 |
| 登录 | GET `http://172.16.1.52:801/eportal/portal/login` | 与当前网页保持一致，使用 user_account、user_password、wlan_user_ip、wlan_user_mac、terminal_type、login_method、版本和回调等字段。URL 编码不提供保密性，当前网页版本 4.2.1 |
| 复查 | 状态接口及 HTTPS | 登录返回 result 为 1 或 ok 才进入复查，只有在线状态和外网都通过才报告完整成功 |

网页中还包含旧版接口配置。已经根据实际生效的配置和函数分支选择认证方法，未尝试多个登录接口。发现门户、IP、验证码或表单异常时停止自动提交。

实测 CCZU 存在 **状态返回 0 但正常上网** 的情况。程序检查 HTTPS 页面，通畅则跳过认证。两次都确认离线且外网不可用、页面配置匹配时，才加载本网络凭据并提交。Windows 的 Live.cmd 使用只读模式，即使状态为 0 也不会读取本机密码或尝试登录。

## CCZU-STU 实际协议依据

Edge 地址为 `http://172.22.201.11/?LanmanUserURL=$USERURL#/login`。读取同源的 app.935e679b.js 和 chunk-3c60a3a0.b1507a39.js，核对了 getAuthStatus、handlerRefresh、handleLogin、handleModalOk 和运营商按钮处理。未读取 Edge 保留的原始请求体。以下路径相对于 `http://172.22.201.11`。

|步骤|接口|内容和判断|
|---|---|---|
|设备地址|GET /api/v1/ip|数值 code 为 200，data 为 IPv4 字符串，必须等于当前无线网卡地址|
|状态|POST /api/v1/pre_login|JSON 含 getuseronlinestate = on_or_off、user_ipadress = 当前 IP。注意原拼写。code 为 200 且 data.useronlinestate 为 on 表示在线，data.outport 实测为中国电信|
|首次认证|POST /api/v1/login|username、password、ifautologin 为字符串 0、channel 为 _GET、pagesign 为 firstauth、usripadd 为当前 IP|
|运营商选择|POST /api/v1/login|保留其他字段，channel 为首次响应 data.channels 中与选择匹配的唯一选项（中国电信/电信、中国移动/移动、中国联通/联通）的原始 id，pagesign 为 secondauth。拒绝 0 及不明确的选项|
|复查|同一状态接口及 HTTPS 探测|重新确认 on，再验证 Apple 成功页的 TLS、状态码与固定正文，Windows 同时识别出口|

网页直接展开 formData，未见密码哈希、挑战值、动态签名或令牌字段。这里只选普通密码流程，ifautologin 为 0 表示不勾选门户自动登录。POST 模拟网页声明 application/json;charset=gbk，JSON 使用浏览器字符串的 UTF-8 字节，响应支持 GBK 和 UTF-8。状态查询无需 Edge Cookie，Windows 每轮使用独立的内存 Cookie 容器。是否需要额外登录会话尚未通过真实离线验证。首次 code=200 且无渠道时，网页直接显示成功，程序只复查，无法强制改变服务器分配的出口。非 200 业务码视为拒绝，不打开响应里的 URL。当前实测仅有 on，离线值 off 根据 on_or_off 推定，其他值一律停止提交。

## 检测与排错

网络地址变化后约 5 秒内检查。非目标 Wi-Fi 每分钟只检查本地状态。正常在线每 5 分钟检查，CCZU-STU 检查 Apple 成功页，CCZU 检查百度 HTTPS 首页，失败时尝试 example.com。只检查状态和网页内容，外网探测不包含任何登录参数。离线且外网仍可达时不提交。失败检查从 30 秒倍增到 32 分钟，登录请求另有限速。明确拒绝或运营商选项不唯一即暂停，未确认成功连续提交最多 3 轮。手动检查或重新保存可解除暂停，重启会重置内存计数。

|托盘状态|建议|
|---|---|
|外网可用，已跳过认证|CCZU 门户显示离线，但外网可用。无需为此手动重登。|
|认证页面有变化|请查看学校登录页，排查新验证码、版本变化或额外确认。|
|无法读取 Wi-Fi|检查 Windows 定位及桌面应用权限，程序不会代为修改|
|已认证，外网探测失败|可能是探测站点或 DNS 不可用，先检查实际网页，不会因探测失败反复登录|
|IP 或状态异常|等待 DHCP 完成。多网卡、VPN 或门户格式变化可能导致比对失败|
|认证被拒、运营商不明确|在学校页面检查账号状态、可选运营商及使用限制。不要反复点击重试|
|未配置|运行 Setup.cmd。若托盘刚好在检查，设置窗口会在检查结束后出现|

## 项目结构和发布

- src/Portal.cs 包含 WLAN 识别、学生网协议、状态判断和网络探测。src/Campus.cs 为 CCZU 独立协议。src/Tray.cs 包含凭据、托盘和调度。src/Settings.cs 提供设置窗口和应用图标，src/ConnectionNotice.cs 管理连接状态提示。
- manage.ps1 和根目录 CMD 文件负责编译、安装和测试。Test.cmd 离线运行，Live.cmd 只读检查当前网络。
- tests/Check.cs 和 tests/apple.mjs 为模拟测试。[测试报告](TESTS.md) 说明实测范围。
- [苹果设备配置](apple/README.md) 与 [Scriptable 脚本](apple/CCZU.js) 配套使用。
- .gitignore 排除了二进制、临时文件、抓包和凭据。发布时以此目录为根，git init 后显式添加 .gitignore、*.cmd、manage.ps1、*.md、src、tests、docs 和 apple，先用 git diff --cached 检查再提交。
