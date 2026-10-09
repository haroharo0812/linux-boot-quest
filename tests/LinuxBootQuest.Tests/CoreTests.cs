using LinuxBootQuest.Core.Content;
using LinuxBootQuest.Core.Game;
using LinuxBootQuest.Core.Knowledge;
using LinuxBootQuest.Core.Lab;
using LinuxBootQuest.Core.Pixel;

namespace LinuxBootQuest.Tests;

public static class CatalogTests
{
    [Test]
    public static void ステージは1から10まで連番()
    {
        Assert.Equal(10, StageCatalog.All.Count);
        for (var i = 0; i < 10; i++) Assert.Equal(i + 1, StageCatalog.All[i].No);
    }

    [Test]
    public static void 地方は電源から順に進む()
    {
        var phases = StageCatalog.All.Select(s => (int)s.Phase).ToList();
        for (var i = 1; i < phases.Count; i++) Assert.True(phases[i] >= phases[i - 1], $"STAGE {i + 1} の地方が戻っています");
    }

    [Test]
    public static void 各ステージに5コマ以上とクイズ3問と用語がある()
    {
        foreach (var s in StageCatalog.All)
        {
            Assert.True(s.Beats.Count >= 5, $"STAGE {s.No}");
            Assert.Equal(3, s.Quiz.Count);
            Assert.True(s.Terms.Count >= 4, $"STAGE {s.No}");
            Assert.True(s.Terms.All(t => t.Stage == s.No));
        }
        Assert.Equal(58, StageCatalog.All.Sum(s => s.Beats.Count));
    }

    [Test]
    public static void クイズの正解番号と選択肢()
    {
        foreach (var q in StageCatalog.All.SelectMany(s => s.Quiz))
        {
            Assert.True(q.Answer >= 0 && q.Answer < q.Choices.Length, q.Question);
            Assert.Equal(q.Choices.Length, q.Choices.Distinct().Count());
        }
    }

    [Test]
    public static void 用語と場面名は重複しない()
    {
        var words = StageCatalog.All.SelectMany(s => s.Terms).Select(t => t.Word).ToList();
        Assert.Equal(words.Count, words.Distinct().Count());
        var scenes = StageCatalog.All.SelectMany(s => s.Beats).Select(b => b.Scene).ToList();
        Assert.Equal(scenes.Count, scenes.Distinct().Count());
    }

    [Test]
    public static void 話し手は決まった顔ぶれ()
    {
        string[] speakers = ["ピコ", "UEFI", "GRUB", "カーネル", "udev", "systemd", "PostgreSQL"];
        foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
            Assert.True(speakers.Contains(b.Speaker), b.Speaker);
    }

    [Test]
    public static void 控えでも空でも差し込みがすべて解決される()
    {
        foreach (var facts in new[] { new LabFacts(LabSnapshot.Bundled()), new LabFacts(new LabSnapshot()) })
            foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
            {
                var text = facts.Fill(b.Text);
                Assert.False(text.Contains('{') || text.Contains('}'), text);
            }
    }

    [Test]
    public static void 控えでは未取得が出ない()
    {
        var f = new LabFacts(LabSnapshot.Bundled());
        foreach (var b in StageCatalog.All.SelectMany(s => s.Beats))
            Assert.False(f.Fill(b.Text).Contains(LabFacts.Missing), $"{b.Scene}: {f.Fill(b.Text)}");
    }

    [Test]
    public static void 空の控えでは未取得と出る()
    {
        var f = new LabFacts(new LabSnapshot()).Placeholders();
        foreach (var k in new[] { "kernel", "acpi", "chain", "dd.reads", "fork.backend", "ports" })
            Assert.Equal(LabFacts.Missing, f[k], k);
    }
}

public static class SnapshotTests
{
    [Test]
    public static void 控えに4つのディストリの完全な結果と全実験がある()
    {
        var lab = LabSnapshot.Bundled();
        Assert.True(lab.IsBundled);
        Assert.Equal(4, lab.Results.Count);
        Assert.True(lab.Results.All(r => r.IsComplete));
        foreach (var r in lab.Results)
            foreach (var e in ProbeScript.Experiments)
                Assert.True(r.Experiments.ContainsKey(e.Id), $"{r.Distro} {e.Id}");
    }

    [Test]
    public static void 控えの実測は理屈どおり()
    {
        var lab = LabSnapshot.Bundled();
        Assert.True(lab.SharedNet, "ネットワーク名前空間は共通のはず");
        Assert.True(lab.SeparatePid, "PID 名前空間は別々のはず");
        Assert.Equal(1, lab.Results.Select(r => r.KernelRelease).Distinct().Count());
        Assert.Equal(lab.Results.Count, lab.Results.Select(r => r.RootDev).Distinct().Count());
        foreach (var r in lab.Results)
        {
            Assert.False(r.HasEfi, "WSL の VM に EFI は無い");
            Assert.True(r.RootChain.Any(n => n.Driver == "hv_storvsc"), r.Distro);
            Assert.True(r.VmbusByDriver.Any(v => v.Driver == "hv_storvsc"), r.Distro);
            Assert.True(r.BuiltinHv.Contains("hv_storvsc"), "組み込みのはず");
            Assert.False(r.Modules.Contains("hv_storvsc"), "lsmod には出ないはず");
        }
        Assert.NotNull(lab.NonSystemdPid1);
        var fork = ExperimentReader.PgFork(new LabFacts(lab).Exp("pgfork", new LabFacts(lab).PgHost).Lines);
        Assert.NotNull(fork);
        Assert.True(fork!.BackendIsChild, "バックエンドの親は postmaster");
    }

    [Test]
    public static void 控えに個人の名前やホスト名を残さない()
    {
        var json = LabSnapshot.Bundled().ToJson();
        Assert.False(json.Contains(Environment.UserName, StringComparison.OrdinalIgnoreCase) && Environment.UserName.Length > 3, "ユーザー名");
        Assert.False(json.Contains(Environment.MachineName, StringComparison.OrdinalIgnoreCase) && Environment.MachineName.Length > 3, "PC 名");
    }

    [Test]
    public static void 結果を重ねると実験は残る()
    {
        var lab = new LabSnapshot();
        var a = ProbeResult.Parse("X", "os.id=x\nend=ok\n", DateTime.Now);
        a.Experiments["dd"] = ["dev=sda"];
        lab.Upsert(a);
        lab.Upsert(ProbeResult.Parse("X", "os.id=x\nkernel.release=6.1\nend=ok\n", DateTime.Now));
        Assert.Equal(1, lab.Results.Count);
        Assert.Equal("dev=sda", lab.Results[0].Experiments["dd"].Single());
        Assert.Equal("6.1", lab.WslKernel);
    }

    [Test]
    public static void 保存して読み戻せる()
    {
        var path = Path.Combine(Path.GetTempPath(), $"lbq_{Guid.NewGuid():N}.json");
        var lab = LabSnapshot.Bundled();
        lab.Save(path);
        var back = LabSnapshot.LoadOrBundled(path);
        File.Delete(path);
        Assert.False(back.IsBundled);
        Assert.Equal(lab.Results.Count, back.Results.Count);
        Assert.Equal(lab.Results[0].Values.Count, back.Results[0].Values.Count);
        Assert.True(LabSnapshot.LoadOrBundled(path + ".none").IsBundled);
    }
}

public static class ProbeParseTests
{
    private static ProbeResult Sample()
    {
        var text = string.Join('\n',
            "os.id=almalinux",
            "kernel.release=6.18.33.2-microsoft-standard-WSL2",
            "uptime=123.45",
            "dmesg=[    0.000000] Linux version 6.18|[    1.607273] hv_vmbus: Vmbus version:5.3|[    2.400000] scsi host0: storvsc_host_t|ただの行",
            "fw.efi=no",
            "fw.acpi=APIC DSDT FACP ",
            "fw.memmap=0x0-0x9ffff|System RAM;0xe0000-0xe0fff|Reserved;0x100000000-0x1ffffffff|System RAM;",
            "procs.early=5.65|1|0|systemd;5.79|2|1|init-systemd(Al;8.07|6|2|init;",
            "ns.net=net:[4026531833]",
            "ns.pid=pid:[4026532219]",
            "buses=acpi:14 pci:3 vmbus:47 xen:0 ",
            "vmbus=hv_sock|{a}|3;hv_sock|{b}|2;hv_storvsc|{c}|1;|{d}|1;",
            "pci=4328:00:00.0|0x1af4|0x105a|0x088000|virtio-pci;4816:00:00.0|0x1414|0x008e|0x030200|dxgkrnl;",
            "virtio=virtio0|0x0003|virtio_console;virtio1|0x001a|virtiofs;",
            "root.dev=/dev/sdd",
            "root.chain=sdd|block|;block||;0:0:0:3|scsi|sd;target0:0:0|scsi|;host0|scsi|;fd1d|vmbus|hv_storvsc;MSFT1000:00|acpi|;LNXSYSTM:00|acpi|;",
            "root.stat=3635 2164 554594 6814 9814 1479 132176 38240 0",
            "root.sched=[none] mq-deadline kyber ",
            "irq=526480|HVS:|Hyper-V stimer0 interrupts;32236|HYP:|Hypervisor callback interrupts;",
            "systemd=systemd 252 (252-67.el9)",
            "sd.time=Startup finished in 1.324s (userspace) ",
            "sd.chain=The time when unit became active or started is printed after the \"@\" character.;graphical.target @1.280s;multi-user.target @1.279s;zabbix-server.service @1.111s +165ms;postgresql.service @694ms +412ms;basic.target @661ms;",
            "sd.blame=18.348s dev-sdd.device;1min 2.5s slow.service;412ms postgresql.service;",
            "sd.units=target:31 service:67 ",
            "unit.nginx=MainPID=53|Requires=system.slice sysinit.target|Wants=network-online.target php-fpm.service|After=basic.target|",
            "mw.procs=48|1|postgres|/usr/bin/postgres -D /var/lib/pgsql/data;79|48|postgres|postgres: checkpointer;106|48|postgres|postgres: zabbix zabbix 127.0.0.1(48768) idle;53|1|root|nginx: master process /usr/sbin/nginx;54|53|nginx|nginx: worker process;",
            "listen=0.0.0.0:80|nginx:57;127.0.0.1:5433|;[::]:80|nginx:57;0.0.0.0:10051|zabbix_server:223;",
            "zbx.types=poller:5;history syncer:4;ha manager:1;",
            "end=ok");
        return ProbeResult.Parse("AlmaLinux-9", text, DateTime.Now);
    }

    [Test]
    public static void 起動の記録()
    {
        var r = Sample();
        Assert.True(r.IsComplete);
        Assert.Equal(4, r.BootLog.Count);
        Assert.Equal(-1.0, r.BootLog[3].Time);
        Assert.Equal(1.607273, r.LogTime("hv_vmbus"));
        Assert.Null(r.LogTime("存在しない"));
        Assert.False(r.HasEfi);
        Assert.Equal(3, r.AcpiTables.Count);
        Assert.Equal(3, r.MemoryMap.Count);
        Assert.Equal(0x100000000UL, r.MemoryMap[2].Start);
        Assert.Equal(0xA0000UL + 0x100000000UL, r.UsableRam);
        Assert.Equal(5.65, r.DistroStart);
        Assert.Equal(2, r.EarlyProcs[2].Ppid);
        Assert.Equal("4026531833", r.NetNs);
        Assert.Equal(123.45, r.Uptime);
    }

    [Test]
    public static void デバイス()
    {
        var r = Sample();
        Assert.Equal(0, r.Buses["xen"]);
        Assert.Equal(47, r.Buses["vmbus"]);
        Assert.Equal(7, r.VmbusCount);
        Assert.Equal("hv_sock", r.VmbusByDriver[0].Driver);
        Assert.Equal(5, r.VmbusByDriver[0].Count);
        Assert.True(r.VmbusByDriver.Any(v => v.Driver == "(なし)"));
        Assert.Equal("1af4", r.Pci[0].Vendor);
        Assert.Equal("virtio-fs", LabFacts.PciName(r.Pci[0]));
        Assert.Equal("GPU (dxgkrnl)", LabFacts.PciName(r.Pci[1]));
        Assert.Equal(26, r.Virtio[1].Type);
        Assert.Equal(7, r.RootChain.Count);
        Assert.Equal("sd", r.RootChain[1].Driver);
        Assert.Equal("sdd → sd → hv_storvsc → MSFT1000 → LNXSYSTM", LabFacts.ChainText(r.RootChain));
        Assert.Equal("none", r.IoScheduler);
        Assert.Equal((3635L, 554594L, 9814L, 132176L), ProbeResult.BlockStat(r["root.stat"]));
        Assert.Equal("HVS", r.Interrupts[0].Name);
        Assert.Equal(32236L, r.Interrupts[1].Count);
    }

    [Test]
    public static void 時間の読み方()
    {
        Assert.Equal(1.324, ProbeResult.ParseSpan("1.324s"));
        Assert.Equal(0.412, ProbeResult.ParseSpan("412ms"));
        Assert.Equal(62.5, ProbeResult.ParseSpan("1min 2.5s"));
        Assert.True(Math.Abs(ProbeResult.ParseSpan("151us")!.Value - 0.000151) < 1e-9);
        Assert.Null(ProbeResult.ParseSpan("abc"));
        Assert.Null(ProbeResult.ParseSpan(""));
    }

    [Test]
    public static void systemd()
    {
        var r = Sample();
        Assert.Equal("252", r.SystemdVersion);
        Assert.Equal(1.324, r.UserspaceSeconds);
        var chain = r.CriticalChain;
        Assert.Equal(5, chain.Count);
        Assert.Equal(0.694, chain[3].At);
        Assert.Equal(0.412, chain[3].Took);
        Assert.Equal("basic 0.66 秒 → postgresql +0.41 秒 → zabbix-server +0.17 秒 → multi-user 1.28 秒", LabFacts.ChainSummary(chain));
        Assert.Equal(62.5, r.Blame[1].Seconds);
        Assert.Equal(98, r.UnitTypes.Values.Sum());
        Assert.Equal("network-online.target php-fpm.service", r.Unit("nginx")["Wants"]);
        Assert.Equal("nginx", r.ActiveUnits.Single());
    }

    [Test]
    public static void ミドルウェア()
    {
        var r = Sample();
        Assert.Equal(48, r.Master("postgres")!.Pid);
        Assert.Equal(53, r.Master("nginx: master")!.Pid);
        Assert.Equal(2, r.ChildrenOf(48).Count);
        Assert.Equal(3, r.Listeners.Count);
        Assert.Equal("nginx:57", r.Listeners.Single(l => l.Port == 80).Owner);
        Assert.Equal("", r.Listeners.Single(l => l.Port == 5433).Owner);
        Assert.Equal(("history syncer", 4), r.ZabbixTypes[1]);
    }

    [Test]
    public static void 空でも例外にならない()
    {
        var r = new ProbeResult();
        Assert.False(r.IsComplete);
        Assert.Equal(0, r.BootLog.Count + r.MemoryMap.Count + r.EarlyProcs.Count + r.Pci.Count + r.RootChain.Count + r.CriticalChain.Count + r.Listeners.Count + r.MwProcs.Count);
        Assert.Null(r.DistroStart);
        Assert.Null(r.UserspaceSeconds);
        Assert.Equal("", r.IoScheduler);
    }
}

public static class ExperimentTests
{
    [Test]
    public static void PostgreSQLの接続()
    {
        var f = ExperimentReader.PgFork(["postmaster=48", "before=2", "child=79|48|postgres: checkpointer", "child=3696|48|postgres: postgres postgres [local] SELECT", "backend=3696|5432|16.15", "after=2"]);
        Assert.NotNull(f);
        Assert.True(f!.BackendIsChild);
        Assert.Equal(5432, f.Port);
        Assert.Null(ExperimentReader.PgFork(["error=psql がありません"]));
    }

    [Test]
    public static void ディスクを読む()
    {
        var d = ExperimentReader.Dd(["dev=sde", "stat0=100 0 1000 0 5 0 50 0", "irq0=HYP:10 HVS:100 ", "dd=33554432 bytes copied", "stat1=148 0 66536 0 5 0 50 0", "irq1=HYP:59 HVS:228 ", "ms=99"]);
        Assert.NotNull(d);
        Assert.Equal(48L, d!.Reads);
        Assert.Equal(65536L, d.Sectors);
        Assert.Equal(32.0, d.Megabytes);
        Assert.Equal(49L, d.Irq["HYP"]);
        Assert.Equal(99, d.Ms);
        Assert.Null(ExperimentReader.Dd(["error=見つかりません"]));
    }

    [Test]
    public static void udevとWebと順番()
    {
        var p = ExperimentReader.UdevProps(["prop=ID_BUS=scsi", "prop=DEVNAME=/dev/sde", "alias=hv_storvsc|vmbus:d963|hv_storvsc"]);
        Assert.Equal("scsi", p["ID_BUS"]);
        Assert.Equal("hv_storvsc", ExperimentReader.UdevAliases(["alias=hv_storvsc|vmbus:d963|hv_storvsc"]).Single().Resolved);
        var w = ExperimentReader.Web(["web=80|(このディストリからは見えない)|Server: nginx/1.20.1 code=200 time=0.012739 ", "web=3000|ruby3.3:451|code=200 time=0.05 "]);
        Assert.Equal("nginx/1.20.1", w[0].Server);
        Assert.Equal(200, w[0].Code);
        Assert.False(w[0].OwnerVisible);
        Assert.True(w[1].OwnerVisible);
        Assert.Equal(0.05, w[1].Seconds);
        var o = ExperimentReader.Order(["ev=8.881006|Reached target Basic System.", "ev=25.64|Finished systemd-udev-trigger.service - Coldplug All udev Devices."]);
        Assert.Equal("Reached target Basic System", o[0].Text);
        Assert.Equal("Finished systemd-udev-trigger.service", o[1].Text);
        Assert.Equal("basic 8.88", LabFacts.OrderSummary(o));
    }

    [Test]
    public static void 実験のスクリプトは読むだけ()
    {
        string[] bad = ["rm ", "mkfs", "> /", ">/etc", "systemctl start", "systemctl stop", "systemctl restart", "systemctl enable", "modprobe -r", "insmod", "of=/dev/sd", "drop_caches", "sysctl -w", "udevadm trigger"];
        foreach (var b in bad) Assert.False(ProbeScript.Probe.Contains(b, StringComparison.Ordinal), b);
        foreach (var e in ProbeScript.Experiments)
            foreach (var b in bad) Assert.False(e.Script.Contains(b, StringComparison.Ordinal), $"{e.Id}: {b}");
        Assert.True(ProbeScript.Experiments.Single(e => e.Id == "dd").Script.Contains("of=/dev/null"));
        Assert.True(ProbeScript.Probe.Contains("p end ok"));
    }

    [Test]
    public static void スクリプトはLF改行にそろえる()
    {
        Assert.Equal("a\nb\n", WslRunner.Normalize("a\r\nb\r\n\r\n"));
        // wsl -l -q は UTF-16 で返る (文字の間に \0 が挟まる)
        var raw = string.Concat("Ubuntu\r\nAlma\r\ndocker-desktop\r\n".Select(ch => ch + "\0"));
        var list = WslRunner.ParseList(raw);
        Assert.Equal(2, list.Count);
        Assert.Equal("Ubuntu", list[0]);
    }
}

public static class KnowledgeTests
{
    [Test]
    public static void 起動の鎖とターゲット()
    {
        Assert.Equal("UEFI", BootFacts.PhysicalChain[0].Stage);
        Assert.Equal("shim", BootFacts.PhysicalChain[1].Stage);
        Assert.Equal("sysinit.target", BootFacts.Targets[1].Target);
        Assert.Equal("graphical.target", BootFacts.Targets[^1].Target);
        Assert.Equal(new DateOnly(2026, 6, 27), BootFacts.UefiCa2011Expires);
    }

    [Test]
    public static void 機器の表()
    {
        Assert.Equal("virtio-fs", LabFacts.PciName(new PciDev("x", "1af4", "105a", "", "virtio-pci")));
        Assert.Equal("virtio コンソール", LabFacts.PciName(new PciDev("x", "1af4", "1043", "", "virtio-pci")));
        Assert.Equal("virtio ブロック (ディスク)", LabFacts.PciName(new PciDev("x", "1af4", "1042", "", "virtio-pci")));
        Assert.Equal("Intel 54d3", LabFacts.PciName(new PciDev("x", "8086", "54d3", "", "ahci")));
        Assert.True(BootFacts.VmbusDrivers.ContainsKey("hv_storvsc"));
        foreach (var t in new[] { "APIC", "DSDT", "FACP", "FACS", "SRAT", "OEM0" }) Assert.True(BootFacts.AcpiTables.ContainsKey(t), t);
    }
}

public static class ProgressTests
{
    [Test]
    public static void 採点と星と解放()
    {
        Assert.Equal(450, GameProgress.Score([1, 1, 1]));
        Assert.Equal(3, GameProgress.Stars(3, 3));
        var p = new GameProgress();
        Assert.False(p.IsUnlocked(2));
        p.Record(1, 300, 2);
        Assert.True(p.IsUnlocked(2));
    }

    [Test]
    public static void ドット絵はすべて読める()
    {
        foreach (var name in new[] { "penguin", "penguin2", "robot", "chip", "ram", "disk", "rom", "key", "bolt", "psu", "file", "tree", "gear", "box", "db", "star", "app", "person" })
            Assert.True(SpriteBank.All.ContainsKey(name), name);
        foreach (var s in SpriteBank.All.Values)
            Assert.True(s.Pixels.Any(p => p >= 0), s.Name);
    }
}
