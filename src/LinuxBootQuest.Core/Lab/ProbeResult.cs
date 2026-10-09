using System.Globalization;
using System.Text.Json.Serialization;

namespace LinuxBootQuest.Core.Lab;

/// <summary>起動のころのプロセス 1 つ (VM の起動からの秒)。</summary>
public sealed record EarlyProc(double Seconds, int Pid, int Ppid, string Name);

/// <summary>sysfs の道の 1 段 (名前・サブシステム・ドライバー)。</summary>
public sealed record SysNode(string Name, string Subsystem, string Driver);

/// <summary>PCI 機器 1 つ。</summary>
public sealed record PciDev(string Address, string Vendor, string Device, string Class, string Driver);

/// <summary>ミドルウェアのプロセス 1 つ。</summary>
public sealed record MwProc(int Pid, int Ppid, string User, string Args);

/// <summary>待ち受けポート 1 つ (Owner が空 = このディストリの PID 名前空間からは持ち主が見えない)。</summary>
public sealed record Listener(string Address, int Port, string Owner);

/// <summary>critical-chain の 1 段 (起動からの時刻と、そのユニット自身にかかった時間)。</summary>
public sealed record ChainStep(string Unit, double At, double Took);

/// <summary>1 つのディストリビューションで診断スクリプトを流した結果 (key=value の集まり)。</summary>
public sealed class ProbeResult
{
    public string Distro { get; set; } = "";
    public DateTime CapturedAt { get; set; }
    public Dictionary<string, string> Values { get; set; } = [];

    /// <summary>実験 ID → 実験の出力 (key=value の行の並び)。</summary>
    public Dictionary<string, List<string>> Experiments { get; set; } = [];

    public static ProbeResult Parse(string distro, string output, DateTime capturedAt)
    {
        var r = new ProbeResult { Distro = distro, CapturedAt = capturedAt };
        foreach (var line in output.Replace("\r", "").Split('\n'))
        {
            var eq = line.IndexOf('=');
            if (eq <= 0) continue;
            var key = line[..eq].Trim();
            if (key.Contains(' ')) continue;
            r.Values[key] = line[(eq + 1)..].Trim();
        }
        return r;
    }

    /// <summary>実験の出力から key=value の行だけを取り出す。</summary>
    public static List<string> ParseExperiment(string output) =>
        output.Replace("\r", "").Split('\n').Select(l => l.Trim()).Where(l => l.Contains('=')).ToList();

    public string this[string key] => Values.TryGetValue(key, out var v) ? v : "";

    [JsonIgnore] public bool IsComplete => this["end"] == "ok";

    [JsonIgnore] public string OsId => this["os.id"];
    [JsonIgnore] public string OsName => this["os.name"];
    [JsonIgnore] public string KernelRelease => this["kernel.release"];
    [JsonIgnore] public string Pid1 => this["pid1"];

    /// <summary>PID 1 が systemd か (WSL で systemd を有効にしていないと WSL 独自の init になる)。</summary>
    [JsonIgnore] public bool Pid1IsSystemd => Pid1 == "systemd" || this["pid1.exe"].EndsWith("/systemd", StringComparison.Ordinal);

    /// <summary>"a;b;c" の並び。</summary>
    public IReadOnlyList<string> Items(string key) => this[key].Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).Where(s => s.Length > 0).ToList();

    private static double D(string s) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;

    private static int I(string s) => int.TryParse(s, out var v) ? v : 0;

    /*---------------------------------------------------------------- 起動 */

    /// <summary>dmesg の起動ログ (時刻, 本文)。</summary>
    [JsonIgnore]
    public IReadOnlyList<(double Time, string Text)> BootLog =>
        this["dmesg"].Split('|', StringSplitOptions.RemoveEmptyEntries).Select(l =>
        {
            var close = l.IndexOf(']');
            if (l.StartsWith('[') && close > 0 && double.TryParse(l[1..close].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var ts))
                return (ts, l[(close + 1)..].Trim());
            return (-1.0, l.Trim());
        }).ToList();

    /// <summary>本文に keyword を含む最初のログの時刻 (無ければ null)。</summary>
    public double? LogTime(string keyword)
    {
        foreach (var (t, s) in BootLog)
            if (t >= 0 && s.Contains(keyword, StringComparison.Ordinal)) return t;
        return null;
    }

    [JsonIgnore] public double Uptime => D(this["uptime"]);

    [JsonIgnore] public IReadOnlyList<string> AcpiTables => this["fw.acpi"].Split(' ', StringSplitOptions.RemoveEmptyEntries);

    [JsonIgnore] public bool HasEfi => this["fw.efi"] == "yes";

    /// <summary>/sys/firmware/memmap (= ファームウェアが渡したメモリ地図)。</summary>
    [JsonIgnore]
    public IReadOnlyList<(ulong Start, ulong End, string Type)> MemoryMap =>
        Items("fw.memmap").Select(s => s.Split('|')).Where(a => a.Length == 2 && a[0].Contains('-')).Select(a =>
        {
            var r = a[0].Split('-');
            return (Hex(r[0]), Hex(r[1]), a[1]);
        }).ToList();

    public static ulong Hex(string s) =>
        ulong.TryParse(s.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? s[2..] : s, NumberStyles.HexNumber, null, out var v) ? v : 0;

    /// <summary>"System RAM" の合計 (バイト)。</summary>
    [JsonIgnore] public ulong UsableRam => MemoryMap.Where(m => m.Type == "System RAM").Aggregate(0UL, (s, m) => s + (m.End - m.Start + 1));

    [JsonIgnore]
    public IReadOnlyList<EarlyProc> EarlyProcs =>
        Items("procs.early").Select(s => s.Split('|')).Where(a => a.Length >= 4)
            .Select(a => new EarlyProc(D(a[0]), I(a[1]), I(a[2]), a[3])).ToList();

    /// <summary>このディストリの PID 1 が生まれた時刻 (VM の起動からの秒)。</summary>
    [JsonIgnore] public double? DistroStart => EarlyProcs.FirstOrDefault(p => p.Pid == 1)?.Seconds;

    /// <summary>"net:[4026531833]" → 4026531833。</summary>
    [JsonIgnore] public string NetNs => Inode(this["ns.net"]);
    [JsonIgnore] public string PidNs => Inode(this["ns.pid"]);

    private static string Inode(string s) => s.Contains('[') ? s[(s.IndexOf('[') + 1)..].TrimEnd(']') : s;

    /*---------------------------------------------------------------- デバイス */

    [JsonIgnore]
    public IReadOnlyDictionary<string, int> Buses =>
        this["buses"].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(t => t.Split(':')).Where(a => a.Length == 2)
            .GroupBy(a => a[0]).ToDictionary(g => g.Key, g => I(g.First()[1]));

    /// <summary>VMBus の機器をドライバーごとに数えたもの (ドライバー名, クラス GUID の一覧, 数)。</summary>
    [JsonIgnore]
    public IReadOnlyList<(string Driver, IReadOnlyList<string> Classes, int Count)> VmbusByDriver =>
        Items("vmbus").Select(s => s.Split('|')).Where(a => a.Length == 3)
            .GroupBy(a => a[0].Length > 0 ? a[0] : "(なし)")
            .Select(g => (g.Key, (IReadOnlyList<string>)g.Select(a => a[1]).ToList(), g.Sum(a => I(a[2]))))
            .OrderByDescending(x => x.Item3).ToList();

    [JsonIgnore] public int VmbusCount => VmbusByDriver.Sum(v => v.Count);

    [JsonIgnore]
    public IReadOnlyList<PciDev> Pci =>
        Items("pci").Select(s => s.Split('|')).Where(a => a.Length >= 5)
            .Select(a => new PciDev(a[0], a[1].Replace("0x", ""), a[2].Replace("0x", ""), a[3].Replace("0x", ""), a[4])).ToList();

    /// <summary>virtio の機器 (名前, 種類の番号, ドライバー)。番号 3 = コンソール、26 = virtio-fs。</summary>
    [JsonIgnore]
    public IReadOnlyList<(string Name, int Type, string Driver)> Virtio =>
        Items("virtio").Select(s => s.Split('|')).Where(a => a.Length == 3)
            .Select(a => (a[0], (int)Hex(a[1]), a[2])).ToList();

    [JsonIgnore] public string RootDev => this["root.dev"];

    /// <summary>ルートのディスクから根までの道 (sysfs)。"block" の段は除く。</summary>
    [JsonIgnore]
    public IReadOnlyList<SysNode> RootChain =>
        Items("root.chain").Select(s => s.Split('|')).Where(a => a.Length == 3 && a[0] != "block")
            .Select(a => new SysNode(a[0], a[1], a[2])).ToList();

    /// <summary>/sys/block/X/stat の (読んだ回数, 読んだセクタ数, 書いた回数, 書いたセクタ数)。</summary>
    public static (long Reads, long ReadSectors, long Writes, long WriteSectors) BlockStat(string s)
    {
        var a = s.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        long L(int i) => a.Length > i && long.TryParse(a[i], out var v) ? v : 0;
        return (L(0), L(2), L(4), L(6));
    }

    /// <summary>"[none] mq-deadline kyber" → "none"。</summary>
    [JsonIgnore]
    public string IoScheduler
    {
        get
        {
            var s = this["root.sched"];
            var a = s.IndexOf('[');
            var b = s.IndexOf(']');
            return a >= 0 && b > a ? s[(a + 1)..b] : s.Trim();
        }
    }

    [JsonIgnore] public IReadOnlyList<string> Modules => this["modules"].Split(' ', StringSplitOptions.RemoveEmptyEntries);
    [JsonIgnore] public int BuiltinCount => I(this["modules.builtin"]);
    [JsonIgnore] public IReadOnlyList<string> BuiltinHv => this["builtin.hv"].Split(' ', StringSplitOptions.RemoveEmptyEntries);
    [JsonIgnore] public int UdevDb => I(this["udev.db"]);
    [JsonIgnore] public bool UdevRunning => this["udevd"] == "running";

    /// <summary>/proc/interrupts の多い順 (合計, 名前, 説明)。</summary>
    [JsonIgnore]
    public IReadOnlyList<(long Count, string Name, string What)> Interrupts =>
        Items("irq").Select(s => s.Split('|')).Where(a => a.Length >= 3)
            .Select(a => (long.TryParse(a[0], out var n) ? n : 0, a[1].TrimEnd(':'), a[2].Trim())).ToList();

    /*---------------------------------------------------------------- systemd */

    /// <summary>"systemd 259 (259.5-0ubuntu3.4)" → "259"。</summary>
    [JsonIgnore]
    public string SystemdVersion
    {
        get
        {
            var parts = this["systemd"].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return parts.Length >= 2 && parts[0] == "systemd" ? parts[1] : "";
        }
    }

    /// <summary>"Startup finished in 1.324s (userspace)" → 1.324。</summary>
    [JsonIgnore]
    public double? UserspaceSeconds
    {
        get
        {
            var s = this["sd.time"];
            var i = s.IndexOf(" in ", StringComparison.Ordinal);
            if (i < 0) return null;
            var tok = s[(i + 4)..].Split(' ')[0];
            return ParseSpan(tok);
        }
    }

    /// <summary>"1.324s" "412ms" "1min 2.5s" "151us" → 秒。</summary>
    public static double? ParseSpan(string s)
    {
        s = s.Trim();
        if (s.Length == 0) return null;
        double total = 0;
        var any = false;
        foreach (var part in s.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var i = 0;
            while (i < part.Length && (char.IsDigit(part[i]) || part[i] == '.')) i++;
            if (i == 0) return null;
            var v = D(part[..i]);
            var unit = part[i..];
            total += unit switch
            {
                "ms" => v / 1000,
                "us" or "µs" => v / 1_000_000,
                "s" => v,
                "min" => v * 60,
                "h" => v * 3600,
                _ => double.NaN,
            };
            any = true;
        }
        return any && !double.IsNaN(total) ? total : null;
    }

    /// <summary>critical-chain (上が最後に届いたターゲット)。</summary>
    [JsonIgnore]
    public IReadOnlyList<ChainStep> CriticalChain =>
        Items("sd.chain").Where(l => l.Contains('@') && !l.Contains("character")).Select(l =>
        {
            var parts = l.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var unit = parts[0];
            var at = parts.FirstOrDefault(p => p.StartsWith('@')) is { } a ? ParseSpan(a[1..]) ?? 0 : 0;
            var took = parts.FirstOrDefault(p => p.StartsWith('+')) is { } b ? ParseSpan(b[1..]) ?? 0 : 0;
            return new ChainStep(unit, at, took);
        }).ToList();

    [JsonIgnore]
    public IReadOnlyList<(string Unit, double Seconds)> Blame =>
        Items("sd.blame").Select(l =>
        {
            var parts = l.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) return ("", -1.0);
            var unit = parts[^1];
            return (unit, ParseSpan(string.Join(' ', parts[..^1])) ?? -1);
        }).Where(x => x.Item2 >= 0).ToList();

    [JsonIgnore]
    public IReadOnlyDictionary<string, int> UnitTypes =>
        this["sd.units"].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(t => t.Split(':')).Where(a => a.Length == 2)
            .GroupBy(a => a[0]).ToDictionary(g => g.Key, g => I(g.First()[1]));

    [JsonIgnore] public IReadOnlyList<string> ActiveTargets => this["sd.targets"].Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>"unit.nginx" の After/Requires/Wants/MainPID を辞書に。</summary>
    public IReadOnlyDictionary<string, string> Unit(string name) =>
        this["unit." + name].Split('|', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split('=', 2)).Where(a => a.Length == 2)
            .GroupBy(a => a[0]).ToDictionary(g => g.Key, g => g.First()[1].Trim());

    [JsonIgnore] public IReadOnlyList<string> ActiveUnits => Values.Keys.Where(k => k.StartsWith("unit.", StringComparison.Ordinal)).Select(k => k[5..]).ToList();

    /*---------------------------------------------------------------- ミドルウェア */

    [JsonIgnore]
    public IReadOnlyList<MwProc> MwProcs =>
        Items("mw.procs").Select(s => s.Split('|', 4)).Where(a => a.Length == 4)
            .Select(a => new MwProc(I(a[0]), I(a[1]), a[2], a[3])).ToList();

    /// <summary>名前に keyword を含むプロセスのうち親が 1 のもの (マスター)。</summary>
    public MwProc? Master(string keyword) => MwProcs.FirstOrDefault(p => p.Ppid == 1 && p.Args.Contains(keyword, StringComparison.Ordinal));

    public IReadOnlyList<MwProc> ChildrenOf(int pid) => MwProcs.Where(p => p.Ppid == pid).ToList();

    /// <summary>zabbix_server のプロセスの種類と数 ("poller:5")。</summary>
    [JsonIgnore]
    public IReadOnlyList<(string Type, int Count)> ZabbixTypes =>
        Items("zbx.types").Select(s => (s[..Math.Max(0, s.LastIndexOf(':'))], I(s[(s.LastIndexOf(':') + 1)..]))).Where(x => x.Item1.Length > 0).ToList();

    [JsonIgnore]
    public IReadOnlyList<Listener> Listeners =>
        Items("listen").Select(s => s.Split('|')).Where(a => a.Length == 2).Select(a =>
        {
            var c = a[0].LastIndexOf(':');
            return new Listener(c > 0 ? a[0][..c] : a[0], c > 0 ? I(a[0][(c + 1)..]) : 0, a[1]);
        }).Where(l => l.Port > 0).GroupBy(l => l.Port).Select(g => g.OrderByDescending(l => l.Owner.Length).First()).OrderBy(l => l.Port).ToList();
}
