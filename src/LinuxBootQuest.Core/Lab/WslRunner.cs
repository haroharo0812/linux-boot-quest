using System.Diagnostics;
using System.Text;

namespace LinuxBootQuest.Core.Lab;

/// <summary>wsl.exe で 1 回スクリプトを流した結果。</summary>
public sealed record RunResult(int ExitCode, string Output, string Error, double Seconds, bool TimedOut);

/// <summary>
/// WSL のディストリビューションを列挙し、スクリプトを標準入力で渡して実行する。
/// スクリプトは LF 改行・UTF-8 で渡す (CRLF が混ざると sh が「$'\r'」で止まる)。
/// </summary>
public static class WslRunner
{
    /// <summary>対象外にするもの (Docker Desktop の内部用など)。</summary>
    public static bool IsExcluded(string name) =>
        name.StartsWith("docker-desktop", StringComparison.OrdinalIgnoreCase);

    public static bool IsAvailable()
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "wsl.exe");
        return File.Exists(path);
    }

    /// <summary>wsl -l -q の出力 (UTF-16LE) からディストリビューション名を取り出す。</summary>
    public static IReadOnlyList<string> ParseList(string output) =>
        output.Replace("\0", "").Split('\n')
            .Select(l => l.Trim().TrimStart('﻿'))
            .Where(l => l.Length > 0 && !IsExcluded(l))
            .Distinct()
            .ToList();

    public static IReadOnlyList<string> ListDistros(int timeoutMs = 20_000)
    {
        if (!IsAvailable()) return [];
        try
        {
            var r = Start(["-l", "-q"], null, Encoding.Unicode, timeoutMs);
            return r.ExitCode == 0 ? ParseList(r.Output) : [];
        }
        catch
        {
            return [];
        }
    }

    /// <summary>スクリプトを sh -s で流す。asRoot なら -u root (読み取りだけでも見える範囲が広がる)。</summary>
    public static RunResult Run(string distro, string script, bool asRoot, int timeoutMs = 90_000)
    {
        var args = new List<string> { "-d", distro };
        if (asRoot) args.AddRange(["-u", "root"]);
        args.AddRange(["--", "sh", "-s"]);
        return Start(args, Normalize(script), new UTF8Encoding(false), timeoutMs);
    }

    /// <summary>改行を LF にそろえ、最後に改行を付ける。</summary>
    public static string Normalize(string script) => script.Replace("\r\n", "\n").Replace("\r", "\n").TrimEnd() + "\n";

    private static RunResult Start(IEnumerable<string> args, string? stdin, Encoding outEncoding, int timeoutMs)
    {
        var psi = new ProcessStartInfo("wsl.exe")
        {
            RedirectStandardInput = stdin is not null,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = outEncoding,
            StandardErrorEncoding = outEncoding,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);

        var sw = Stopwatch.StartNew();
        using var p = new Process { StartInfo = psi };
        var output = new StringBuilder();
        var error = new StringBuilder();
        p.OutputDataReceived += (_, e) => { if (e.Data is not null) lock (output) output.Append(e.Data).Append('\n'); };
        p.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (error) error.Append(e.Data).Append('\n'); };
        p.Start();
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
        if (stdin is not null)
        {
            var bytes = new UTF8Encoding(false).GetBytes(stdin);
            p.StandardInput.BaseStream.Write(bytes);
            p.StandardInput.BaseStream.Flush();
            p.StandardInput.Close();
        }
        var exited = p.WaitForExit(timeoutMs);
        if (!exited)
        {
            try { p.Kill(entireProcessTree: true); } catch { /* すでに終了 */ }
        }
        else p.WaitForExit();
        sw.Stop();
        string o, e2;
        lock (output) o = output.ToString();
        lock (error) e2 = error.ToString();
        return new RunResult(exited ? p.ExitCode : -1, o, e2, sw.Elapsed.TotalSeconds, !exited);
    }
}
