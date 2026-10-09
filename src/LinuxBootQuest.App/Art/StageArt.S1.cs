using System.Globalization;
using LinuxBootQuest.App.Engine;
using LinuxBootQuest.Core.Content;
using LinuxBootQuest.Core.Knowledge;
using static LinuxBootQuest.Core.Pixel.Palette;

namespace LinuxBootQuest.App.Art;

/// <summary>ステージ 1〜3 (電源と UEFI・ブートローダー・カーネルの目覚め)。</summary>
public static partial class StageArt
{
    private static string Sec(double v) => v.ToString(v >= 10 ? "0.0" : "0.000", CultureInfo.InvariantCulture);

    /*================================================================ ステージ 1 */

    private static void L1Power(PixelCanvas c, double t, ArtContext x)
    {
        Board(c, t);
        c.Sprite("psu", 12, 30, 3);
        c.Text("電源ユニット", 12, 58, White, FontSize.Small);
        Chain(c, [("ボタン", Sky), ("PS_ON#", Orange), ("PWR_OK", Green), ("リセット解除", Yellow)], 10, 78, 80, 12, t, 0.6);
        c.Sprite("chip", 300, 26, 3);
        if (t > 2.6)
        {
            c.Label("0xFFFFFFF0", 286, 60, Black, Yellow);
            c.Sprite("rom", 300, 100, 2);
            c.Arrow(320, 72, 320, 98, Yellow);
            c.Text("UEFI (フラッシュ ROM)", 230, 126, White, FontSize.Small);
        }
        c.Text("ここまでは Windows 編と同じ", 10, 108, Silver, FontSize.Small);
    }

    private static void L1Uefi(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var phases = BootFacts.UefiPhases.Take(5).Select(p => (p.Name, Green)).ToList();
        Chain(c, phases, 8, 24, 62, 12, t, 0.4);
        for (var i = 0; i < 5; i++)
            c.TextCenter(Short(BootFacts.UefiPhases[i].Role, 6), 8 + i * 74 + 31, 46, Silver, FontSize.Small);
        if (t > 2.2)
        {
            Block(c, 40, 68, 130, 20, "ACPI 表 (機器の構成)", Yellow);
            Block(c, 40, 94, 130, 20, "メモリ地図 (e820)", Sky);
            c.Arrow(172, 78, 250, 90, White);
            c.Arrow(172, 104, 250, 94, White);
            Block(c, 252, 80, 110, 24, "OS (カーネル) へ", Peach, Black, Black, FontSize.Normal);
        }
        c.Text("出典: TianoCore EDK II / UEFI 2.10", 8, 124, Slate, FontSize.Small);
    }

    private static void L1Esp(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Sprite("disk", 14, 30, 3);
        c.Text("ESP (FAT32)", 10, 62, White, FontSize.Small);
        c.Window(96, 22, 200, 76, Black, Green);
        string[] tree = [@"\EFI", @"  \ubuntu", @"    shimx64.efi", @"    grubx64.efi", @"    grub.cfg", @"  \BOOT\BOOTX64.EFI"];
        for (var i = 0; i < tree.Length; i++)
        {
            if (t < i * 0.25) break;
            c.Text(tree[i], 104, 27 + i * 11, i == 2 ? Yellow : White, FontSize.Small);
        }
        c.Sprite("rom", 312, 30, 2);
        c.Text("UEFI", 316, 50, Green, FontSize.Small);
        if (t > 1.8)
        {
            c.Arrow(310, 40, 210, 52, Green, 3, -(int)(t * 8));
            c.Sprite("key", 330, 70, 2);
            c.Text("署名を確認", 300, 92, Yellow, FontSize.Small);
        }
        c.Text("※ 例は Ubuntu。フォルダー名はディストリごとに違う", 10, 112, Silver, FontSize.Small);
    }

    private static void L1Wsl(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Window(6, 18, 182, 100, Black, Sky);
        c.Text("物理 PC", 12, 22, Sky, FontSize.Small);
        Stack(c, [("UEFI", Green), ("shim → GRUB", Sky), ("カーネル + initramfs", Yellow)], 16, 38, 162, 18, 6);
        c.Window(196, 18, 182, 100, Black, Lavender);
        c.Text("WSL2", 202, 22, Lavender, FontSize.Small);
        Stack(c, [("Windows (wslservice)", Sky), ("Hyper-V の軽量 VM", Lavender)], 206, 38, 162, 18, 6);
        var p = Ease(P(t, 0.6, 1.2));
        Block(c, 206, L(38, 86, p), 162, 18, "カーネル + initrd (直接)", Yellow);
        if (t > 2) Cross(c, 360, 92, 7, Red);
        c.Text($"この VM: /sys/firmware/efi が{(x.M.HasEfi ? "ある" : "無い")}・DMI {x.P("dmi")}", 8, 124, White, FontSize.Small);
        Tag(c, "実測", 342, 124, true);
    }

    private static void L1Acpi(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("この VM の ACPI 表 (/sys/firmware/acpi/tables)", 8, 18, Yellow, FontSize.Small);
        var tables = x.M.AcpiTables;
        for (var i = 0; i < tables.Count && i < 8; i++)
        {
            if (t < i * 0.3) break;
            var y = 34 + i * 13;
            c.Label(tables[i], 12, y, Black, i % 2 == 0 ? Yellow : Peach);
            c.Text(BootFacts.AcpiTables.GetValueOrDefault(tables[i], ""), 60, y + 1, White, FontSize.Small);
        }
        if (tables.Count == 0) c.TextCenter("(未取得)", 192, 70, Orange);
        var log = x.M.BootLog.FirstOrDefault(l => l.Text.StartsWith("ACPI: FACP", StringComparison.Ordinal)).Text;
        if (log is not null) c.Text(Short(log, 60), 8, 122, Silver, FontSize.Small);
        Tag(c, "実測", 342, 18, true);
    }

    private static void L1Memmap(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var map = x.M.MemoryMap;
        c.Text("ファームウェアが渡したメモリ地図 (/sys/firmware/memmap)", 8, 18, Yellow, FontSize.Small);
        if (map.Count == 0) { c.TextCenter("(未取得)", 192, 70, Orange); return; }
        var max = (double)map.Max(m => m.End);
        var shown = Math.Min(map.Count, (int)(t / 0.3) + 1);
        // 小さい区画も見えるように、幅は最低 6 ピクセル
        var x0 = 10;
        for (var i = 0; i < shown; i++)
        {
            var m = map[i];
            var w = Math.Max(6, (int)(360 * (m.End - m.Start + 1) / max));
            var col = m.Type switch { "System RAM" => Green, "Reserved" => Slate, _ => Yellow };
            c.Fill(x0, 34, Math.Min(w, 374 - x0), 16, col);
            c.Rect(x0, 34, Math.Min(w, 374 - x0), 16, Black);
            x0 += w;
            if (x0 > 370) break;
        }
        for (var i = 0; i < shown && i < 7; i++)
        {
            var m = map[i];
            var kind = m.Type switch { "System RAM" => "使える RAM", "Reserved" => "予約", "ACPI Tables" => "ACPI 表", _ => m.Type };
            c.Text($"0x{m.Start:X9} - 0x{m.End:X9}", 12, 58 + i * 11, Sky, FontSize.Small);
            c.Text(kind, 200, 58 + i * 11, m.Type == "System RAM" ? Green : White, FontSize.Small);
        }
        c.Text($"使える RAM の合計 {x.P("memmap.ram")}", 12, 124, White, FontSize.Small);
        Tag(c, "実測", 342, 124, true);
    }

    /*================================================================ ステージ 2 */

    private static void L2Shim(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Window(10, 24, 120, 70, Black, Green);
        c.Text("UEFI の db", 16, 28, Green, FontSize.Small);
        c.Sprite("key", 20, 46, 2);
        c.Text("Microsoft の鍵", 50, 50, White, FontSize.Small);
        c.Sprite("file", 196, 40, 2);
        c.Text("shimx64.efi", 182, 70, Yellow, FontSize.Small);
        c.Text("Microsoft が署名", 168, 82, Silver, FontSize.Small);
        if (t > 1) { c.Arrow(132, 56, 190, 56, Green, 3, -(int)(t * 8)); if (t > 1.8) Check(c, 220, 30); }
        c.Sprite("file", 312, 40, 2);
        c.Text("grubx64.efi", 296, 70, Sky, FontSize.Small);
        if (t > 2.4) { c.Arrow(226, 56, 306, 56, Sky, 3, -(int)(t * 8)); c.Text("ディストリの鍵で確認", 220, 98, Sky, FontSize.Small); }
        c.Text("db に無い鍵で署名した GRUB は、そのままでは起動できない", 10, 122, White, FontSize.Small);
    }

    private static void L2Chain(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var chain = BootFacts.PhysicalChain;
        for (var i = 0; i < chain.Count; i++)
        {
            var y = 22 + i * 24;
            var lit = t > i * 0.6;
            Block(c, 20, y, 90, 18, chain[i].Stage, lit ? (i == 0 ? Green : i == 1 ? Yellow : i == 2 ? Sky : i == 3 ? Orange : Lavender) : Slate);
            c.Text(Short(chain[i].File, 16), 118, y + 4, lit ? White : Slate, FontSize.Small);
            if (i > 0)
            {
                c.Arrow(65, y - 6, 65, y - 1, lit ? White : Slate);
                if (lit) c.Text(chain[i].CheckedBy, 214, y + 4, i == 4 ? Orange : Green, FontSize.Small);
            }
        }
        c.Text("確かめる鍵", 214, 14, Silver, FontSize.Small);
    }

    private static void L2Grub(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Window(8, 20, 180, 72, Black, White);
        c.Text("GNU GRUB", 60, 23, White, FontSize.Small);
        string[] menu = ["Ubuntu", "Advanced options for Ubuntu", "UEFI Firmware Settings"];
        var sel = (int)(t * 0.7) % 2 == 0 ? 0 : 0;
        for (var i = 0; i < menu.Length; i++)
        {
            if (i == sel) c.Fill(12, 38 + i * 14, 172, 12, White);
            c.Text(Short(menu[i], 28), 16, 39 + i * 14, i == sel ? Black : White, FontSize.Small);
        }
        c.Sprite("ram", 270, 26, 3);
        c.Text("メモリ", 284, 52, White, FontSize.Small);
        var p = P(t, 1, 1.4);
        c.Sprite("file", L(200, 266, p), L(70, 34, p), 1);
        c.Sprite("file", L(220, 300, p), L(70, 34, p), 1);
        c.Text("vmlinuz", 196, 80, Yellow, FontSize.Small);
        c.Text("initrd.img", 246, 80, Yellow, FontSize.Small);
        if (t > 2.6)
        {
            c.Text("linux /vmlinuz root=UUID=… ro quiet", 8, 104, Green, FontSize.Small);
            c.Text("initrd /initrd.img", 8, 116, Green, FontSize.Small);
        }
        c.Text("※ grub.cfg の書き方の例", 230, 134, Slate, FontSize.Small);
    }

    private static void L2Stub(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        (string Label, (string, int)[] Steps)[] routes =
        [
            ("GRUB", [("UEFI", Green), ("shim", Yellow), ("GRUB", Sky), ("カーネル", Orange)]),
            ("EFI stub", [("UEFI", Green), ("カーネル (EFI プログラム)", Orange)]),
            ("UKI", [("UEFI", Green), ("systemd-boot", Pink), ("UKI (カーネル+initrd+cmdline)", Orange)]),
        ];
        for (var r = 0; r < routes.Length; r++)
        {
            var y = 26 + r * 36;
            c.Text(routes[r].Label, 8, y + 4, White, FontSize.Small);
            var steps = routes[r].Steps;
            var w = steps.Length switch { 4 => 66, 3 => 96, _ => 140 };
            Chain(c, steps, 60, y, w, 8, t - r * 0.6, 0.35);
        }
        c.Text("出典: GRUB マニュアル / カーネル文書 efi-stub / UAPI の UKI 仕様", 8, 132, Slate, FontSize.Small);
    }

    private static void L2Cert(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Fill(20, 70, 344, 3, Silver);
        (string Label, int X, int Color)[] marks = [("2011 年 CA", 30, Green), ("2026-06-27 期限", 200, Red), ("2023 年 CA", 320, Sky)];
        for (var i = 0; i < marks.Length; i++)
        {
            if (t < i * 0.8) break;
            c.Fill(marks[i].X, 62, 3, 18, marks[i].Color);
            c.TextCenter(marks[i].Label, marks[i].X, 84, marks[i].Color, FontSize.Small);
        }
        c.Sprite("file", 22, 34, 1);
        c.Text("2011 年 CA で署名した shim", 36, 36, White, FontSize.Small);
        if (t > 1.6) Cross(c, 196, 38, 7, Red);
        if (t > 2.4) { c.Sprite("file", 280, 34, 1); c.Text("新しい shim", 294, 36, Sky, FontSize.Small); }
        c.Text("db に 2023 年の CA が入った PC でないと新しい shim は確かめられない", 8, 106, White, FontSize.Small);
        c.Text($"出典: Microsoft KB (期限 {BootFacts.UefiCa2011Expires:yyyy-MM-dd})", 8, 122, Slate, FontSize.Small);
    }

    private static void L2Cmdline(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("この VM のカーネルコマンドライン (/proc/cmdline)", 8, 18, Yellow, FontSize.Small);
        var tokens = x.M["kernel.cmdline"].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var px = 10;
        var py = 34;
        for (var i = 0; i < tokens.Length; i++)
        {
            if (t < i * 0.25) break;
            var w = PixelCanvas.Measure(tokens[i], FontSize.Small) + 8;
            if (px + w > 374) { px = 10; py += 16; }
            var col = tokens[i].StartsWith("WSL", StringComparison.Ordinal) ? Lavender : tokens[i].StartsWith("initrd", StringComparison.Ordinal) ? Yellow : tokens[i].StartsWith("nr_cpus", StringComparison.Ordinal) ? Green : Sky;
            Block(c, px, py, w, 13, tokens[i], col);
            px += w + 4;
        }
        if (tokens.Length == 0) c.TextCenter("(未取得)", 192, 70, Orange);
        c.Text("黄 = initrd の場所   紫 = WSL 独自   緑 = CPU の数", 8, 112, Silver, FontSize.Small);
        Tag(c, "実測", 342, 128, true);
    }

    /*================================================================ ステージ 3 */

    /// <summary>dmesg を黒い端末に流す。</summary>
    private static void Terminal(PixelCanvas c, IReadOnlyList<(double Time, string Text)> lines, int y0, int rows, double t, int first = 0)
    {
        c.Window(4, y0, 376, rows * 10 + 8, Black, Silver);
        for (var i = 0; i < rows && first + i < lines.Count; i++)
        {
            if (t < i * 0.2) break;
            var (time, text) = lines[first + i];
            var ts = time >= 0 ? $"[{time,9:0.000000}]" : "";
            c.Text(ts.Replace(" ", ""), 8, y0 + 4 + i * 10, Green, FontSize.Small);
            c.Text(PixelCanvas.Ellipsis(text, 296, FontSize.Small), 76, y0 + 4 + i * 10, White, FontSize.Small);
        }
    }

    private static void L3Start(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var log = x.M.BootLog;
        if (log.Count == 0) { Grid(c, Navy, Black); c.TextCenter("dmesg: (未取得)", 192, 70, Orange); return; }
        Terminal(c, log, 18, 8, t);
        c.Text($"カーネル {x.P("kernel")}", 8, 112, Yellow, FontSize.Small);
        Tag(c, "実測 (dmesg)", 300, 128, true);
    }

    private static void L3Hyperv(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Block(c, 60, 116, 260, 20, "この PC (Windows)", Sky, Black, Black, FontSize.Normal);
        Block(c, 60, 94, 260, 20, "Hyper-V (ハイパーバイザー)", Lavender, Black, Black, FontSize.Normal);
        c.Window(90, 24, 200, 66, Black, Yellow);
        c.Sprite("penguin", 108, 36, 3);
        c.Text("Linux カーネル", 160, 34, Yellow, FontSize.Small);
        if (t > 1)
        {
            c.Text("Hypervisor detected:", 160, 50, White, FontSize.Small);
            c.Text("Microsoft Hyper-V", 160, 61, Green, FontSize.Small);
        }
        if (t > 2) c.Text($"Host Build {x.P("hostbuild")}", 160, 74, Silver, FontSize.Small);
        Tag(c, "実測", 342, 24, true);
    }

    private static void L3Acpi(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        int.TryParse(x.M["cpu.count"], out var n);
        for (var i = 0; i < Math.Min(n, 8); i++)
        {
            if (t < i * 0.3) break;
            c.Sprite("chip", 14 + i * 34, 26, 2);
            c.TextCenter($"CPU{i}", 14 + i * 34 + 12, 52, Green, FontSize.Small);
        }
        if (n == 0) c.Text("CPU: (未取得)", 14, 30, Orange, FontSize.Small);
        c.Text(Short(x.M["cpu.model"], 30), 200, 30, White, FontSize.Small);
        c.Sprite("ram", 14, 74, 3);
        c.Text($"メモリ {x.P("mem")}", 70, 80, White, FontSize.Small);
        c.Text($"ACPI 表 {x.P("acpi")}", 14, 108, Yellow, FontSize.Small);
        c.Text($"DMI (SMBIOS): {x.P("dmi")}", 14, 122, x.P("dmi") == "無い" ? Orange : White, FontSize.Small);
        Tag(c, "実測", 342, 128, true);
    }

    private static readonly (string Key, string Label)[] Milestones =
    [
        ("Linux version", "起床"), ("Hypervisor detected", "Hyper-V"), ("ACPI: RSDP", "ACPI"), ("smpboot: Total", "CPU 全部"),
        ("hv_vmbus: Vmbus version", "VMBus"), ("scsi host0", "SCSI"), ("Freeing unused kernel", "初期化終わり"), ("Run /init", "/init"),
    ];

    private static void L3Buses(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var pts = Milestones.Select(m => (m.Label, Time: x.M.LogTime(m.Key))).Where(p => p.Time is not null).Select(p => (p.Label, T: p.Time!.Value)).ToList();
        c.Text("dmesg の主な出来事 (起動からの秒)", 8, 18, Yellow, FontSize.Small);
        if (pts.Count == 0) { c.TextCenter("(未取得)", 192, 70, Orange); return; }
        var max = Math.Max(1, pts.Max(p => p.T)) * 1.08;
        c.Fill(10, 120, 364, 2, Silver);
        for (var i = 0; i < pts.Count; i++)
        {
            if (t < i * 0.3) break;
            var px = 10 + (int)(364 * pts[i].T / max);
            var y = 32 + i * 11;
            c.Line(px, y + 6, px, 119, Slate);
            var label = $"{pts[i].Label} {pts[i].T:0.00}";
            c.Label(label, Math.Min(px, 376 - PixelCanvas.Measure(label, FontSize.Small) - 4), y, Black, pts[i].Label is "VMBus" or "SCSI" ? Green : Sky);
        }
        c.Text("0", 10, 124, Silver, FontSize.Small);
        c.Text($"{max / 1.08:0.0} 秒", 340, 124, Silver, FontSize.Small);
        Tag(c, "実測", 342, 18, true);
    }

    private static void L3Timeline(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var log = x.M.BootLog;
        if (log.Count == 0) { Grid(c, Navy, Black); c.TextCenter("dmesg: (未取得)", 192, 70, Orange); return; }
        var first = Math.Min(Math.Max(0, log.Count - 10), (int)(t * 2));
        Terminal(c, log, 18, 10, 99, first);
        c.Text($"全部で {x.P("dmesg.count")} 行 (うち主な行だけ表示)", 8, 128, Silver, FontSize.Small);
        Tag(c, "実測", 342, 128, true);
    }

    private static void L3Init(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Block(c, 20, 30, 120, 24, "カーネル", Yellow, Black, Black, FontSize.Normal);
        var p = Ease(P(t, 0.5, 1));
        c.Arrow(140, 42, L(140, 220, p), 42, White);
        if (p >= 1)
        {
            Block(c, 222, 30, 140, 24, "/init (PID 1)", Green, Black, Black, FontSize.Normal);
            c.Text("ユーザー空間の最初のプロセス", 222, 58, White, FontSize.Small);
        }
        if (t > 2)
        {
            Block(c, 20, 80, 120, 18, "kthreadd (PID 2)", Lavender);
            c.Text("カーネルの中の仕事係の親", 20, 102, Silver, FontSize.Small);
        }
        var run = x.M.LogTime("Run /init") ?? x.M.LogTime("Freeing unused kernel");
        c.Text(run is { } r ? $"この VM: 初期化の終わり {Sec(r)} 秒" : "この VM: (記録なし)", 186, 84, Sky, FontSize.Small);
        c.Text("物理 PC: initramfs の /init", 186, 100, Silver, FontSize.Small);
        c.Text("→ switch_root → systemd", 186, 112, Silver, FontSize.Small);
    }
}
