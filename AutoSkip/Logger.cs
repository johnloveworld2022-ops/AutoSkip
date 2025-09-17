using System;
using System.IO;
using System.Text;

namespace AutoSkip;

internal static class Logger
{
    private static readonly object _lock = new();
    private static StreamWriter? _writer;
    private static bool _initialized;
    public static bool Verbose { get; set; } = false;

    public static void Init(string? logDir = null)
    {
        if (_initialized) return;
        try
        {
            logDir ??= Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AutoSkip", "logs");
            Directory.CreateDirectory(logDir);
            var file = Path.Combine(logDir, $"autoskip-{DateTime.Now:yyyyMMdd}.log");
            _writer = new StreamWriter(new FileStream(file, FileMode.Append, FileAccess.Write, FileShare.Read))
            {
                AutoFlush = true,
                NewLine = "\n"
            };
            _initialized = true;
        }
        catch { /* ignore file logging errors */ }
    }

    public static void Info(string msg) => Write("INFO", msg);
    public static void Warn(string msg) => Write("WARN", msg);
    public static void Error(string msg) => Write("ERROR", msg);
    public static void Debug(string msg)
    {
        if (Verbose) Write("DEBUG", msg);
    }

    private static void Write(string level, string msg)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {msg}";
        try
        {
            Console.WriteLine(line);
        }
        catch { }

        if (_writer == null) return;
        lock (_lock)
        {
            try { _writer.WriteLine(line); }
            catch { }
        }
    }
}

