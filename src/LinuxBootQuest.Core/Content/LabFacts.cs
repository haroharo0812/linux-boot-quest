using System.Globalization;
using LinuxBootQuest.Core.Knowledge;
using LinuxBootQuest.Core.Lab;

namespace LinuxBootQuest.Core.Content;

/// <summary>
/// 台詞の {key} に入れる値。実機ラボの結果 (この PC の WSL の全ディストリ) から作る。
/// 値が取れなかった項目は「(未取得)」にして、台詞が崩れないようにする。
/// </summary>
public sealed class LabFacts
{
    public const string Missing = "(未取得)";

    public LabSnapshot Lab { get; }

    public LabFacts(LabSnapshot lab) => Lab = lab;

    /// <summary>説明の代表 (Ubuntu があれば Ubuntu)。</summary>
    public ProbeResult? Main => Lab.Primary;

    /// <summary>PostgreSQL の話に使うディストリ (Zabbix も動いているものを優先)。</summary>
    public ProbeResult? PgHost => Lab.WithMaster("zabbix_server") is { } z && z.Master("postgres") is not null ? z : Lab.WithMaster("postgres");

    public ProbeResult? WebHost => Lab.WithMaster("nginx: master");

    public ProbeResult? SdHost => Lab.WithChain;

    public ProbeResult? UdevHost => Lab.Results.FirstOrDefault(r => r.IsComplete && r.UdevRunning);

    public ProbeResult? NoUdevHost => Lab.Results.FirstOrDefault(r => r.IsComplete && !r.UdevRunning && r.Pid1IsSystemd);

    /// <summary>実験の結果 (指定のディストリ → 代表 → どれか、の順に探す)。</summary>
    public (ProbeResult? From, IReadOnlyList<string> Lines) Exp(string id, ProbeResult? prefer = null)
    {
        foreach (var r in new[] { prefer, Main }.Concat(Lab.Results))
            if (r is not null && r.Experiments.TryGetValue(id, out var l) && l.Count > 0 && ExperimentReader.Error(l).Length == 0) return (r, l);
        return (null, []);
    }

    private static string Or(string? s) => string.IsNullOrWhiteSpace(s) ? Missing : s.Trim();

    private static string F(double v, string fmt = "0.00") => v.ToString(fmt, CultureInfo.InvariantCulture);

    private static string Sec(double? v) => v is { } s ? F(s, s >= 10 ? "0.0" : "0.00") : Missing;

    public static string Gb(double bytes) => (bytes / 1024 / 1024 / 1024).ToString("0.0", CultureInfo.InvariantCulture) + "GB";

    /// <summary>PCI 機器の呼び名 (virtio は機器番号 0x1040 + 種類番号から)。</summary>
    public static string PciName(PciDev d)
    {
        if (d.Driver == "dxgkrnl") return "GPU (dxgkrnl)";
        if (d.Vendor.Equals("1af4", StringComparison.OrdinalIgnoreCase) && int.TryParse(d.Device, NumberStyles.HexNumber, null, out var id) && id >= 0x1040)
            return (id - 0x1040) switch { 26 => "virtio-fs", 3 => "virtio コンソール", var n => "virtio " + BootFacts.VirtioTypes.GetValueOrDefault(n, n.ToString()) };
        return $"{BootFacts.VendorOf(d.Vendor)} {d.Device}";
    }

    /// <summary>ルートのディスクから根までの道を短く ("sde → sd → host0 → hv_storvsc → …")。</summary>
    public static string ChainText(IReadOnlyList<SysNode> chain) =>
        string.Join(" → ", chain.Where((n, i) => i == 0 || n.Driver.Length > 0 || n.Subsystem != "scsi")
            .Select(n => n.Driver.Length > 0 ? n.Driver : n.Name.Replace(":00", "")).Where(s => s.Length > 0));

    private IReadOnlyDictionary<string, string>? _cache;

    /// <summary>台詞は毎フレーム描くので、値は 1 回だけ計算して覚えておく。</summary>
    public IReadOnlyDictionary<string, string> Placeholders() => _cache ??= Build();

    private Dictionary<string, string> Build()
    {
        var m = Main;
        var d = new Dictionary<string, string>();
        var done = Lab.Results.Where(r => r.IsComplete).ToList();

        // ステージ 1・2・3: ファームウェアとカーネルの記録
        d["efi"] = m is null ? Missing : m.HasEfi ? "ある" : "無い";
        d["dmi"] = m is null || m.BootLog.Count == 0 ? Missing : m.BootLog.Any(l => l.Text.Contains("DMI not present")) ? "無い" : "ある";
        d["acpi"] = m is null || m.AcpiTables.Count == 0 ? Missing : string.Join("・", m.AcpiTables);
        d["acpi.count"] = m is null || m.AcpiTables.Count == 0 ? Missing : m.AcpiTables.Count.ToString();
        d["memmap.count"] = m is null || m.MemoryMap.Count == 0 ? Missing : m.MemoryMap.Count.ToString();
        d["memmap.ram"] = m is null || m.UsableRam == 0 ? Missing : "約 " + Gb(m.UsableRam);
        var cmd = m?["kernel.cmdline"].Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? [];
        d["cmdline.short"] = cmd.Length == 0 ? Missing : string.Join(" ", cmd.Take(3));
        d["nrcpus"] = cmd.FirstOrDefault(c => c.StartsWith("nr_cpus=", StringComparison.Ordinal))?[8..] ?? Missing;
        d["kernel"] = Or(m?.KernelRelease);
        d["t.version"] = Sec(m?.LogTime("Linux version"));
        d["t.vmbus"] = Sec(m?.LogTime("hv_vmbus: Vmbus version"));
        d["t.scsi"] = Sec(m?.LogTime("scsi host0"));
        var hb = m?.BootLog.FirstOrDefault(l => l.Text.Contains("Host Build")).Text ?? "";
        d["hostbuild"] = hb.Length == 0 ? Missing : hb[(hb.IndexOf("Host Build", StringComparison.Ordinal) + 11)..].Split('-')[0].Trim();
        d["cpus"] = Or(m?["cpu.count"]);
        d["mem"] = long.TryParse(m?["mem.kb"], out var kb) ? Gb(kb * 1024.0) : Missing;
        d["dmesg.count"] = Or(m?["dmesg.count"]);

        // ステージ 4: 名前空間と PID 1
        d["distro"] = Or(m?.Distro);
        d["distros"] = done.Count.ToString();
        d["distro.start"] = Sec(m?.DistroStart);
        d["pidns"] = done.Count < 2 ? Missing : Lab.SeparatePid ? "それぞれ別" : "一部が同じ";
        d["netns"] = done.Count < 2 ? Missing : Lab.SharedNet ? "全部同じ" : "別々";
        var blocks = done.OrderByDescending(r => r.Items("blocks").Count).FirstOrDefault()?.Items("blocks").Select(b => b.Split('|')[0]).ToList() ?? [];
        d["disks"] = blocks.Count == 0 ? Missing : $"{blocks[0]} から {blocks[^1]} まで {blocks.Count} 台";
        d["rootdev"] = Or(m?.RootDev);
        var nosd = Lab.NonSystemdPid1;
        d["nosd.distro"] = Or(nosd?.Distro);
        d["nosd.pid1"] = nosd is null ? Missing : nosd["pid1.exe"] == "/init" ? "WSL の init (/init)" : nosd.Pid1;

        // ステージ 5・6: デバイスとドライバー
        d["buses.count"] = m is null || m.Buses.Count == 0 ? Missing : m.Buses.Count(b => b.Value > 0).ToString();
        d["vmbus.count"] = m is null || m.VmbusCount == 0 ? Missing : m.VmbusCount.ToString();
        var top = m?.VmbusByDriver.FirstOrDefault();
        d["vmbus.top"] = top is null || top.Value.Count == 0 ? Missing : $"{top.Value.Driver} の {top.Value.Count} 個";
        d["pci.count"] = m is null || m.Pci.Count == 0 ? Missing : m.Pci.Count.ToString();
        d["pci.list"] = m is null || m.Pci.Count == 0 ? Missing : string.Join("・", m.Pci.Select(PciName));
        d["chain"] = m is null || m.RootChain.Count == 0 ? Missing : ChainText(m.RootChain);
        var irq = m?.Interrupts ?? [];
        d["irq.top"] = irq.Count == 0 ? Missing : irq[0].What.Replace(" interrupts", "");
        d["irq.hyp"] = irq.FirstOrDefault(i => i.Name == "HYP") is { Count: > 0 } h ? h.Count.ToString("N0", CultureInfo.InvariantCulture) : Missing;
        d["storvsc.alias"] = Or(m?["storvsc.modalias"]);
        d["modules.count"] = m is null || m["modules"].Length == 0 ? Missing : m.Modules.Count.ToString();
        var uh = UdevHost;
        d["udev.distro"] = Or(uh?.Distro);
        var (_, ord) = Exp("order", uh);
        var cold = ExperimentReader.Order(ord).FirstOrDefault(e => e.Text.Contains("udev-trigger", StringComparison.Ordinal) || e.Text.Contains("Coldplug", StringComparison.OrdinalIgnoreCase));
        d["coldplug"] = cold.Text is null ? Missing : F(cold.Time);
        var (_, ul) = Exp("udev", uh);
        var props = ExperimentReader.UdevProps(ul);
        d["udev.props"] = props.Count == 0 ? Missing : string.Join("・", new[] { "ID_BUS", "ID_MODEL", "ID_FS_TYPE" }.Where(props.ContainsKey).Select(k => $"{k}={props[k]}"));
        d["noudev.distro"] = Or(NoUdevHost?.Distro);
        d["devfs"] = Or((NoUdevHost ?? m)?["dev.fs"]);

        // ステージ 7: I/O
        d["sched"] = m is null || m["root.sched"].Length == 0 ? Missing : m.IoScheduler;
        var (ddFrom, ddl) = Exp("dd");
        var dd = ExperimentReader.Dd(ddl);
        d["dd.distro"] = Or(ddFrom?.Distro);
        d["dd.mb"] = dd is null ? Missing : F(dd.Megabytes, "0");
        d["dd.reads"] = dd is null ? Missing : dd.Reads.ToString();
        d["dd.ms"] = dd is null ? Missing : dd.Ms.ToString();
        d["dd.hyp"] = dd is null ? Missing : dd.Irq.GetValueOrDefault("HYP").ToString();

        // ステージ 8: systemd
        var sd = SdHost;
        d["sd.distro"] = Or(sd?.Distro);
        d["sd.ver"] = Or(sd?.SystemdVersion);
        d["units.total"] = sd is null || sd.UnitTypes.Count == 0 ? Missing : sd.UnitTypes.Values.Sum().ToString();
        d["chain.text"] = sd is null || sd.CriticalChain.Count == 0 ? Missing : ChainSummary(sd.CriticalChain);
        d["sd.time"] = Sec(sd?.UserspaceSeconds);
        var blame = sd?.Blame.FirstOrDefault();
        d["blame.top"] = blame is null || blame.Value.Unit is null ? Missing : $"{blame.Value.Unit} の {Sec(blame.Value.Seconds)} 秒";
        var (_, ol) = Exp("order", sd);
        d["order.text"] = OrderSummary(ExperimentReader.Order(ol));

        // ステージ 9: ミドルウェア
        var pg = PgHost;
        var pm = pg?.Master("postgres");
        d["pg.distro"] = Or(pg?.Distro);
        d["pg.pid"] = pm is null ? Missing : pm.Pid.ToString();
        var kids = pm is null ? [] : pg!.ChildrenOf(pm.Pid);
        d["pg.aux"] = pm is null ? Missing : kids.Count(k => BootFacts.PgProcesses.Keys.Any(n => k.Args.Contains(n, StringComparison.Ordinal))).ToString();
        d["pg.zbx"] = pm is null ? Missing : kids.Count(k => k.Args.Contains("zabbix zabbix", StringComparison.Ordinal)).ToString();
        d["pg.oldver"] = pg?["pg.version"].Split(' ').LastOrDefault()?.Split('.')[0] is { Length: > 0 } v ? v : Missing;
        var (_, fl) = Exp("pgfork", pg);
        var fork = ExperimentReader.PgFork(fl);
        d["fork.backend"] = fork is null || fork.Backend == 0 ? Missing : fork.Backend.ToString();
        d["fork.pm"] = fork is null ? Missing : $"postmaster (PID {fork.Postmaster})";
        var pg18 = done.FirstOrDefault(r => r.MwProcs.Any(p => p.Args.Contains("io worker", StringComparison.Ordinal)));
        d["pg18.distro"] = Or(pg18?.Distro);
        d["pg18.io"] = pg18 is null ? Missing : pg18.MwProcs.Count(p => p.Args.Contains("io worker", StringComparison.Ordinal)).ToString();
        var web = WebHost;
        var nm = web?.Master("nginx: master");
        d["web.distro"] = Or(web?.Distro);
        d["nginx.workers"] = nm is null ? Missing : web!.ChildrenOf(nm.Pid).Count.ToString();
        d["nginx.auto"] = Or(web?["nginx.workers"]);
        var php = done.Select(r => (r, r.Master("php-fpm: master"))).FirstOrDefault(x => x.Item2 is not null);
        d["php.pools"] = php.Item2 is null ? Missing : string.Join("・", php.r.ChildrenOf(php.Item2.Pid).Select(c => c.Args.Replace("php-fpm: pool ", "").Trim()).Distinct());
        var zbx = done.FirstOrDefault(r => r.ZabbixTypes.Count > 0);
        d["zbx.count"] = zbx is null ? Missing : (zbx.ZabbixTypes.Sum(z => z.Count) + 1).ToString();

        // ステージ 10: ポートと名前空間
        var ports = done.SelectMany(r => r.Listeners).Select(l => l.Port).Distinct().OrderBy(p => p).ToList();
        d["ports"] = ports.Count == 0 ? Missing : string.Join("・", ports);
        var webx = done.Select(r => (r, ExperimentReader.Web(r.Experiments.GetValueOrDefault("web") ?? [])))
            .Select(x => (x.r, w: x.Item2.FirstOrDefault(w => w.Port == 80 && w.Code > 0)))
            .Where(x => x.w is not null).OrderBy(x => x.w!.OwnerVisible).FirstOrDefault();
        d["webx.distro"] = Or(webx.r?.Distro);
        d["webx.server"] = webx.w is null ? Missing : webx.w.Server.Length > 0 ? webx.w.Server : $"HTTP {webx.w.Code}";
        d["webx.owner"] = webx.w is null ? Missing : webx.w.OwnerVisible ? $"見えた ({webx.w.Owner})" : "見えなかった";
        return d;
    }

    /// <summary>critical-chain を「basic.target 0.66 秒 → postgresql +0.41 秒 → … → multi-user.target 1.28 秒」に。</summary>
    public static string ChainSummary(IReadOnlyList<ChainStep> chain)
    {
        var steps = chain.Reverse().SkipWhile(s => s.Unit != "basic.target").ToList();
        if (steps.Count == 0) steps = chain.Reverse().ToList();
        var parts = new List<string>();
        foreach (var s in steps)
        {
            var name = s.Unit.Replace(".service", "").Replace(".target", "");
            if (s.Unit.EndsWith(".target", StringComparison.Ordinal))
            {
                if (s.Unit is "basic.target" or "multi-user.target") parts.Add($"{name} {Sec(s.At)} 秒");
            }
            else parts.Add(s.Took > 0 ? $"{name} +{Sec(s.Took)} 秒" : name);
            if (s.Unit == "multi-user.target") break;
        }
        return string.Join(" → ", parts);
    }

    /// <summary>ジャーナルの順番を「Basic System 8.88 → nginx 9.03 → … → Multi-User 9.50」に。</summary>
    public static string OrderSummary(IReadOnlyList<(double Time, string Text)> ev)
    {
        if (ev.Count == 0) return Missing;
        var picks = new List<string>();
        var basic = ev.FirstOrDefault(e => e.Text.Contains("Basic System") || e.Text.EndsWith("basic.target", StringComparison.Ordinal));
        if (basic.Text is not null) picks.Add($"basic {F(basic.Time)}");
        foreach (var e in ev.Where(e => e.Text.StartsWith("Started", StringComparison.Ordinal) && e.Time >= basic.Time))
        {
            var t = e.Text;
            foreach (var key in new[] { "nginx", "PostgreSQL", "postgresql", "Zabbix Server", "redmine", "Redmine" })
                if (t.Contains(key, StringComparison.Ordinal) && picks.Count < 4 && !picks.Any(p => p.StartsWith(key.ToLowerInvariant(), StringComparison.Ordinal)))
                {
                    picks.Add($"{key.ToLowerInvariant()} {F(e.Time)}");
                    break;
                }
        }
        var multi = ev.FirstOrDefault(e => e.Text.Contains("Multi-User") || e.Text.EndsWith("multi-user.target", StringComparison.Ordinal));
        if (multi.Text is not null) picks.Add($"multi-user {F(multi.Time)}");
        return picks.Count == 0 ? Missing : string.Join(" → ", picks);
    }

    public string Fill(string text)
    {
        if (!text.Contains('{')) return text;
        foreach (var (k, v) in Placeholders()) text = text.Replace("{" + k + "}", v);
        return text;
    }
}
