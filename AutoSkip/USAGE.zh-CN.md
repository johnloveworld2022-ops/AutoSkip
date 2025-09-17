AutoSkip 使用说明（Windows）

简介
- AutoSkip 是一款 Windows 上的“自动跳过/关闭弹窗”小工具，类似安卓的“李跳跳”。
- 它会定期扫描屏幕上的窗口，查找常见的“跳过 / 关闭 / 稍后 / 拒绝 / 取消 / No thanks / Skip / Close …”等按钮，并尝试自动点击。
- 对某些标题包含“广告 / 更新 / 升级 / 订阅 / 公告”的窗口，会尝试直接关闭或发送 ESC 键来关闭遮罩层。

快速开始
1) 双击运行 `AutoSkip.exe`（控制台模式），或使用 `Start_AutoSkip_托盘模式.bat`（推荐）在托盘运行。
2) 初次建议运行 `Start_AutoSkip_观察模式.bat`（仅观察，不点击），看日志确认不会误点重要窗口。
3) 右下角托盘图标中可以“暂停/继续”、“打开规则文件”、“打开日志目录”、“退出”。

常用启动方式
- 托盘模式（推荐）：`AutoSkip.exe --tray --verbose`
- 控制台正常运行：`AutoSkip.exe --verbose`
- 观察模式（仅日志）：`AutoSkip.exe --dry-run --verbose`
- 调整扫描间隔（毫秒）：`AutoSkip.exe --interval=800`
- 指定规则文件：`AutoSkip.exe --config=rules.json`

规则配置（rules.json）
- ButtonKeywords：按钮或链接名命中任一即点击。可加入你的软件常见用语（例如“以后再说”“不再提示”）。
- CloseWindowIfTitleContains：窗口标题命中就尝试关闭（WindowPattern.Close / Alt+F4）。
- PressEscIfTitleContains：标题命中就发送 ESC（用于弹层）。
- ProcessWhitelist：若非空，仅对列出的进程生效（例如 ["WeChat","chrome"]）。
- ProcessBlacklist：不处理的进程列表。
- IgnoreWindowKeywords：标题包含这些词的窗口直接忽略（避免误点“保存/打印”等对话框）。

日志
- 日志默认写入：`%LocalAppData%\AutoSkip\logs\autoskip-YYYYMMDD.log`
- 托盘菜单可一键打开日志目录。

权限与建议
- 若要操控提权或系统窗口，建议“以管理员身份运行”。
- 初次请使用 `--dry-run` 观察日志，确认不会误点重要窗口。
- 建议以“拒绝/关闭/跳过/稍后”为主，避免“同意/下一步/允许”等风险操作。

开机自启（手动）
1) 在资源管理器地址栏输入 `shell:startup` 回车打开“启动”文件夹。
2) 将 `Start_AutoSkip_托盘模式.bat` 的快捷方式拖入该文件夹（或将 `AutoSkip.exe --tray` 的快捷方式放入）。

已知限制
- 某些应用使用自绘界面或游戏内渲染（无可访问控件），无法直接点击；可尝试 ESC/Alt+F4，但不保证生效。
- UWP 或高权限系统对话框可能需要以管理员身份运行。

常见问题
Q: 误点怎么办？
A: 先用 `--dry-run` 观察。必要时加入 ProcessWhitelist 仅对特定进程生效，或在 IgnoreWindowKeywords 里添加关键词避开。

Q: 托盘图标不见了？
A: 请确认进程仍在运行；或在“任务栏设置 -> 其他系统托盘图标”中开启显示。

Q: 我想只处理某些软件。
A: 在 rules.json 的 ProcessWhitelist 里填入进程名（不要带 “.exe”），例如 ["WeChat","chrome"].

