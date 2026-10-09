using LinuxBootQuest.App.Engine;
using LinuxBootQuest.Core.Content;
using LinuxBootQuest.Core.Knowledge;
using LinuxBootQuest.Core.Lab;
using static LinuxBootQuest.Core.Pixel.Palette;

namespace LinuxBootQuest.App.Art;

/// <summary>ステージ 7〜10 (I/O の旅・systemd・ミドルウェア・アプリと網)。</summary>
public static partial class StageArt
{
    /*================================================================ ステージ 7 */

    private static void L7Read(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        (string, int)[] layers =
        [
            ("アプリ: read()", Green), ("システムコール", Orange), ("VFS", Yellow), ("ページキャッシュ", Peach), ("ext4", Yellow),
            ("ブロック層 (blk-mq)", Sky), ("sd (SCSI ディスク)", Sky), ("hv_storvsc", Green), ("VMBus → Windows", Lavender),
        ];
        for (var i = 0; i < layers.Length; i++) Block(c, 60, 18 + i * 14, 200, 12, layers[i].Item1, layers[i].Item2);
        var k = Loop(t, 4.5) / 4.5;
        var y = 18 + (int)(k * (layers.Length - 1) * 14);
        c.Fill(266, y + 3, 6, 6, Yellow);
        c.Rect(265, y + 2, 8, 8, Black);
        c.Text("ユーザー空間", 280, 22, Green, FontSize.Small);
        c.Line(276, 46, 380, 46, Orange, 2);
        c.Text("カーネル", 280, 50, Yellow, FontSize.Small);
        c.Text("キャッシュに有れば", 280, 70, Peach, FontSize.Small);
        c.Text("ここで返る", 280, 81, Peach, FontSize.Small);
    }

    private static void L7Block(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        c.Text("要求", 8, 22, White, FontSize.Small);
        for (var i = 0; i < 5; i++)
        {
            var p = P(t, i * 0.4, 1.2);
            var bx = L(8 + i * 14, 150, p);
            if (p < 1) c.Fill(bx, 36 + (i % 3) * 8, 10, 6, Orange);
        }
        Block(c, 150, 30, 90, 30, $"blk-mq", Sky, Black, Black, FontSize.Normal);
        c.Text($"スケジューラ: {x.P("sched")}", 150, 64, Yellow, FontSize.Small);
        c.Arrow(240, 45, 280, 45, White);
        Block(c, 282, 34, 94, 22, "sd → hv_storvsc", Green);
        c.Text($"選べる方式: {Short(x.M["root.sched"], 30)}", 8, 96, Silver, FontSize.Small);
        c.Text("none = 並べ替えずにそのまま渡す (速い機器向け)", 8, 110, White, FontSize.Small);
        Tag(c, "実測", 342, 128, true);
    }

    private static void L7Host(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Window(6, 20, 150, 100, Black, Lavender);
        c.Text("Linux の VM", 12, 24, Lavender, FontSize.Small);
        c.Sprite("penguin", 20, 40, 2);
        Block(c, 60, 46, 88, 18, "hv_storvsc", Green);
        c.Window(226, 20, 152, 100, Black, Sky);
        c.Text("Windows (ホスト)", 232, 24, Sky, FontSize.Small);
        c.Sprite("file", 240, 44, 2);
        c.Text("ext4.vhdx", 264, 50, White, FontSize.Small);
        c.Sprite("disk", 250, 80, 2);
        c.Text("この PC の SSD", 280, 88, White, FontSize.Small);
        var k = Loop(t, 3) / 3;
        c.Fill(156, 54, 70, 4, Lavender);
        c.Text("VMBus", 172, 40, Lavender, FontSize.Small);
        Packet(c, k < 0.5 ? 150 : 228, 56, k < 0.5 ? 228 : 150, 56, (k % 0.5) * 2, k < 0.5 ? Yellow : Green);
        c.Text("物理 PC なら nvme ドライバー → SSD に直接", 8, 128, Silver, FontSize.Small);
    }

    private static void L7Dd(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var (from, lines) = x.Facts.Exp("dd");
        var dd = ExperimentReader.Dd(lines);
        c.Text($"実験: dd if={(dd is null ? "?" : "/dev/" + dd.Device)} bs=1M count=32 iflag=direct  ({from?.Distro ?? "-"})", 8, 18, Yellow, FontSize.Small);
        if (dd is null) { c.TextCenter("(実験の結果なし)", 192, 70, Orange); return; }
        var grow = Ease(P(t, 0.3, 1.2));
        c.Text("読み取り回数の増え", 10, 40, White, FontSize.Small);
        c.Fill(120, 42, (int)(Math.Min(240, dd.Reads * 2) * grow) + 1, 8, Green);
        c.Text($"+{dd.Reads}", 120 + (int)(Math.Min(240, dd.Reads * 2) * grow) + 6, 40, Green, FontSize.Small);
        c.Text("読んだ量", 10, 58, White, FontSize.Small);
        c.Text($"{dd.Megabytes:0.0} MB ({dd.Sectors:N0} セクタ)", 120, 58, Sky, FontSize.Small);
        c.Text("かかった時間", 10, 76, White, FontSize.Small);
        c.Text($"{dd.Ms} ミリ秒", 120, 76, Sky, FontSize.Small);
        c.Text(Short(dd.DdLine, 64), 10, 98, Silver, FontSize.Small);
        c.Text("※ 要求の大きさしだいで、回数は 32 回とは一致しない", 10, 112, Slate, FontSize.Small);
        Tag(c, "実測", 342, 128, true);
    }

    private static void L7Irq(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var (_, lines) = x.Facts.Exp("dd");
        var dd = ExperimentReader.Dd(lines);
        c.Text("dd の間に増えた割り込み (/proc/interrupts)", 8, 18, Yellow, FontSize.Small);
        if (dd is null) { c.TextCenter("(実験の結果なし)", 192, 70, Orange); return; }
        (string Key, string Label)[] rows = [("HYP", "VMBus の知らせ"), ("HVS", "Hyper-V タイマー"), ("CAL", "CPU 間の呼び出し"), ("RES", "スケジューラの起こし")];
        var max = Math.Max(1, rows.Max(r => dd.Irq.GetValueOrDefault(r.Key)));
        for (var i = 0; i < rows.Length; i++)
        {
            var y = 36 + i * 20;
            var v = dd.Irq.GetValueOrDefault(rows[i].Key);
            var grow = Ease(P(t, i * 0.2, 0.8));
            c.Text(rows[i].Key, 10, y, rows[i].Key == "HYP" ? Green : White, FontSize.Small);
            c.Fill(44, y + 2, (int)(150 * grow * v / max) + 1, 8, rows[i].Key == "HYP" ? Green : Sky);
            c.Text($"+{v}", 200, y, White, FontSize.Small);
            c.Text(rows[i].Label, 240, y, Silver, FontSize.Small);
        }
        c.Text("※ 同じ間のほかの仕事の分も混ざる", 10, 122, Slate, FontSize.Small);
        Tag(c, "実測", 342, 128, true);
    }

    /*================================================================ ステージ 8 */

    private static void L8Pid1(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var sd = x.Facts.SdHost;
        Block(c, 120, 22, 144, 22, sd is null ? "systemd (未取得)" : $"systemd {sd.SystemdVersion} (PID 1)", Pink, Black, Black, FontSize.Normal);
        var types = sd?.UnitTypes.OrderByDescending(k => k.Value).ToList() ?? [];
        var shown = Math.Min(Math.Min(types.Count, 10), t < 0.4 ? 0 : (int)((t - 0.4) / 0.15) + 1);
        for (var i = 0; i < shown && i < 5; i++) c.Line(192, 44, 12 + i * 74 + 34, 62, Slate);
        for (var i = 0; i < shown; i++)
        {
            var bx = 12 + (i % 5) * 74;
            var by = 62 + (i / 5) * 32;
            Block(c, bx, by, 68, 24, "", i < 3 ? Peach : Lavender);
            c.TextCenter("." + types[i].Key, bx + 34, by + 2, Black, FontSize.Small);
            c.TextCenter(types[i].Value.ToString(), bx + 34, by + 12, Navy, FontSize.Small);
        }
        c.Text(sd?.Distro ?? "", 8, 22, Silver, FontSize.Small);
        Tag(c, "実測", 342, 134, true);
    }

    private static void L8Targets(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var sd = x.Facts.SdHost;
        var active = sd?.ActiveTargets ?? [];
        var targets = BootFacts.Targets;
        for (var i = 0; i < targets.Count; i++)
        {
            var y = 18 + i * 18;
            var lit = t > i * 0.5;
            var name = targets[i].Target;
            Block(c, 20, y, 150, 16, name, lit ? Pink : Slate);
            if (lit) c.Text(targets[i].Meaning, 178, y + 3, White, FontSize.Small);
            if (lit && active.Any(a => name.Contains(a, StringComparison.Ordinal))) Check(c, 4, y + 4);
            if (i > 0) c.Arrow(95, y - 4, 95, y, lit ? White : Slate);
        }
        c.Text($"✓ = {sd?.Distro ?? "-"} で届いていた", 8, 128, Green, FontSize.Small);
    }

    private static void L8Deps(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var sd = x.Facts.SdHost;
        var unit = sd?.ActiveUnits.Contains("nginx") == true ? "nginx" : sd?.ActiveUnits.FirstOrDefault() ?? "";
        var u = sd?.Unit(unit) ?? new Dictionary<string, string>();
        Block(c, 140, 24, 104, 20, unit.Length > 0 ? unit + ".service" : "(未取得)", Pink);
        (string Key, string Label, int Color, int X)[] cols = [("Requires", "Requires (必須)", Red, 6), ("Wants", "Wants (あれば)", Green, 132), ("After", "After (順番だけ)", Sky, 258)];
        foreach (var (key, label, color, bx) in cols)
        {
            c.Text(label, bx, 56, color, FontSize.Small);
            var items = u.GetValueOrDefault(key, "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(6).ToList();
            for (var i = 0; i < items.Count; i++)
            {
                if (t < 0.5 + i * 0.2) break;
                c.Text(Short(items[i], 22), bx, 68 + i * 11, White, FontSize.Small);
            }
            c.Line(192, 44, bx + 50, 54, color);
        }
        c.Text(sd?.Distro ?? "", 8, 24, Silver, FontSize.Small);
        Tag(c, "実測", 342, 134, true);
    }

    private static void L8Chain(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var sd = x.Facts.SdHost;
        var chain = (sd?.CriticalChain ?? []).Reverse().ToList();
        c.Text($"critical-chain ({sd?.Distro ?? "-"}、ユーザー空間の開始からの秒)", 8, 18, Yellow, FontSize.Small);
        if (chain.Count == 0) { c.TextCenter("(未取得)", 192, 70, Orange); return; }
        var max = Math.Max(0.1, chain.Max(s => s.At + s.Took));
        var rows = chain.TakeLast(9).ToList();
        for (var i = 0; i < rows.Count; i++)
        {
            if (t < i * 0.2) break;
            var y = 31 + i * 11;
            var s = rows[i];
            var x0 = 150 + (int)(220 * s.At / max);
            var w = Math.Max(2, (int)(220 * s.Took / max));
            c.Text(Short(s.Unit, 24), 8, y, s.Unit.EndsWith(".target", StringComparison.Ordinal) ? Pink : White, FontSize.Small);
            c.Fill(x0, y + 2, w, 7, s.Took > 0 ? Orange : Pink);
        }
        c.Text($"0 秒 … {max:0.00} 秒", 150, 134, Silver, FontSize.Small);
        Tag(c, "実測", 342, 18, true);
    }

    private static void L8Blame(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var sd = x.Facts.SdHost;
        var blame = sd?.Blame.Take(9).ToList() ?? [];
        c.Text($"systemd-analyze blame ({sd?.Distro ?? "-"}・棒は対数)", 8, 18, Yellow, FontSize.Small);
        if (blame.Count == 0) { c.TextCenter("(未取得)", 192, 70, Orange); return; }
        var max = Math.Log10(blame.Max(b => b.Seconds) * 1000 + 1);
        for (var i = 0; i < blame.Count; i++)
        {
            var y = 32 + i * 11;
            var grow = Ease(P(t, i * 0.12, 0.6));
            c.Text(Short(blame[i].Unit, 22), 8, y, White, FontSize.Small);
            c.Fill(150, y + 2, (int)(130 * grow * Math.Log10(blame[i].Seconds * 1000 + 1) / max) + 1, 7, i == 0 ? Orange : Sky);
            c.Text(blame[i].Seconds >= 1 ? $"{blame[i].Seconds:0.0}s" : $"{blame[i].Seconds * 1000:0}ms", 290, y, White, FontSize.Small);
        }
        Tag(c, "実測", 342, 134, true);
    }

    private static void L8Order(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var (from, lines) = x.Facts.Exp("order", x.Facts.SdHost);
        var ev = ExperimentReader.Order(lines).Where(e => !e.Text.StartsWith("Finished", StringComparison.Ordinal)).ToList();
        c.Text($"実験: journalctl -b ({from?.Distro ?? "-"}、VM の起動からの秒)", 8, 18, Yellow, FontSize.Small);
        if (ev.Count == 0) { c.TextCenter("(実験の結果なし)", 192, 70, Orange); return; }
        var first = Math.Min(Math.Max(0, ev.Count - 10), (int)(t * 1.5));
        for (var i = 0; i < 10 && first + i < ev.Count; i++)
        {
            var e = ev[first + i];
            var target = e.Text.StartsWith("Reached", StringComparison.Ordinal);
            c.Text($"{e.Time,8:0.000}", 8, 32 + i * 10, Green, FontSize.Small);
            c.Text(Short(e.Text, 48), 62, 32 + i * 10, target ? Pink : White, FontSize.Small);
        }
        Tag(c, "実測", 342, 134, true);
    }

    /*================================================================ ステージ 9 */

    /// <summary>親プロセスと子の一覧の木。</summary>
    private static void ProcTree(PixelCanvas c, MwProc parent, IReadOnlyList<(string Label, int Count, int Color)> groups, int y0, double t, string title)
    {
        Block(c, 120, y0, 144, 18, title, Orange);
        c.Text($"PID {parent.Pid} (親 {parent.Ppid})", 270, y0 + 4, Silver, FontSize.Small);
        var shown = Math.Min(Math.Min(groups.Count, 8), t < 0.4 ? 0 : (int)((t - 0.4) / 0.25) + 1);
        for (var i = 0; i < shown && i < 4; i++) c.Line(192, y0 + 18, 6 + i * 94 + 44, y0 + 32, Slate);
        for (var i = 0; i < shown; i++)
        {
            var bx = 6 + (i % 4) * 94;
            var by = y0 + 32 + (i / 4) * 34;
            Block(c, bx, by, 88, 26, "", groups[i].Color);
            c.TextCenter(Short(groups[i].Label, 15), bx + 44, by + 3, Black, FontSize.Small);
            c.TextCenter($"× {groups[i].Count}", bx + 44, by + 14, Navy, FontSize.Small);
        }
    }

    private static void L9Postmaster(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var pg = x.Facts.PgHost;
        var pm = pg?.Master("postgres");
        if (pg is null || pm is null) { c.TextCenter("(PostgreSQL が見つからない)", 192, 70, Orange); return; }
        var kids = pg.ChildrenOf(pm.Pid);
        var groups = new List<(string, int, int)>();
        foreach (var (name, _) in BootFacts.PgProcesses)
        {
            var n = kids.Count(k => k.Args.Contains(name, StringComparison.Ordinal));
            if (n > 0) groups.Add((name, n, Peach));
        }
        var conns = kids.Count(k => !BootFacts.PgProcesses.Keys.Any(n => k.Args.Contains(n, StringComparison.Ordinal)));
        if (conns > 0) groups.Add(("バックエンド", conns, Green));
        ProcTree(c, pm, groups, 22, t, "postmaster");
        c.Text(pg.Distro + " / " + pg["pg.version"], 8, 134, Silver, FontSize.Small);
        Tag(c, "実測", 342, 134, true);
    }

    private static void L9Fork(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var (from, lines) = x.Facts.Exp("pgfork", x.Facts.PgHost);
        var f = ExperimentReader.PgFork(lines);
        c.Sprite("app", 14, 40, 2);
        c.Text("psql", 16, 64, White, FontSize.Small);
        Block(c, 140, 30, 110, 20, f is null ? "postmaster" : $"postmaster {f.Postmaster}", Orange);
        var k = Loop(t, 5);
        if (k < 1.2) Packet(c, 44, 50, 140, 40, k / 1.2, Yellow);
        if (k > 1.2)
        {
            c.Line(195, 50, 195, 76, White);
            c.Label("fork()", 200, 58, Black, White);
        }
        if (k > 2)
        {
            Block(c, 140, 78, 110, 20, f is null || f.Backend == 0 ? "バックエンド" : $"バックエンド {f.Backend}", Green);
            Packet(c, 44, 56, 140, 88, Math.Min(1, (k - 2) / 1.2), Green);
        }
        if (f is null) c.TextCenter("(実験の結果なし)", 192, 110, Orange);
        else
        {
            c.Text($"接続の前 {f.Before} 人 → 接続中 {f.Children.Count} 人 → 後 {f.After} 人 ({from?.Distro})", 8, 108, White, FontSize.Small);
            c.Text(f.BackendIsChild ? "新しいバックエンドの親は postmaster だった" : "(バックエンドを子の一覧で見つけられなかった)", 8, 120, f.BackendIsChild ? Green : Orange, FontSize.Small);
        }
        Tag(c, "実測", 342, 134, true);
    }

    private static void L9Io(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var pgs = x.Done.Where(r => r.Master("postgres") is not null).Take(2).ToList();
        if (pgs.Count == 0) { Grid(c, Navy, Black); c.TextCenter("(PostgreSQL が見つからない)", 192, 70, Orange); return; }
        for (var i = 0; i < pgs.Count; i++)
        {
            var r = pgs[i];
            var bx = 6 + i * 190;
            var pm = r.Master("postgres")!;
            var kids = r.ChildrenOf(pm.Pid).Where(k => BootFacts.PgProcesses.Keys.Any(n => k.Args.Contains(n, StringComparison.Ordinal))).ToList();
            c.Window(bx, 18, 182, 116, Black, i == 0 ? Green : Sky);
            c.Text(Short(r.Distro, 14) + " " + r["pg.version"].Replace("postgres (PostgreSQL) ", "PG "), bx + 4, 22, i == 0 ? Green : Sky, FontSize.Small);
            for (var j = 0; j < kids.Count && j < 9; j++)
            {
                if (t < j * 0.15) break;
                var name = kids[j].Args[(kids[j].Args.LastIndexOf(':') + 1)..].Trim();
                c.Text(Short(name, 26), bx + 6, 36 + j * 10, name.Contains("io worker") ? Yellow : White, FontSize.Small);
            }
        }
        Tag(c, "実測", 342, 134, true);
    }

    private static void L9Nginx(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var web = x.Facts.WebHost;
        var m = web?.Master("nginx: master");
        if (web is null || m is null) { c.TextCenter("(nginx が見つからない)", 192, 70, Orange); return; }
        var workers = web.ChildrenOf(m.Pid);
        Block(c, 120, 22, 144, 20, "nginx: master (root)", Orange);
        for (var i = 0; i < workers.Count && i < 8; i++)
        {
            if (t < 0.4 + i * 0.3) break;
            var bx = 10 + i * 92;
            c.Line(192, 42, bx + 40, 64, Slate);
            Block(c, bx, 64, 80, 20, $"worker {workers[i].Pid}", Green);
            c.TextCenter(workers[i].User, bx + 40, 88, Silver, FontSize.Small);
        }
        int.TryParse(web["cpu.count"], out var cpus);
        for (var i = 0; i < Math.Min(cpus, 8); i++) c.Sprite("chip", 10 + i * 92 + 28, 102, 1);
        c.Text($"worker_processes {web["nginx.workers"]} / CPU {cpus} 個 ({web.Distro})", 8, 124, White, FontSize.Small);
        Tag(c, "実測", 342, 134, true);
    }

    private static void L9Php(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        var r = x.Done.FirstOrDefault(d => d.Master("php-fpm: master") is not null);
        var m = r?.Master("php-fpm: master");
        if (r is null || m is null) { c.TextCenter("(php-fpm が見つからない)", 192, 70, Orange); return; }
        var kids = r.ChildrenOf(m.Pid);
        var pools = kids.GroupBy(k => k.Args.Replace("php-fpm: pool ", "").Trim()).Select(g => (g.Key, g.Count(), g.First().User)).ToList();
        Block(c, 120, 22, 144, 20, "php-fpm: master", Orange);
        for (var i = 0; i < pools.Count && i < 3; i++)
        {
            var bx = 20 + i * 130;
            c.Line(192, 42, bx + 50, 60, Slate);
            Block(c, bx, 60, 100, 18, $"pool {pools[i].Key}", Lavender);
            for (var j = 0; j < pools[i].Item2 && j < 6; j++)
            {
                if (t < 0.5 + j * 0.2) break;
                c.Sprite("person", bx + 4 + j * 16, 84, 1);
            }
            c.Text($"× {pools[i].Item2} ({pools[i].User})", bx, 104, White, FontSize.Small);
        }
        c.Text($"nginx から FastCGI で頼まれる ({r.Distro})", 8, 124, Silver, FontSize.Small);
        Tag(c, "実測", 342, 134, true);
    }

    private static void L9Zabbix(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var r = x.Done.FirstOrDefault(d => d.ZabbixTypes.Count > 0);
        c.Text($"zabbix_server のプロセスの種類 ({r?.Distro ?? "-"})", 8, 18, Yellow, FontSize.Small);
        if (r is null) { c.TextCenter("(Zabbix が見つからない)", 192, 70, Orange); return; }
        var types = r.ZabbixTypes.Take(18).ToList();
        for (var i = 0; i < types.Count; i++)
        {
            if (t < i * 0.08) break;
            var col = i / 9;
            var row = i % 9;
            c.Text($"{types[i].Count,2} {Short(types[i].Type, 22)}", 10 + col * 190, 32 + row * 10, types[i].Count > 1 ? Sky : White, FontSize.Small);
        }
        c.Text($"PostgreSQL への接続 {x.P("pg.zbx")} 本" + (r.ZabbixTypes.Count > 18 ? $" (ほか {r.ZabbixTypes.Count - 18} 種類は省略)" : ""), 8, 126, Green, FontSize.Small);
        Tag(c, "実測", 342, 134, true);
    }

    /*================================================================ ステージ 10 */

    private static void L10Listen(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Text("待ち受けポート → 持ち主 (見えたディストリ)", 8, 18, Yellow, FontSize.Small);
        var rows = x.Done.SelectMany(r => r.Listeners.Select(l => (l, r.Distro))).GroupBy(p => p.l.Port)
            .Select(g => (Port: g.Key, Owner: g.Where(p => p.l.Owner.Length > 0).Select(p => $"{p.l.Owner.Split(':')[0]} ({p.Distro})").FirstOrDefault() ?? "(どこからも持ち主が見えない)"))
            .OrderBy(p => p.Port).Take(18).ToList();
        for (var i = 0; i < rows.Count; i++)
        {
            if (t < i * 0.1) break;
            var col = i / 9;
            var row = i % 9;
            c.Text($"{rows[i].Port,5}", 8 + col * 190, 32 + row * 11, Sky, FontSize.Small);
            c.Text(Short(rows[i].Owner, 28), 40 + col * 190, 32 + row * 11, rows[i].Owner.StartsWith('(') ? Slate : White, FontSize.Small);
        }
        if (rows.Count == 0) c.TextCenter("(未取得)", 192, 70, Orange);
        Tag(c, "実測", 342, 134, true);
    }

    private static void L10Shared(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        var hits = x.Done.Select(r => (r, w: ExperimentReader.Web(r.Experiments.GetValueOrDefault("web") ?? []).FirstOrDefault(w => w.Port == 80 && w.Code > 0))).Where(p => p.w is not null).ToList();
        var asker = hits.OrderBy(p => p.w!.OwnerVisible).FirstOrDefault();
        var host = x.Facts.WebHost;
        c.Fill(4, 96, 376, 14, Peach);
        c.TextCenter($"共通のネットワーク (net:[{x.M.NetNs}])", 192, 98, Black, FontSize.Small);
        c.Window(6, 20, 176, 70, Black, Sky);
        c.Text(asker.r?.Distro ?? "(実験の結果なし)", 12, 24, Sky, FontSize.Small);
        c.Text("curl http://127.0.0.1:80/", 12, 40, White, FontSize.Small);
        c.Window(202, 20, 176, 70, Black, Green);
        c.Text(host?.Distro ?? "-", 208, 24, Green, FontSize.Small);
        c.Text("nginx (80 番)", 208, 40, White, FontSize.Small);
        var k = Loop(t, 3) / 3;
        if (asker.w is not null)
        {
            if (k < 0.5) Packet(c, 94, 60, 290, 60, k * 2, Yellow);
            else Packet(c, 290, 64, 94, 64, (k - 0.5) * 2, Green);
            c.Text($"答え: {asker.w.Server} {asker.w.Code}", 12, 56, Green, FontSize.Small);
            c.Text(asker.w.OwnerVisible ? $"持ち主: {asker.w.Owner}" : "持ち主: 見えない", 12, 70, asker.w.OwnerVisible ? White : Orange, FontSize.Small);
        }
        c.Text("PID 名前空間は別々 → 相手のプロセスは見えない", 8, 118, White, FontSize.Small);
        Tag(c, "実測", 342, 132, true);
    }

    private static void L10Request(PixelCanvas c, double t, ArtContext x)
    {
        Grid(c, Navy, Black);
        Chain(c, [("curl", Sky), ("TCP :80", Peach), ("nginx", Green), ("php-fpm", Lavender)], 8, 30, 82, 12, t, 0.4);
        Chain(c, [("PostgreSQL", Orange), ("ext4", Yellow), ("hv_storvsc", Green), ("VHDX", Sky)], 8, 80, 82, 12, t - 1.6, 0.4);
        if (t > 1.6) c.Arrow(340, 50, 340, 76, Yellow);
        var k = Loop(t, 6) / 6;
        var pos = (int)(k * 8);
        var row = pos / 4;
        c.Fill(8 + (pos % 4) * 94 + 36, 30 + row * 50 - 8, 8, 6, Yellow);
        c.Text("答えは同じ道を逆にたどってアプリへ戻る", 8, 118, White, FontSize.Small);
    }

    private static void L10Windows(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        c.Window(6, 20, 170, 100, Black, Sky);
        c.Text("Windows", 12, 24, Sky, FontSize.Small);
        c.Sprite("app", 20, 40, 2);
        c.Text("localhost:80", 50, 46, White, FontSize.Small);
        Block(c, 20, 84, 120, 18, "wslrelay.exe", Orange);
        c.Window(200, 20, 178, 100, Black, Lavender);
        c.Text("WSL2 の VM", 206, 24, Lavender, FontSize.Small);
        c.Sprite("penguin", 214, 40, 2);
        Block(c, 260, 46, 108, 18, x.Facts.WebHost is { } w ? $"nginx ({Short(w.Distro, 9)})" : "nginx", Green);
        var k = Loop(t, 3) / 3;
        if (k < 0.5) Packet(c, 50, 56, 80, 92, k * 2, Yellow);
        else Packet(c, 140, 93, 260, 55, (k - 0.5) * 2, Yellow);
        c.Text("Windows 編の実機ラボで、wslrelay が 80 番を待ち受けていた", 8, 128, Silver, FontSize.Small);
    }

    private static void L10End(PixelCanvas c, double t, ArtContext x)
    {
        Bg(c, Navy);
        for (var i = 0; i < 40; i++) c.Pixel((i * 97) % 384, Top + (i * 53) % 60, (i + (int)(t * 4)) % 5 == 0 ? Yellow : Silver);
        (string Icon, string Label)[] steps = [("bolt", "電源"), ("rom", "UEFI"), ("key", "ローダー"), ("penguin2", "カーネル"), ("file", "initramfs"), ("tree", "sysfs"), ("gear", "udev"), ("disk", "I/O"), ("box", "systemd"), ("db", "ミドル"), ("star", "アプリ")];
        var y = 92;
        c.Fill(6, y + 20, 372, 3, Peach);
        for (var i = 0; i < steps.Length; i++)
        {
            var sx = 8 + i * 34;
            var (w, h) = PixelCanvas.SpriteSize(steps[i].Icon);
            var lit = t > i * 0.3;
            var scale = h > 14 ? 1 : 1;
            c.Sprite(steps[i].Icon, sx + (14 - w * scale) / 2, y + 18 - h * scale, scale, false, lit ? null : "05152535455565768595a5b5c5d5e5f5");
            c.TextCenter(steps[i].Label, sx + 7, y + 26 + i % 2 * 12, lit ? White : Slate, FontSize.Small);
        }
        Pico(c, L(4, 340, Ease(P(t, 0, 3.4))), 58, t, 2);
        if (t > 3.5) c.LabelCenter("全行程クリア!", 192, 24, Black, Yellow, FontSize.Normal);
    }
}
