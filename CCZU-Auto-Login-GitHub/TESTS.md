# 验证记录

Windows 11 x64，Surface Laptop Studio。用户切换 Wi-Fi，测试全程没有注销、修改网络设置或向学校提交测试密码。

## CCZU 现场检查

- 系统报告可访问 Internet，普通 HTTP 探测没有返回登录跳转。在学校[使用手册](https://nic.cczu.edu.cn/2024/0901/c1296a369018/page.htm)第 3.1 节确认入口。校内访问 172.16.1.52 成功，学校页面脚本和终端配置可读取。
- 已验证 GET /drcom/chkstatus、端口 801 的 /eportal/portal/page/loadConfig、pc.js 账号表单与 a40.js 的 login_method=1 登录分支。Windows Live.cmd 在真实网络返回 Reachable、status=0、config=verified、sent=False。门户状态和实际连通性不一致，程序保留当前连接，未发登录请求。
- CCZU-STU 在先前的只读实测中返回 Online，出口为中国电信。没有为复测强制切换回该网络。
- 安装后核对程序文件、托盘进程、当前用户启动快捷方式和原学生网凭据文件的修改时间。CCZU 配置文件已由本机设置窗口创建，测试不读取其内容。

## 离线测试

- Test.cmd 共 49 项。覆盖 DPAPI 加密与替换、凭据隔离、旧版兼容、SSID 和 IP 校验、学生网三家运营商、渠道类型和歧义、CCZU 状态冲突、JSONP 回调校验、验证码、网络切换、校方自动上线、URL 编码、拒绝、提交后核验、重复提交保护、GBK 和退避。
- 新增连接提示测试，覆盖首次连接、手动检测、定时去重、快速重连、切网、认证被拒和外网不可达。另用独立 WinForms 测试窗口从 Shown 到 FormClosed 计时，CCZU 用时 3015 ms，CCZU-STU 用时 3025 ms。两次均完成资源释放。在 CCZU 实网使用独立测试实例（不加载真实凭据）验证托盘到弹窗的完整流程，显示“CCZU 已连接 · 外网可用，已跳过认证”，约 3028 ms 后关闭，消息循环继续运行。计时目标为 3000 ms，实际耗时受系统调度影响。
- 两个 Windows 设置页使用虚构凭据渲染检查，预览在 docs。
- 苹果脚本在 JavaScript 环境下使用模拟配置及响应，验证 iPhone 和 iPad 横竖屏参数、表单、网络隔离、IP 冲突和三家运营商。额外使用学校下发的 mobile、hipad、vipad 表单片段确认匹配。可用 Node.js 18+ 运行 node tests/apple.mjs 复现模拟测试。

## 未验证

真实离线时服务器能否接受登录、CCZU-STU 的实际 off 响应和运营商 ID、iOS/iPadOS 实机自动化、重启及唤醒。模拟结果不能替代真实登录结果。下次自然失效后可查看托盘状态，不建议为测试主动掉线。故障反馈请仅提供脱敏状态，勿附请求地址、账号、MAC、HAR 或密码。