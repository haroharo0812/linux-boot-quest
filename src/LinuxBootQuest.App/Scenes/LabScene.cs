using System.Collections.Concurrent;
using LinuxBootQuest.App.Engine;
using LinuxBootQuest.Core.Content;
using LinuxBootQuest.Core.Knowledge;
using LinuxBootQuest.Core.Lab;
using static LinuxBootQuest.Core.Pixel.Palette;

namespace LinuxBootQuest.App.Scenes;

/// <summary>
/// 実機ラボ。この PC の WSL のディストリビューションで診断スクリプトと実験を本当に動かし、結果を見せる。
/// スクリプトは読むだけ (実験も一時的な名前空間と CPU 負荷だけ) で、ディストリの中身は変えない。
/// </summary>
public sealed class LabScene : Scene
{
    public static readonly string[] Tabs = ["概要", "起動", "機器", "ドライバ", "systemd", "ミドル", "実験", "比較"];

    private readonly Func<Scene> _back;
    private List<string> _distros = [];
    private bool _listing;
    private int _sel;
    private int _scroll;
    private string _status = "";
    private Task? _job;
    private readonly ConcurrentQueue<Action> _done = new();
    private readonly ConcurrentQueue<string> _progress = new();

    public int Tab { get; set; }

    /// <summary>WSL を使わず、手元の結果だけで描く (テスト・自動撮影用)。</summary>
    public bool Offline { get; init; }

    public bool Busy => _job is { IsCompleted: false };

    public LabScene(Game game, Func<Scene> back, bool offline = false) : base(game)
    {
        _back = back;
        Offline = offline || game.Headless;
        _distros = game.Lab.Results.Select(r => r.Distro).ToList();
        _sel = Math.Max(0, _distros.IndexOf(game.Lab.Primary?.Distro ?? ""));
        if (!Offline) ListDistros();
        _status = Game.Lab.IsBundled ? "いまは作者の PC の控えを表示中。Enter でこの PC の WSL を調べます (止まっているディストリは起動します)。" : "この PC で取った結果を表示中。";
    }

    private void ListDistros()
    {
        _listing = true;
        Task.Run(() =>
        {
            var list = WslRunner.ListDistros().ToList();
            _done.Enqueue(() =>
            {
                _listing = false;
                if (list.Count > 0)
                {
                    var cur = Selected;
                    _distros = list;
                    _sel = Math.Max(0, list.IndexOf(cur ?? ""));
                }
                else if (_distros.Count == 0 || Game.Lab.IsBundled)
                    _status = "WSL のディストリが見つからないので、作者の PC の控えを表示しています。";
            });
        });
    }

    public string? Selected => _sel < _distros.Count ? _distros[_sel] : null;

    public ProbeResult? Current => Selected is null ? null : Game.Lab.Find(Selected);

    public void SelectDistro(int i) => _sel = Math.Clamp(i, 0, Math.Max(0, _distros.Count - 1));

    public override void Update(double dt)
    {
        base.Update(dt);
        while (_done.TryDequeue(out var a)) a();
        while (_progress.TryDequeue(out var p)) _status = p;
    }

    private void RunProbe(IReadOnlyList<string> targets)
    {
        if (Busy || Offline || targets.Count == 0) return;
        Game.Sfx.Play(Sound.Confirm);
        _job = Task.Run(() =>
        {
            foreach (var d in targets)
            {
                var r = LabSnapshot.Capture(d, withExperiments: false, s => _progress.Enqueue(s));
                _done.Enqueue(() =>
                {
                    if (r.IsComplete)
                    {
                        Game.UpdateLab(r);
                        _status = $"{d}: 診断しました ({DateTime.Now:HH:mm:ss})";
                    }
                    else _status = $"{d}: 結果が不完全でした (起動に失敗した可能性)";
                });
            }
            _done.Enqueue(() => Game.Sfx.Play(Sound.Correct));
        });
    }

    private void RunExperiment(int index)
    {
        if (Busy || Offline || Selected is not { } d || index >= ProbeScript.Experiments.Count) return;
        var e = ProbeScript.Experiments[index];
        Game.Sfx.Play(Sound.Confirm);
        _status = $"{d}: {e.Title} を実行中…";
        var needProbe = Game.Lab.IsBundled || Game.Lab.Find(d) is null;
        _job = Task.Run(() =>
        {
            // まだこの PC で診断していないなら、先に診断してから実験結果を付ける
            var fresh = needProbe ? LabSnapshot.Capture(d, false, s => _progress.Enqueue(s)) : null;
            _progress.Enqueue($"{d}: {e.Title} を実行中…");
            var lines = LabSnapshot.RunExperiment(d, e);
            _done.Enqueue(() =>
            {
                var r = fresh ?? Game.Lab.Find(d) ?? new ProbeResult { Distro = d };
                r.Experiments[e.Id] = lines;
                Game.UpdateLab(r);
                _status = $"{d}: {e.Title} が終わりました";
                Game.Sfx.Play(Sound.Correct);
            });
        });
    }

    /*================================================================ 描画 */

    public override void Draw(PixelCanvas c)
    {
        c.Clear(Navy);
        Ui.Hud(c, "実機ラボ (WSL)", Game.Lab.IsBundled ? "控えを表示中" : $"この PC {Game.Lab.CapturedAt:MM/dd HH:mm}", Green);

        // 左: ディストリ一覧
        c.Window(2, 16, 104, 132, Black, Silver);
        c.Text(_listing ? "WSL を確認中…" : "ディストリ", 8, 20, Yellow, FontSize.Small);
        for (var i = 0; i < _distros.Count && i < 10; i++)
        {
            var y = 34 + i * 11;
            var name = _distros[i];
            var r = Game.Lab.Find(name);
            if (i == _sel) c.Fill(5, y - 1, 98, 11, Plum);
            c.Fill(8, y + 2, 5, 5, r is { IsComplete: true } ? Green : Slate);
            c.Text(PixelCanvas.Ellipsis(name, 84, FontSize.Small), 16, y, i == _sel ? Yellow : White, FontSize.Small);
        }
        c.Sprite(Busy && (int)(Time * 6) % 2 == 0 ? "penguin2" : "penguin", 40, 110 + (Busy ? (int)(Math.Sin(Time * 10) * 2) : 0), 2, false, "05");

        // 右: タブ
        var tx = 110;
        for (var i = 0; i < Tabs.Length; i++)
        {
            var w = PixelCanvas.Measure(Tabs[i], FontSize.Small) + 6;
            c.Fill(tx, 16, w, 12, i == Tab ? Yellow : Slate);
            c.Text(Tabs[i], tx + 3, 17, Black, FontSize.Small);
            tx += w + 1;
        }
        c.Window(108, 29, 274, 119, Black, Yellow);
        if (Tab == 7)
        {
            DrawCompare(c);
        }
        else
        {
        var lines = Body();
        var max = 10;
        _scroll = Math.Clamp(_scroll, 0, Math.Max(0, lines.Count - max));
        for (var i = 0; i < max && _scroll + i < lines.Count; i++)
        {
            var (text, col) = lines[_scroll + i];
            var tab = text.IndexOf('\t');
            if (tab >= 0)
            {
                c.Text(text[..tab], 114, 34 + i * 11, Sky, FontSize.Small);
                c.Text(PixelCanvas.Ellipsis(text[(tab + 1)..], 200, FontSize.Small), 172, 34 + i * 11, col, FontSize.Small);
            }
            else c.Text(PixelCanvas.Ellipsis(text, 262, FontSize.Small), 114, 34 + i * 11, col, FontSize.Small);
        }
        if (lines.Count > max)
        {
            c.Fill(376, 34, 2, 108, Slate);
            c.Fill(375, 34 + (int)(98 * _scroll / (double)Math.Max(1, lines.Count - max)), 4, 10, Silver);
        }
        }

        // 下: 状態と操作
        c.Window(2, 150, 380, 64, Navy, Green);
        var st = PixelCanvas.Wrap(_status, 360, FontSize.Small);
        for (var i = 0; i < st.Count && i < 2; i++) c.Text(st[i], 10, 156 + i * 11, Busy ? Yellow : White, FontSize.Small);
        c.Text("↑↓ ディストリ  ←→ タブ  Enter 診断  A 全部診断  PgUp/PgDn スクロール", 10, 182, Silver, FontSize.Small);
        c.Text(Tab == 6 ? "1〜5 で実験を実行 (選んだディストリで)   Esc もどる" : "読むだけのスクリプトを root で実行 (止まっていれば起動)  Esc", 10, 196, Silver, FontSize.Small);
    }

    /// <summary>今のタブの本文 (行と色)。</summary>
    public List<(string Text, int Color)> Body()
    {
        var r = Current;
        var list = new List<(string, int)>();
        void Add(string s, int col = White) => list.Add((s, col));
        void Kv(string k, string v) => list.Add(($"{k}\t{(v.Length == 0 ? "-" : v)}", White));

        if (r is null)
        {
            Add("まだ診断していません。Enter で診断します。", Orange);
            if (Offline) Add("(この画面では WSL を使いません)", Slate);
            return list;
        }

        switch (Tab)
        {
            case 0:
                Add(r.OsName, Yellow);
                Kv("ID", $"{r.OsId}  (ID_LIKE: {r["os.like"]})");
                Kv("カーネル", r.KernelRelease);
                Kv("PID 1", r.Pid1IsSystemd ? $"systemd {r.SystemdVersion}" : $"{r.Pid1} ({r["pid1.exe"]})");
                Kv("PID 1 誕生", r.DistroStart is { } ds ? $"VM の起動から {ds:0.00} 秒" : "");
                Kv("VM 稼働", $"{r.Uptime:0} 秒 / プロセス {r["procs.count"]} 個");
                Kv("CPU", $"{r["cpu.model"]} × {r["cpu.count"]}");
                Kv("メモリ", long.TryParse(r["mem.kb"], out var kb) ? LabFacts.Gb(kb * 1024.0) : "");
                Kv("ルート", $"{r.RootDev} ({r["root.fs"]})");
                Kv("名前空間", $"pid:{r.PidNs} / net:{r.NetNs}");
                Kv("取得", $"{r.CapturedAt:yyyy-MM-dd HH:mm:ss}");
                break;
            case 1:
                Add("カーネルコマンドライン:", Sky);
                foreach (var l in PixelCanvas.Wrap(r["kernel.cmdline"], 258, FontSize.Small)) Add("  " + l, Silver);
                Kv("EFI", r.HasEfi ? "あり (/sys/firmware/efi)" : "なし");
                Kv("ACPI 表", string.Join(" ", r.AcpiTables));
                Add("メモリ地図 (/sys/firmware/memmap):", Sky);
                foreach (var m in r.MemoryMap) Add($"  {m.Start:x9}-{m.End:x9} {m.Type}", Silver);
                Add($"dmesg ({r["dmesg.count"]} 行のうち主なもの):", Sky);
                foreach (var (ts, text) in r.BootLog) Add($"  [{ts:0.000}] {text}", Silver);
                Add("起動のころのプロセス (秒 / PID / 親):", Sky);
                foreach (var p in r.EarlyProcs) Add($"  {p.Seconds,8:0.00} {p.Pid,5} {p.Ppid,5} {p.Name}", Silver);
                break;
            case 2:
                Add("バス (機器の数):", Yellow);
                Add("  " + string.Join(" ", r.Buses.Where(b => b.Value > 0).Select(b => $"{b.Key}:{b.Value}")), Silver);
                Add($"VMBus {r.VmbusCount} 個:", Yellow);
                foreach (var v in r.VmbusByDriver) Add($"  {v.Driver,-11} ×{v.Count,-3} {BootFacts.VmbusDrivers.GetValueOrDefault(v.Driver, "")}", Silver);
                Add($"PCI {r.Pci.Count} 個:", Yellow);
                foreach (var d in r.Pci) Add($"  {d.Address} {d.Vendor}:{d.Device} {d.Driver} = {LabFacts.PciName(d)}", Silver);
                Add("virtio:", Yellow);
                foreach (var v in r.Virtio) Add($"  {v.Name} 種類 {v.Type} ({BootFacts.VirtioTypes.GetValueOrDefault(v.Type, "?")}) {v.Driver}", Silver);
                Add($"ルート {r.RootDev} から根へ:", Yellow);
                foreach (var n in r.RootChain) Add($"  {n.Name} [{n.Subsystem}] {n.Driver}", Silver);
                Add($"ディスク: {r["blocks"]}", Silver);
                break;
            case 3:
                Kv("lsmod", $"{r.Modules.Count} 個: {string.Join(" ", r.Modules)}");
                Kv("組み込み", $"modules.builtin {r.BuiltinCount} 行");
                Add("  " + string.Join(" ", r.BuiltinHv), Silver);
                Kv("storvsc", r["storvsc.modalias"]);
                Kv("udevd", r.UdevRunning ? $"動作中 (/run/udev/data {r.UdevDb} 件)" : "動いていない");
                Kv("/dev", $"{r["dev.fs"]} ({r["dev.count"]} 項目)");
                Kv("I/O 方式", r["root.sched"]);
                Add("割り込み (多い順):", Sky);
                foreach (var i in r.Interrupts) Add($"  {i.Name,-4} {i.Count,9:N0} {i.What}", Silver);
                break;
            case 4:
                if (!r.Pid1IsSystemd) { Add("このディストリでは PID 1 が systemd ではありません", Orange); break; }
                Kv("systemd", r["systemd"]);
                Kv("既定", r["sd.default"]);
                Kv("起動時間", r["sd.time"]);
                Kv("ユニット", string.Join(" ", r.UnitTypes.Select(u => $"{u.Key}:{u.Value}")));
                Kv("動作中", $"サービス {r["sd.running"]} 個 / 失敗 {r["sd.failed"]} 個");
                Add("critical-chain:", Sky);
                foreach (var s in r.CriticalChain) Add($"  {s.Unit} @{s.At:0.000}s{(s.Took > 0 ? $" +{s.Took * 1000:0}ms" : "")}", Silver);
                Add("blame:", Sky);
                foreach (var b in r.Blame) Add($"  {b.Seconds,8:0.000}s {b.Unit}", Silver);
                foreach (var u in r.ActiveUnits)
                {
                    var d = r.Unit(u);
                    Add($"{u}.service  MainPID {d.GetValueOrDefault("MainPID")}", Green);
                    Add($"  Wants: {d.GetValueOrDefault("Wants")}", Silver);
                    Add($"  After: {d.GetValueOrDefault("After")}", Silver);
                }
                break;
            case 5:
                Kv("PostgreSQL", r["pg.version"]);
                Kv("nginx", r["nginx.version"]);
                Add("待ち受け (ポート / 持ち主):", Sky);
                foreach (var l in r.Listeners) Add($"  {l.Port,5} {l.Address} {(l.Owner.Length > 0 ? l.Owner : "(このディストリからは見えない)")}", l.Owner.Length > 0 ? White : Slate);
                Add("プロセス (PID / 親 / ユーザー):", Sky);
                foreach (var p in r.MwProcs) Add($"  {p.Pid,5} {p.Ppid,5} {p.User,-8} {p.Args}", Silver);
                if (r.ZabbixTypes.Count > 0)
                {
                    Add("zabbix_server の種類:", Sky);
                    foreach (var z in r.ZabbixTypes) Add($"  {z.Count,2} {z.Type}", Silver);
                }
                break;
            case 6:
                for (var i = 0; i < ProbeScript.Experiments.Count; i++)
                {
                    var e = ProbeScript.Experiments[i];
                    var has = r.Experiments.TryGetValue(e.Id, out var res);
                    Add($"{i + 1}. {e.Title}", has ? Green : White);
                    Add($"   {Summary(e.Id, res ?? [])}", has ? Silver : Slate);
                }
                break;
        }
        return list;
    }

    /// <summary>実験の結果を 1 行で。</summary>
    public static string Summary(string id, IReadOnlyList<string> lines)
    {
        if (lines.Count == 0) return "まだ実行していません";
        if (ExperimentReader.Error(lines) is { Length: > 0 } err) return "実行できず: " + err;
        switch (id)
        {
            case "pgfork":
                var f = ExperimentReader.PgFork(lines);
                return f is null ? "結果を読めません" : $"postmaster {f.Postmaster} → 新しいバックエンド {f.Backend}{(f.BackendIsChild ? " (子として確認)" : "")} / 子 {f.Before}→{f.Children.Count}→{f.After}";
            case "dd":
                var d = ExperimentReader.Dd(lines);
                return d is null ? "結果を読めません" : $"{d.Device}: 読み取り +{d.Reads} 回 / {d.Megabytes:0.0}MB / {d.Ms}ms / HYP +{d.Irq.GetValueOrDefault("HYP")}";
            case "udev":
                var p = ExperimentReader.UdevProps(lines);
                var a = ExperimentReader.UdevAliases(lines);
                return $"{p.GetValueOrDefault("DEVNAME", "?")} ID_BUS={p.GetValueOrDefault("ID_BUS", "?")} / modalias → ドライバー {a.Count(x => x.Resolved.Length > 0)}/{a.Count} 件引けた";
            case "web":
                return string.Join(" / ", ExperimentReader.Web(lines).Select(w => $"{w.Port}:{(w.Code > 0 ? w.Code.ToString() : "なし")}{(w.OwnerVisible ? "" : "(持ち主見えず)")}"));
            case "order":
                var ev = ExperimentReader.Order(lines);
                return ev.Count == 0 ? "結果を読めません" : $"{ev.Count} 件: {ev[0].Time:0.00}秒 {ev[0].Text} … {ev[^1].Time:0.00}秒 {ev[^1].Text}";
            default:
                return string.Join(" ", lines);
        }
    }

    /// <summary>比較タブの表 (行見出し, 各ディストリの値)。</summary>
    public (IReadOnlyList<string> Columns, IReadOnlyList<(string Label, IReadOnlyList<string> Values)> Rows) CompareTable()
    {
        var rs = Game.Lab.Results.Where(r => r.IsComplete).Take(4).ToList();
        (string Label, Func<ProbeResult, string> Get)[] rows =
        [
            ("カーネル", r => r.KernelRelease.Split('-')[0]),
            ("PID 1", r => r.Pid1IsSystemd ? $"systemd {r.SystemdVersion}" : r["pid1.exe"]),
            ("PID 1 誕生", r => r.DistroStart is { } s ? $"{s:0.0}s" : ""),
            ("ルート", r => r.RootDev.Replace("/dev/", "")),
            ("pid NS", r => r.PidNs),
            ("net NS", r => r.NetNs),
            ("udevd", r => r.UdevRunning ? "動作中" : "なし"),
            ("起動時間", r => r.UserspaceSeconds is { } u ? $"{u:0.00}s" : ""),
            ("PostgreSQL", r => r.Master("postgres") is not null ? r["pg.version"].Split(' ').Last() : ""),
        ];
        return (rs.Select(r => r.Distro).ToList(),
            rows.Select(row => (row.Label, (IReadOnlyList<string>)rs.Select(r => row.Get(r) is { Length: > 0 } v ? v : "-").ToList())).ToList());
    }

    private void DrawCompare(PixelCanvas c)
    {
        var (cols, rows) = CompareTable();
        if (cols.Count == 0)
        {
            c.Text("比べる結果がありません", 114, 36, Orange, FontSize.Small);
            return;
        }
        var colW = 210 / cols.Count;
        for (var j = 0; j < cols.Count; j++)
            c.Text(PixelCanvas.Ellipsis(cols[j], colW - 4, FontSize.Small), 168 + j * colW, 34, Yellow, FontSize.Small);
        for (var i = 0; i < rows.Count; i++)
        {
            var y = 44 + i * 10;
            c.Text(rows[i].Label, 114, y, Sky, FontSize.Small);
            for (var j = 0; j < cols.Count; j++)
            {
                var v = rows[i].Values[j];
                var differs = rows[i].Values.Distinct().Count() > 1;
                c.Text(PixelCanvas.Ellipsis(v, colW - 4, FontSize.Small), 168 + j * colW, y, differs ? Orange : White, FontSize.Small);
            }
        }
        c.Text(Game.Lab.SharedNet ? "NS = 名前空間。net は全部同じ・橙 = 違う所" : "橙 = ディストリで違う所", 114, 136, Green, FontSize.Small);
    }
    /*================================================================ 操作 */

    public override void Key(Keys key)
    {
        switch (key)
        {
            case Keys.Up:
                SelectDistro(_sel - 1);
                _scroll = 0;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Down:
                SelectDistro(_sel + 1);
                _scroll = 0;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Left:
                Tab = (Tab + Tabs.Length - 1) % Tabs.Length;
                _scroll = 0;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.Right:
            case Keys.Tab:
                Tab = (Tab + 1) % Tabs.Length;
                _scroll = 0;
                Game.Sfx.Play(Sound.Select);
                break;
            case Keys.PageDown:
                _scroll += 8;
                break;
            case Keys.PageUp:
                _scroll = Math.Max(0, _scroll - 8);
                break;
            case Keys.Enter:
            case Keys.Space:
                if (Selected is { } d) RunProbe([d]);
                break;
            case Keys.A:
                RunProbe(_distros);
                break;
            case >= Keys.D1 and <= Keys.D5:
                if (Tab == 6) RunExperiment(key - Keys.D1);
                break;
            case >= Keys.NumPad1 and <= Keys.NumPad5:
                if (Tab == 6) RunExperiment(key - Keys.NumPad1);
                break;
            case Keys.Escape:
                Game.Go(_back());
                break;
        }
    }

    public override void Click(int x, int y, MouseButtons button)
    {
        if (x < 106 && y >= 34 && y < 34 + 110)
        {
            SelectDistro((y - 34) / 11);
            _scroll = 0;
            return;
        }
        if (y >= 16 && y < 28)
        {
            var tx = 110;
            for (var i = 0; i < Tabs.Length; i++)
            {
                var w = PixelCanvas.Measure(Tabs[i], FontSize.Small) + 6;
                if (x >= tx && x < tx + w)
                {
                    Tab = i;
                    _scroll = 0;
                    return;
                }
                tx += w + 1;
            }
        }
        if (button == MouseButtons.Right) Game.Go(_back());
    }
}
