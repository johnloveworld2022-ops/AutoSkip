AutoSkip (Windows) — 类“李跳跳”的弹窗清理器

功能
- 周期性扫描最顶层窗口，匹配常见“跳过/关闭/稍后/拒绝”等按钮并自动点击。
- 根据窗口标题关键字尝试关闭窗口或发送 ESC（可通过 `rules.json` 自定义）。
- 支持按进程名白名单/黑名单限制生效范围，避免误操作。

快速开始（Windows 10/11）
1) 安装 .NET 6 SDK：https://dotnet.microsoft.com/zh-cn/download/dotnet/6.0
2) 在 Windows 机器上打开终端到 `win-autoskip/AutoSkip/` 目录。
3) 运行：
   - 托盘模式：`dotnet run -- --tray`（推荐，右下角托盘图标可暂停/退出）
   - 调试运行：`dotnet run -- --dry-run`（仅日志不点击）
   - 正常运行：`dotnet run`
   - 修改扫描周期：`dotnet run -- --interval=800`
   - 指定规则文件：`dotnet run -- --config=rules.json`
   - 更详细日志：`dotnet run -- --verbose`

打包发布（单文件可执行）
- 64 位：`dotnet publish -r win-x64 -c Release /p:PublishSingleFile=true /p:PublishTrimmed=false`
- 生成的 exe 在 `bin/Release/net6.0-windows/win-x64/publish/AutoSkip.exe`。

权限说明
- 与提权窗口交互时，建议“以管理员身份运行”，否则无法控制更高权限的窗口。

自定义规则（rules.json）
- `ButtonKeywords`：按钮或链接名称关键字（包含任一即点击）。
- `CloseWindowIfTitleContains`：窗口标题命中则尝试关闭窗口（WindowPattern.Close 或 Alt+F4）。
- `PressEscIfTitleContains`：标题命中则发送 ESC（用于订阅/广告弹层）。
- `ProcessWhitelist`：非空则仅对名单内进程生效（如 `["chrome","WeChat"]`）。
- `ProcessBlacklist`：黑名单进程不处理。
- `IgnoreWindowKeywords`：标题包含这些词的窗口直接跳过。

安全建议
- 初次运行建议加 `--dry-run` 观察日志，确认不会误点重要对话框。
- 建议主要使用“拒绝/关闭/跳过/稍后”之类的安全动作，避免“同意/下一步/允许”。

已知限制
- 个别应用使用自绘 UI 或游戏内嵌渲染，可能拿不到可点击控件，仅能尝试 ESC/Alt+F4。
- UWP/系统对话框部分需要管理员权限才能控制。
