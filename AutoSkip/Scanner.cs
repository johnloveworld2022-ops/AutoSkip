using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;

namespace AutoSkip;

internal sealed class Scanner : IDisposable
{
    private readonly int _intervalMs;
    private readonly bool _dryRun;
    private readonly string _configPath;
    private readonly CancellationTokenSource _cts = new();
    private Thread? _thread;
    private volatile bool _paused;
    private Rules _rules;
    private FileSystemWatcher? _watcher;

    public bool Paused => _paused;
    public event Action<bool>? OnPauseChanged;

    public Scanner(string configPath, int intervalMs, bool dryRun)
    {
        _configPath = configPath;
        _intervalMs = Math.Clamp(intervalMs, 200, 10000);
        _dryRun = dryRun;
        _rules = Rules.Load(configPath);
        TryWatchConfig();
    }

    public void Start()
    {
        if (_thread != null) return;
        _thread = new Thread(Loop) { IsBackground = true, Name = "AutoSkip.Scanner" };
        _thread.Start();
    }

    public void TogglePause()
    {
        _paused = !_paused;
        Logger.Info(_paused ? "Paused" : "Resumed");
        OnPauseChanged?.Invoke(_paused);
    }

    public void Dispose()
    {
        try { _cts.Cancel(); } catch { }
        try { _thread?.Join(1000); } catch { }
        _watcher?.Dispose();
        _cts.Dispose();
    }

    private void Loop()
    {
        Logger.Info($"Scanner started. Interval={_intervalMs}ms, DryRun={_dryRun}");
        while (!_cts.IsCancellationRequested)
        {
            try
            {
                if (!_paused) Tick();
            }
            catch (Exception ex)
            {
                Logger.Error($"Tick error: {ex.Message}");
            }
            Thread.Sleep(_intervalMs);
        }
        Logger.Info("Scanner stopped.");
    }

    private void Tick()
    {
        var root = AutomationElement.RootElement;
        if (root is null) return;

        var condWindow = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window);
        var windows = root.FindAll(TreeScope.Children, condWindow);

        for (int i = 0; i < windows.Count; i++)
        {
            var win = windows[i];
            try
            {
                string name = SafeName(win);
                bool offscreen = SafeBool(win, AutomationElement.IsOffscreenProperty);
                if (offscreen) continue;

                int pid = SafeInt(win, AutomationElement.ProcessIdProperty);
                string proc = ProcessNameForPid(pid);

                if (_rules.ProcessWhitelist.Any() && !_rules.ProcessWhitelist.Contains(proc, StringComparer.OrdinalIgnoreCase))
                    continue;
                if (_rules.ProcessBlacklist.Contains(proc, StringComparer.OrdinalIgnoreCase))
                    continue;
                if (_rules.IgnoreWindowKeywords.Any(k => Contains(name, k)))
                    continue;

                if (_rules.CloseWindowIfTitleContains.Any(k => Contains(name, k)))
                {
                    Logger.Info($"[TITLE] {proc}:{pid} '{Trunc(name)}' -> CloseWindow");
                    if (!_dryRun) TryCloseWindow(win);
                    continue;
                }

                var clickableCond = new OrCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Hyperlink)
                );

                var elements = win.FindAll(TreeScope.Descendants, clickableCond);
                for (int j = 0; j < elements.Count; j++)
                {
                    var el = elements[j];
                    string elName = SafeName(el);
                    if (string.IsNullOrWhiteSpace(elName)) continue;

                    if (_rules.ButtonKeywords.Any(k => Contains(elName, k)))
                    {
                        Logger.Info($"[CLICK] {proc}:{pid} '{Trunc(name)}' -> '{Trunc(elName)}'");
                        if (!_dryRun)
                        {
                            if (TryInvoke(el)) continue;
                            if (TrySelect(el)) continue;
                            if (TryLegacyDoDefault(el)) continue;
                        }
                    }
                }

                if (_rules.PressEscIfTitleContains.Any(k => Contains(name, k)))
                {
                    Logger.Info($"[ESC] {proc}:{pid} '{Trunc(name)}'");
                    if (!_dryRun) SendEsc(win);
                }
            }
            catch { }
        }
    }

    private void TryWatchConfig()
    {
        try
        {
            var dir = Path.GetDirectoryName(_configPath);
            var file = Path.GetFileName(_configPath);
            if (string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(file)) return;
            _watcher = new FileSystemWatcher(dir, file)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size
            };
            _watcher.Changed += (_, __) =>
            {
                try
                {
                    Thread.Sleep(100);
                    var newer = Rules.Load(_configPath);
                    Interlocked.Exchange(ref _rules, newer);
                    Logger.Info("Rules reloaded.");
                }
                catch (Exception ex)
                {
                    Logger.Warn($"Rules reload failed: {ex.Message}");
                }
            };
            _watcher.EnableRaisingEvents = true;
        }
        catch { }
    }

    // ===== Helpers copied from Program (with minimal changes) =====
    static string ProcessNameForPid(int pid)
    {
        try
        {
            var p = System.Diagnostics.Process.GetProcessById(pid);
            return p.ProcessName;
        }
        catch { return "?"; }
    }

    static bool Contains(string hay, string needle)
    {
        if (string.IsNullOrEmpty(needle)) return false;
        return hay.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    static string SafeName(AutomationElement el)
    {
        try { return (string)el.GetCurrentPropertyValue(AutomationElement.NameProperty) ?? string.Empty; }
        catch { return string.Empty; }
    }

    static bool SafeBool(AutomationElement el, AutomationProperty prop)
    {
        try { return (bool)el.GetCurrentPropertyValue(prop); }
        catch { return false; }
    }

    static int SafeInt(AutomationElement el, AutomationProperty prop)
    {
        try { return (int)el.GetCurrentPropertyValue(prop); }
        catch { return 0; }
    }

    static string Trunc(string s, int n = 60)
    {
        if (s.Length <= n) return s;
        return s.Substring(0, n) + "…";
    }

    static bool TryInvoke(AutomationElement el)
    {
        try
        {
            if (el.TryGetCurrentPattern(InvokePattern.Pattern, out var p))
            {
                ((InvokePattern)p!).Invoke();
                return true;
            }
        }
        catch { }
        return false;
    }

    static bool TrySelect(AutomationElement el)
    {
        try
        {
            if (el.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var p))
            {
                ((SelectionItemPattern)p!).Select();
                return true;
            }
        }
        catch { }
        return false;
    }

    static bool TryLegacyDoDefault(AutomationElement el)
    {
        try
        {
            if (el.TryGetCurrentPattern(LegacyIAccessiblePattern.Pattern, out var p))
            {
                ((LegacyIAccessiblePattern)p!).DoDefaultAction();
                return true;
            }
        }
        catch { }
        return false;
    }

    static void TryCloseWindow(AutomationElement win)
    {
        try
        {
            if (win.TryGetCurrentPattern(WindowPattern.Pattern, out var p))
            {
                ((WindowPattern)p!).Close();
                return;
            }
        }
        catch { }
        try { SendAltF4(win); } catch { }
    }

    static void SendEsc(AutomationElement win)
    {
        try { win.SetFocus(); } catch { }
        SendKeys.SendWait("{ESC}");
    }

    static void SendAltF4(AutomationElement win)
    {
        try { win.SetFocus(); } catch { }
        SendKeys.SendWait("%{F4}");
    }
}

