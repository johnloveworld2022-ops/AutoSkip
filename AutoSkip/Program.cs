using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Windows.Forms;

namespace AutoSkip;

internal class Program
{
    static int Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        var configPath = args.FirstOrDefault(a => a.StartsWith("--config="))?.Split('=')[1]
                        ?? Path.Combine(AppContext.BaseDirectory, "rules.json");
        var dryRun = args.Contains("--dry-run");
        var intervalMs = ParseInterval(args.FirstOrDefault(a => a.StartsWith("--interval="))?.Split('=')[1]) ?? 900;
        var tray = args.Contains("--tray");
        var verbose = args.Contains("--verbose") || args.Contains("-v");

        Logger.Verbose = verbose;
        Logger.Init();

        if (tray)
        {
            // 托盘模式
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                var scanner = new Scanner(configPath, intervalMs, dryRun);
                using var ctx = new TrayAppContext(scanner, configPath);
                Application.Run(ctx);
            }
            catch (Exception ex)
            {
                Logger.Error($"Fatal: {ex}");
                return 1;
            }
            return 0;
        }
        else
        {
            // 控制台模式
            Logger.Info($"AutoSkip running. Interval={intervalMs}ms, DryRun={dryRun}, Rules={configPath}");
            Logger.Info("Press Ctrl+C to stop.");
            using var scanner = new Scanner(configPath, intervalMs, dryRun);
            Console.CancelKeyPress += (s, e) => { e.Cancel = true; scanner.TogglePause(); scanner.Dispose(); };
            scanner.Start();
            try
            {
                // 简单阻塞直到用户 Ctrl+C 或关闭窗口
                while (true) Thread.Sleep(1000);
            }
            catch (ThreadInterruptedException) { }
            catch (Exception ex)
            {
                Logger.Error($"Fatal: {ex}");
                return 1;
            }
        }
    }

    static int? ParseInterval(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        if (int.TryParse(s, out var v) && v >= 200 && v <= 10000) return v;
        return null;
    }

    // Program no longer contains scanning logic; see Scanner.
}

internal class Rules
{
    public List<string> ProcessWhitelist { get; set; } = new();
    public List<string> ProcessBlacklist { get; set; } = new();
    public List<string> IgnoreWindowKeywords { get; set; } = new();
    public List<string> CloseWindowIfTitleContains { get; set; } = new();
    public List<string> ButtonKeywords { get; set; } = new();
    public List<string> PressEscIfTitleContains { get; set; } = new();

    public static Rules Load(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);
                var rules = JsonSerializer.Deserialize<Rules>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
                if (rules != null) return rules.WithDefaults();
            }
        }
        catch { }
        return Defaults();
    }

    public Rules WithDefaults()
    {
        if (ButtonKeywords.Count == 0) ButtonKeywords = Defaults().ButtonKeywords;
        if (PressEscIfTitleContains.Count == 0) PressEscIfTitleContains = Defaults().PressEscIfTitleContains;
        if (CloseWindowIfTitleContains.Count == 0) CloseWindowIfTitleContains = Defaults().CloseWindowIfTitleContains;
        return this;
    }

    public static Rules Defaults()
    {
        return new Rules
        {
            ButtonKeywords = new List<string>
            {
                "跳过","关闭","我知道了","知道了","以后再说","稍后","下次再说","拒绝",
                "不同意","取消","No thanks","No Thank You","Not now","Skip","Close",
                "Decline","Dismiss","Remind me later"
            },
            CloseWindowIfTitleContains = new List<string> { "广告", "更新", "升级", "订阅", "公告" },
            PressEscIfTitleContains = new List<string> { "广告", "弹窗", "提示", "订阅" },
            IgnoreWindowKeywords = new List<string> { "保存", "另存为", "打印" },
            ProcessWhitelist = new List<string>(),
            ProcessBlacklist = new List<string>()
        };
    }
}
