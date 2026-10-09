using LinuxBootQuest.App.Engine;
using LinuxBootQuest.Core.Content;
using LinuxBootQuest.Core.Knowledge;
using LinuxBootQuest.Core.Lab;
using static LinuxBootQuest.Core.Pixel.Palette;

namespace LinuxBootQuest.App.Art;

/// <summary>ステージ 4〜6 (initramfs と PID 1・デバイスの木・udev とドライバー)。</summary>
public static partial class StageArt
{
    private static readonly int[] DistroColors = [Sky, Green, Orange, Pink, Lavender, Yellow];

    /*================================================================ ステージ 4 */

    private static void L4Initramfs(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Window(10, 22, 190, 92, Black, Yellow);
        c.Text("initramfs (仮のルート / メモリ上)", 16, 26, Yellow, FontSize.Small);
        string[] items = ["/init", "ディスクのドライバー", "LVM・暗号化の道具", "root=UUID=… を探す"];
        for (var i = 0; i < items.Length; i++)
        {
            if (t < i * 0.4) break;
            c.Text("・" + items[i], 20, 42 + i * 14, White, FontSize.Small);
        }
        c.Sprite("disk", 250, 40, 3);
        if (t > 1.8)
        {
            c.Arrow(202, 90, 246, 60, Green, 3, -(int)(t * 8));
            c.Text("本物のルートを mount", 220, 78, Green, FontSize.Small);
        }
        c.Text("作る道具: dracut (RHEL 系・Fedora・Ubuntu 25.10〜)", 8, 118, Silver, FontSize.Small);
        c.Text("　　　　  initramfs-tools (Debian・Ubuntu 25.04 まで)", 8, 129, Silver, FontSize.Small);
    }

    private static void L4Switch(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var p = Ease(P(t, 0.6, 1.4));
        c.Window(10, 30, 150, 60, Black, p >= 1 ? Slate : Yellow);
        c.Text("initramfs の /", 16, 36, p >= 1 ? Slate : Yellow, FontSize.Small);
        if (p >= 1) c.Text("(消える)", 16, 52, Slate, FontSize.Small);
        c.Arrow(162, 60, L(162, 218, p), 60, White);
        c.Label("switch_root", 162, 44, Black, White);
        c.Window(222, 30, 150, 60, Black, Green);
        c.Text("本物の /", 228, 36, Green, FontSize.Small);
        if (p >= 1)
        {
            c.Text("/sbin/init → systemd", 228, 52, White, FontSize.Small);
            Block(c, 228, 66, 138, 18, "PID 1 を引き継ぐ", Pink);
        }
        c.Text("出典: switch_root(8)", 8, 122, Slate, FontSize.Small);
    }

    private static void L4WslInit(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        Block(c, 120, 20, 144, 18, "VM の PID 1: WSL の init", Lavender);
        var ds = x.Done.ToList();
        for (var i = 0; i < ds.Count && i < 4; i++)
        {
            if (t < 0.5 + i * 0.4) break;
            var bx = 6 + i * 94;
            c.Line(192, 38, bx + 44, 56, Silver);
            var col = DistroColors[i % DistroColors.Length];
            c.Window(bx, 56, 88, 58, Black, col);
            c.Text(Short(ds[i].Distro, 13), bx + 4, 60, col, FontSize.Small);
            c.Text($"PID 1: {Short(ds[i].Pid1IsSystemd ? "systemd" : ds[i]["pid1.exe"], 8)}", bx + 4, 74, White, FontSize.Small);
            c.Text(ds[i].DistroStart is { } s ? $"{s:0.0} 秒" : "-", bx + 4, 88, Yellow, FontSize.Small);
            c.Text(ds[i].RootDev.Replace("/dev/", ""), bx + 4, 100, Silver, FontSize.Small);
        }
        if (ds.Count == 0) c.TextCenter("(未取得)", 192, 80, Orange);
        c.Text("秒 = VM の起動から PID 1 が生まれるまで (/proc/1/stat)", 8, 122, Silver, FontSize.Small);
        Tag(c, "実測", 342, 134, true);
    }

    private static void L4Ns(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var ds = x.Done.Take(5).ToList();
        c.Text("ディストリ", 8, 18, Yellow, FontSize.Small);
        c.Text("PID 名前空間", 140, 18, Yellow, FontSize.Small);
        c.Text("ネットワーク名前空間", 258, 18, Yellow, FontSize.Small);
        var pidColors = ds.Select(d => d.PidNs).Distinct().ToList();
        var netColors = ds.Select(d => d.NetNs).Distinct().ToList();
        for (var i = 0; i < ds.Count; i++)
        {
            if (t < i * 0.35) break;
            var y = 34 + i * 18;
            c.Text(Short(ds[i].Distro, 16), 8, y + 3, White, FontSize.Small);
            Block(c, 140, y, 110, 14, ds[i].PidNs, DistroColors[pidColors.IndexOf(ds[i].PidNs) % DistroColors.Length]);
            Block(c, 258, y, 110, 14, ds[i].NetNs, netColors.Count == 1 ? Peach : DistroColors[netColors.IndexOf(ds[i].NetNs) % DistroColors.Length]);
        }
        if (ds.Count == 0) c.TextCenter("(未取得)", 192, 70, Orange);
        c.Text("番号 = /proc/1/ns の inode。同じ番号なら同じ名前空間", 8, 128, Silver, FontSize.Small);
    }

    private static void L4Disk(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var ds = x.Done.ToList();
        var blocks = ds.OrderByDescending(r => r.Items("blocks").Count).FirstOrDefault()?.Items("blocks").Select(b => b.Split('|')).ToList() ?? [];
        Block(c, 10, 22, 170, 18, "SCSI (hv_storvsc の host0)", Lavender);
        for (var i = 0; i < blocks.Count && i < 8; i++)
        {
            if (t < i * 0.25) break;
            var y = 46 + i * 11;
            var name = blocks[i][0];
            long.TryParse(blocks[i].Length > 1 ? blocks[i][1] : "0", out var sectors);
            var owner = ds.FirstOrDefault(d => d.RootDev == "/dev/" + name);
            c.Line(30, y + 4, 40, y + 4, Silver);
            c.Text(name, 44, y, owner is null ? Silver : Yellow, FontSize.Small);
            c.Text(LabFacts.Gb(sectors * 512.0), 80, y, Silver, FontSize.Small);
            if (owner is not null) c.Text($"← {owner.Distro} のルート", 140, y, Green, FontSize.Small);
        }
        if (blocks.Count == 0) c.TextCenter("(未取得)", 192, 70, Orange);
        c.Line(30, 40, 30, 46 + Math.Max(0, Math.Min(blocks.Count, 8) - 1) * 11 + 4, Silver);
        Tag(c, "実測", 342, 22, true);
    }

    private static void L4NoSd(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var sd = x.Done.FirstOrDefault(r => r.Pid1IsSystemd);
        var nosd = x.Lab.NonSystemdPid1;
        void Col(ProbeResult? r, int bx, int col)
        {
            c.Window(bx, 18, 182, 112, Black, col);
            if (r is null) { c.Text("(該当なし)", bx + 6, 24, Slate, FontSize.Small); return; }
            c.Text(Short(r.Distro, 20), bx + 6, 22, col, FontSize.Small);
            var procs = r.EarlyProcs.Take(8).ToList();
            for (var i = 0; i < procs.Count; i++)
            {
                if (t < i * 0.2) break;
                c.Text($"{procs[i].Pid,4} {Short(procs[i].Name, 16)}", bx + 6, 36 + i * 11, procs[i].Pid == 1 ? Yellow : White, FontSize.Small);
            }
        }
        Col(sd, 6, Green);
        Col(nosd, 196, Orange);
        c.Text("起動のころのプロセス (PID 順)", 8, 134, Silver, FontSize.Small);
        Tag(c, "実測", 342, 134, true);
    }

    /*================================================================ ステージ 5 */

    private static void L5Sysfs(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("/sys/bus の中で機器のあるバス (数)", 8, 18, Yellow, FontSize.Small);
        var buses = x.M.Buses.Where(b => b.Value > 0).OrderByDescending(b => b.Value).Take(10).ToList();
        if (buses.Count == 0) { c.TextCenter("(未取得)", 192, 70, Orange); return; }
        var max = buses.Max(b => b.Value);
        for (var i = 0; i < buses.Count; i++)
        {
            var y = 32 + i * 10;
            var grow = Ease(P(t, i * 0.12, 0.6));
            c.Text(buses[i].Key, 10, y, buses[i].Key is "vmbus" or "pci" or "scsi" ? Green : White, FontSize.Small);
            c.Fill(110, y + 2, (int)(220 * grow * buses[i].Value / max) + 1, 7, buses[i].Key == "vmbus" ? Green : Sky);
            c.Text(buses[i].Value.ToString(), 336, y, White, FontSize.Small);
        }
        Tag(c, "実測", 342, 134, true);
    }

    private static void L5Vmbus(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var v = x.M.VmbusByDriver;
        c.Text($"VMBus の機器 {x.P("vmbus.count")} 個 (ドライバーごと)", 8, 18, Yellow, FontSize.Small);
        if (v.Count == 0) { c.TextCenter("(未取得)", 192, 70, Orange); return; }
        var max = v.Max(d => d.Count);
        for (var i = 0; i < v.Count && i < 9; i++)
        {
            if (t < i * 0.2) break;
            var y = 32 + i * 11;
            c.Text(v[i].Driver, 10, y, Green, FontSize.Small);
            c.Fill(84, y + 2, Math.Max(2, 90 * v[i].Count / max), 7, Sky);
            c.Text(v[i].Count.ToString(), 180, y, White, FontSize.Small);
            c.Text(BootFacts.VmbusDrivers.GetValueOrDefault(v[i].Driver, ""), 204, y, Silver, FontSize.Small);
        }
        Tag(c, "実測", 342, 134, true);
    }

    private static void L5Pci(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var pci = x.M.Pci;
        c.Text($"PCI の機器 {pci.Count} 個 (/sys/bus/pci)", 8, 18, Yellow, FontSize.Small);
        for (var i = 0; i < pci.Count && i < 5; i++)
        {
            if (t < i * 0.4) break;
            var y = 34 + i * 22;
            var d = pci[i];
            c.Text($"{d.Address}", 10, y, Silver, FontSize.Small);
            c.Text($"{d.Vendor}:{d.Device}", 96, y, d.Vendor == "1af4" ? Orange : Sky, FontSize.Small);
            c.Text(BootFacts.VendorOf(d.Vendor), 172, y, White, FontSize.Small);
            c.Label(LabFacts.PciName(d), 96, y + 10, Black, d.Driver == "dxgkrnl" ? Lavender : Green);
            c.Text(d.Driver, 290, y, Green, FontSize.Small);
        }
        if (pci.Count == 0) c.TextCenter("(未取得)", 192, 70, Orange);
        c.Text("virtio の機器番号 = 0x1040 + 種類 (26 = fs、3 = コンソール)", 8, 124, Silver, FontSize.Small);
        Tag(c, "実測", 342, 18, true);
    }

    private static void L5Chain(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var chain = x.M.RootChain;
        c.Text($"ルート ({x.P("rootdev")}) から根へ (sysfs のフォルダー)", 8, 18, Yellow, FontSize.Small);
        for (var i = 0; i < chain.Count && i < 9; i++)
        {
            if (t < i * 0.25) break;
            var y = 31 + i * 12;
            var n = chain[i];
            var col = n.Subsystem switch { "block" or "" when i == 0 => Orange, "scsi" => Yellow, "vmbus" => Green, "acpi" => Sky, _ => Silver };
            c.Fill(10, y, 160, 11, col);
            c.Text(Short(n.Name, 26), 13, y + 1, Black, FontSize.Small);
            c.Text(n.Subsystem.Length > 0 ? $"[{n.Subsystem}]" : "", 178, y + 1, Silver, FontSize.Small);
            c.Text(n.Driver, 240, y + 1, Yellow, FontSize.Small);
        }
        if (chain.Count == 0) c.TextCenter("(未取得)", 192, 70, Orange);
        Tag(c, "実測", 342, 18, true);
    }

    private static void L5Physical(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Window(4, 18, 186, 116, Black, Sky);
        c.Text("物理 PC (例)", 10, 22, Sky, FontSize.Small);
        Stack(c, [("NVMe SSD", Orange), ("nvme ドライバー", Yellow), ("PCIe ルートポート", Green), ("PCI ホストブリッジ", Sky), ("ACPI", Lavender)], 12, 36, 170, 15, 4);
        c.Window(194, 18, 186, 116, Black, Lavender);
        c.Text("この VM", 200, 22, Lavender, FontSize.Small);
        var drv = x.M.RootChain.FirstOrDefault(n => n.Subsystem == "vmbus")?.Driver;
        Stack(c, [($"{x.P("rootdev").Replace("/dev/", "")} (VHDX)", Orange), ("sd (SCSI ディスク)", Yellow), ($"{(string.IsNullOrEmpty(drv) ? "hv_storvsc" : drv)} (VMBus)", Green), ("MSFT1000 (VMBus の根)", Sky), ("ACPI", Lavender)], 202, 36, 170, 15, 4);
        if (t > 1) Tag(c, "実測", 342, 22, true);
    }

    private static void L5Irq(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var irq = x.M.Interrupts.Take(8).ToList();
        c.Text("/proc/interrupts (起動からの合計・多い順・棒は対数)", 8, 18, Yellow, FontSize.Small);
        if (irq.Count == 0) { c.TextCenter("(未取得)", 192, 70, Orange); return; }
        var max = Math.Log10(Math.Max(10, irq.Max(i => i.Count)));
        for (var i = 0; i < irq.Count; i++)
        {
            var y = 32 + i * 12;
            var grow = Ease(P(t, i * 0.15, 0.6));
            var w = irq[i].Count <= 0 ? 1 : (int)(120 * grow * Math.Log10(irq[i].Count + 1) / max) + 1;
            c.Text(irq[i].Name, 10, y, irq[i].Name == "HYP" ? Green : White, FontSize.Small);
            c.Fill(44, y + 2, w, 8, irq[i].Name == "HYP" ? Green : Sky);
            c.Text(irq[i].Count.ToString("N0"), 170, y, White, FontSize.Small);
            c.Text(Short(irq[i].What.Replace(" interrupts", ""), 20), 230, y, Silver, FontSize.Small);
        }
        Tag(c, "実測", 342, 128, true);
    }

    /*================================================================ ステージ 6 */

    private static void L6Modalias(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var alias = x.M["storvsc.modalias"];
        c.Text("機器の名札 (modalias)", 8, 18, Yellow, FontSize.Small);
        c.Label(alias.Length > 0 ? alias : "(未取得)", 8, 32, Black, Orange);
        c.Window(8, 52, 250, 70, Black, Silver);
        c.Text("modules.alias (名札 → ドライバーの表)", 14, 56, Silver, FontSize.Small);
        string[] rows = ["vmbus:dc745052…  → hv_balloon", "vmbus:635161f8…  → hv_netvsc", "vmbus:d96361ba…  → hv_storvsc", "pci:v00001AF4d…  → virtio_pci"];
        var hit = (int)(t * 1.5) % 6;
        for (var i = 0; i < rows.Length; i++)
        {
            var on = i == 2 && t > 2;
            if (on) c.Fill(12, 69 + i * 12, 242, 11, Green);
            c.Text(rows[i], 16, 70 + i * 12, on ? Black : (hit == i ? Yellow : White), FontSize.Small);
        }
        if (t > 2.4)
        {
            c.Arrow(260, 96, 290, 96, Green);
            Block(c, 292, 86, 84, 20, "hv_storvsc", Green);
        }
        Tag(c, "名札は実測", 290, 18, true);
    }

    private static void L6Builtin(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Window(4, 18, 220, 116, Black, Green);
        c.Text($"組み込み (=y)  modules.builtin {x.M.BuiltinCount} 行", 10, 22, Green, FontSize.Small);
        var hv = x.M.BuiltinHv;
        var px = 10;
        var py = 36;
        for (var i = 0; i < hv.Count; i++)
        {
            if (t < i * 0.12) break;
            var w = PixelCanvas.Measure(hv[i], FontSize.Small) + 6;
            if (px + w > 220) { px = 10; py += 14; }
            if (py > 116) break;
            c.Label(hv[i], px, py, Black, hv[i].StartsWith("hv_", StringComparison.Ordinal) ? Green : Sky);
            px += w + 3;
        }
        c.Window(228, 18, 152, 116, Black, Yellow);
        c.Text($"モジュール (lsmod) {x.M.Modules.Count} 個", 234, 22, Yellow, FontSize.Small);
        var mods = x.M.Modules;
        for (var i = 0; i < mods.Count && i < 9; i++) c.Text(mods[i], 236, 36 + i * 10, White, FontSize.Small);
        Tag(c, "実測", 342, 134, true);
    }

    private static void L6Uevent(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Block(c, 10, 30, 90, 22, "カーネル", Yellow, Black, Black, FontSize.Normal);
        Gear(c, 170, 28, t, 2, "6d");
        c.Text("udev", 176, 56, Lavender, FontSize.Small);
        var k = Loop(t, 4);
        if (k < 1.5) Packet(c, 100, 41, 166, 41, k / 1.5, Orange, 6);
        c.Label("uevent: add …/block/sde", 40, 70, Black, Orange);
        c.Sprite("file", 240, 24, 1);
        c.Text("規則 (rules.d)", 256, 26, Silver, FontSize.Small);
        if (k > 1.5)
        {
            c.Arrow(206, 44, 260, 90, Lavender);
            c.Window(230, 90, 146, 40, Black, Lavender);
            c.Text("/dev/sde", 236, 94, White, FontSize.Small);
            c.Text("/dev/disk/by-path/…", 236, 106, Silver, FontSize.Small);
            c.Text("/dev/disk/by-uuid/…", 236, 117, Silver, FontSize.Small);
        }
        c.Text("出典: udev(7)", 8, 128, Slate, FontSize.Small);
    }

    private static void L6Coldplug(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var (from, lines) = x.Facts.Exp("order", x.Facts.UdevHost);
        var ev = ExperimentReader.Order(lines);
        c.Text($"{from?.Distro ?? "-"} の起動の記録 (journalctl, 秒)", 8, 18, Yellow, FontSize.Small);
        if (ev.Count == 0) { c.TextCenter("(未取得)", 192, 70, Orange); return; }
        var idx = Math.Max(0, ev.ToList().FindIndex(e => e.Text.Contains("udev-trigger", StringComparison.Ordinal) || e.Text.Contains("Coldplug", StringComparison.OrdinalIgnoreCase)) - 4);
        for (var i = 0; i < 9 && idx + i < ev.Count; i++)
        {
            if (t < i * 0.2) break;
            var e = ev[idx + i];
            var hot = e.Text.Contains("udev", StringComparison.OrdinalIgnoreCase);
            c.Text($"{e.Time,8:0.000}", 10, 32 + i * 11, Green, FontSize.Small);
            c.Text(Short(e.Text, 46), 64, 32 + i * 11, hot ? Yellow : White, FontSize.Small);
        }
        Tag(c, "実測", 342, 134, true);
    }

    private static void L6Props(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var (from, lines) = x.Facts.Exp("udev", x.Facts.UdevHost);
        var props = ExperimentReader.UdevProps(lines);
        c.Text($"udevadm info (ルートのディスク / {from?.Distro ?? "-"})", 8, 18, Yellow, FontSize.Small);
        var keys = new[] { "DEVNAME", "SUBSYSTEM", "DEVTYPE", "MAJOR", "MINOR", "ID_BUS", "ID_MODEL", "ID_PATH", "ID_FS_TYPE" }.Where(props.ContainsKey).ToList();
        for (var i = 0; i < keys.Count; i++)
        {
            if (t < i * 0.2) break;
            c.Text(keys[i], 10, 32 + i * 11, Sky, FontSize.Small);
            c.Text(Short(props[keys[i]], 40), 110, 32 + i * 11, White, FontSize.Small);
        }
        if (keys.Count == 0) c.TextCenter("(未取得)", 192, 70, Orange);
        Tag(c, "実測", 342, 134, true);
    }

    private static void L6NoUdev(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("ディストリ", 10, 18, Yellow, FontSize.Small);
        c.Text("udevd", 160, 18, Yellow, FontSize.Small);
        c.Text("udev の記録", 240, 18, Yellow, FontSize.Small);
        var ds = x.Done.Take(6).ToList();
        for (var i = 0; i < ds.Count; i++)
        {
            if (t < i * 0.3) break;
            var y = 34 + i * 14;
            c.Text(Short(ds[i].Distro, 18), 10, y, White, FontSize.Small);
            if (ds[i].UdevRunning) { Check(c, 160, y + 1); c.Text("動作中", 172, y, Green, FontSize.Small); }
            else { Cross(c, 160, y + 1, 6, Red); c.Text("なし", 172, y, Orange, FontSize.Small); }
            c.Text($"{ds[i].UdevDb} 件", 240, y, White, FontSize.Small);
        }
        if (ds.Count == 0) c.TextCenter("(未取得)", 192, 70, Orange);
        c.Text($"/run/udev/data の件数。/dev は {x.M["dev.fs"]} (カーネルが入口を作る)", 10, 128, Silver, FontSize.Small);
    }
}
