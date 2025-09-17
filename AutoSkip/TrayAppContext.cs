using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AutoSkip;

internal sealed class TrayAppContext : ApplicationContext
{
    private readonly NotifyIcon _tray;
    private readonly Scanner _scanner;
    private readonly ToolStripMenuItem _toggleItem;
    private readonly string _rulesPath;

    public TrayAppContext(Scanner scanner, string rulesPath)
    {
        _scanner = scanner;
        _rulesPath = rulesPath;
        _scanner.OnPauseChanged += paused => UpdateToggleText(paused);

        _toggleItem = new ToolStripMenuItem("暂停") { Checked = false };
        _toggleItem.Click += (_, __) => _scanner.TogglePause();

        var openRules = new ToolStripMenuItem("打开规则文件");
        openRules.Click += (_, __) => TryOpen(_rulesPath);

        var openLogs = new ToolStripMenuItem("打开日志目录");
        openLogs.Click += (_, __) =>
        {
            string logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AutoSkip", "logs");
            TryOpen(logDir);
        };

        var exit = new ToolStripMenuItem("退出");
        exit.Click += (_, __) => ExitThread();

        _tray = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Visible = true,
            Text = "AutoSkip",
            ContextMenuStrip = new ContextMenuStrip
            {
                Items = { new ToolStripMenuItem("AutoSkip 正在运行") { Enabled = false }, new ToolStripSeparator(), _toggleItem, openRules, openLogs, new ToolStripSeparator(), exit }
            }
        };

        _scanner.Start();
    }

    protected override void ExitThreadCore()
    {
        try { _tray.Visible = false; _tray.Dispose(); } catch { }
        try { _scanner.Dispose(); } catch { }
        base.ExitThreadCore();
    }

    private void UpdateToggleText(bool paused)
    {
        try
        {
            _toggleItem.Text = paused ? "继续" : "暂停";
            _toggleItem.Checked = paused;
            _tray.Text = paused ? "AutoSkip（已暂停）" : "AutoSkip";
        }
        catch { }
    }

    private static void TryOpen(string path)
    {
        try
        {
            if (Directory.Exists(path) || File.Exists(path))
                Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
        }
        catch { }
    }
}

