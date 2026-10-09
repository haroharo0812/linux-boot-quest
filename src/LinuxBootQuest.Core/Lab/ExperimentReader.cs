using System.Globalization;

namespace LinuxBootQuest.Core.Lab;

public sealed record PgForkResult(int Postmaster, int Before, int After, int Backend, int Port, string Version, IReadOnlyList<MwProc> Children)
{
    /// <summary>psql の接続を受けたバックエンドが postmaster の子として見えたか。</summary>
    public bool BackendIsChild => Children.Any(c => c.Pid == Backend && c.Ppid == Postmaster);
}

public sealed record DdResult(string Device, long Reads, long Sectors, int Ms, string DdLine, IReadOnlyDictionary<string, long> Irq)
{
    public double Megabytes => Sectors * 512 / 1048576.0;
}

public sealed record WebResult(int Port, string Owner, string Server, int Code, double Seconds)
{
    public bool OwnerVisible => !Owner.StartsWith('(');
}

/// <summary>実験の出力 (key=value の行) を読み解く。読めなければ null。</summary>
public static class ExperimentReader
{
    public static string Get(IReadOnlyList<string> lines, string key) =>
        lines.Where(l => l.StartsWith(key + "=", StringComparison.Ordinal)).Select(l => l[(key.Length + 1)..]).FirstOrDefault() ?? "";

    public static IReadOnlyList<string> All(IReadOnlyList<string> lines, string key) =>
        lines.Where(l => l.StartsWith(key + "=", StringComparison.Ordinal)).Select(l => l[(key.Length + 1)..]).ToList();

    public static string Error(IReadOnlyList<string> lines) => Get(lines, "error");

    private static int I(string s) => int.TryParse(s.Trim(), out var v) ? v : 0;

    public static PgForkResult? PgFork(IReadOnlyList<string> lines)
    {
        var pm = I(Get(lines, "postmaster"));
        if (pm == 0) return null;
        var b = Get(lines, "backend").Split('|');
        var children = All(lines, "child").Select(s => s.Split('|', 3)).Where(a => a.Length == 3)
            .Select(a => new MwProc(I(a[0]), I(a[1]), "postgres", a[2])).ToList();
        return new PgForkResult(pm, I(Get(lines, "before")), I(Get(lines, "after")),
            I(b[0]), b.Length > 1 ? I(b[1]) : 0, b.Length > 2 ? b[2] : "", children);
    }

    /// <summary>"RES:10354 CAL:246799 HYP:32870" → 辞書。</summary>
    public static Dictionary<string, long> IrqCounts(string s) =>
        s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(t => t.Split(':')).Where(a => a.Length == 2)
            .GroupBy(a => a[0]).ToDictionary(g => g.Key, g => long.TryParse(g.First()[1], out var v) ? v : 0);

    public static DdResult? Dd(IReadOnlyList<string> lines)
    {
        var dev = Get(lines, "dev");
        if (dev.Length == 0 || Get(lines, "stat1").Length == 0) return null;
        var s0 = ProbeResult.BlockStat(Get(lines, "stat0"));
        var s1 = ProbeResult.BlockStat(Get(lines, "stat1"));
        var i0 = IrqCounts(Get(lines, "irq0"));
        var i1 = IrqCounts(Get(lines, "irq1"));
        var irq = i1.ToDictionary(kv => kv.Key, kv => kv.Value - i0.GetValueOrDefault(kv.Key));
        return new DdResult(dev, s1.Reads - s0.Reads, s1.ReadSectors - s0.ReadSectors, I(Get(lines, "ms")), Get(lines, "dd"), irq);
    }

    public static IReadOnlyDictionary<string, string> UdevProps(IReadOnlyList<string> lines) =>
        All(lines, "prop").Select(s => s.Split('=', 2)).Where(a => a.Length == 2).GroupBy(a => a[0]).ToDictionary(g => g.Key, g => g.First()[1]);

    /// <summary>(ドライバー, modalias, modprobe -R で引いた名前)。</summary>
    public static IReadOnlyList<(string Driver, string Alias, string Resolved)> UdevAliases(IReadOnlyList<string> lines) =>
        All(lines, "alias").Select(s => s.Split('|')).Where(a => a.Length == 3).Select(a => (a[0], a[1], a[2])).ToList();

    public static IReadOnlyList<WebResult> Web(IReadOnlyList<string> lines) =>
        All(lines, "web").Select(s => s.Split('|', 3)).Where(a => a.Length == 3).Select(a =>
        {
            var rest = a[2];
            var server = "";
            var si = rest.IndexOf("Server:", StringComparison.OrdinalIgnoreCase);
            if (si >= 0) server = rest[(si + 7)..].Split(" code=")[0].Trim();
            var code = 0;
            var ci = rest.IndexOf("code=", StringComparison.Ordinal);
            if (ci >= 0) code = I(new string(rest[(ci + 5)..].TakeWhile(char.IsDigit).ToArray()));
            var time = 0.0;
            var ti = rest.IndexOf("time=", StringComparison.Ordinal);
            if (ti >= 0) double.TryParse(new string(rest[(ti + 5)..].TakeWhile(ch => char.IsDigit(ch) || ch == '.').ToArray()), NumberStyles.Float, CultureInfo.InvariantCulture, out time);
            return new WebResult(I(a[0]), a[1], server, code, time);
        }).ToList();

    /// <summary>ジャーナルの (起動からの秒, 出来事)。「Started nginx.service - The nginx …」は前半だけにする。</summary>
    public static IReadOnlyList<(double Time, string Text)> Order(IReadOnlyList<string> lines) =>
        All(lines, "ev").Select(s => s.Split('|', 2)).Where(a => a.Length == 2).Select(a =>
        {
            double.TryParse(a[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var t);
            var text = a[1].TrimEnd('.');
            var dash = text.IndexOf(" - ", StringComparison.Ordinal);
            if (dash > 0) text = text[..dash];
            return (t, text);
        }).ToList();
}
