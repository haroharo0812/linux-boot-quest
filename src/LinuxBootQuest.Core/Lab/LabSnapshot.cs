using System.Text.Json;

namespace LinuxBootQuest.Core.Lab;

/// <summary>
/// 実機ラボの結果一式。ラボで取り直すと上書きされ、%APPDATA%\LinuxBootQuest\lab.json に残る。
/// 何も無いときは、作者の PC の WSL で取った控え (埋め込みリソース) を使う。
/// </summary>
public sealed class LabSnapshot
{
    public DateTime CapturedAt { get; set; }
    public string Machine { get; set; } = "";
    public string WslKernel { get; set; } = "";
    public List<ProbeResult> Results { get; set; } = [];

    /// <summary>控え (埋め込み) か、この PC で取ったものか。</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool IsBundled { get; set; }

    public ProbeResult? Find(string distro) => Results.FirstOrDefault(r => r.Distro == distro);

    /// <summary>画面の説明に使う代表 (Ubuntu → 先頭の順)。</summary>
    public ProbeResult? Primary =>
        Results.FirstOrDefault(r => r.OsId == "ubuntu" && r.IsComplete) ?? Results.FirstOrDefault(r => r.IsComplete) ?? Results.FirstOrDefault();

    /// <summary>keyword のマスタープロセス (親が PID 1) を持つ最初のディストリ。</summary>
    public ProbeResult? WithMaster(string keyword) => Results.Where(r => r.IsComplete).FirstOrDefault(r => r.Master(keyword) is not null);

    /// <summary>critical-chain が取れた最初のディストリ (ミドルウェアのあるものを優先)。</summary>
    public ProbeResult? WithChain => Results.Where(r => r.IsComplete && r.CriticalChain.Count > 0).OrderByDescending(r => r.ActiveUnits.Count).FirstOrDefault();

    /// <summary>全ディストリが同じネットワーク名前空間を使っているか。</summary>
    public bool SharedNet => Results.Count > 1 && Results.Select(r => r.NetNs).Distinct().Count() == 1 && Results[0].NetNs.Length > 0;

    /// <summary>PID 名前空間がディストリごとに別か。</summary>
    public bool SeparatePid => Results.Count > 1 && Results.Select(r => r.PidNs).Distinct().Count() == Results.Count;

    /// <summary>systemd の無い (または PID 1 が別物の) ディストリビューションの例。</summary>
    public ProbeResult? NonSystemdPid1 => Results.FirstOrDefault(r => r.IsComplete && !r.Pid1IsSystemd);

    /// <summary>全部が同じカーネルで動いているか (WSL ならそうなる)。</summary>
    public bool SharedKernel => Results.Count > 1 && Results.Select(r => r.KernelRelease).Distinct().Count() == 1;

    public void Upsert(ProbeResult r)
    {
        var old = Results.FindIndex(x => x.Distro == r.Distro);
        if (old >= 0)
        {
            // 実験の結果は残す
            foreach (var (k, v) in Results[old].Experiments)
                if (!r.Experiments.ContainsKey(k)) r.Experiments[k] = v;
            Results[old] = r;
        }
        else Results.Add(r);
        CapturedAt = DateTime.Now;
        if (r.KernelRelease.Length > 0) WslKernel = r.KernelRelease;
    }

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static LabSnapshot FromJson(string json) => JsonSerializer.Deserialize<LabSnapshot>(json, Json) ?? new LabSnapshot();

    public static LabSnapshot Bundled()
    {
        using var s = typeof(LabSnapshot).Assembly.GetManifestResourceStream("lab-snapshot.json");
        if (s is null) return new LabSnapshot { IsBundled = true };
        using var r = new StreamReader(s);
        var snap = FromJson(r.ReadToEnd());
        snap.IsBundled = true;
        return snap;
    }

    public static string DefaultPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LinuxBootQuest", "lab.json");

    /// <summary>この PC で取った結果があればそれ、無ければ控え。</summary>
    public static LabSnapshot LoadOrBundled(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                var s = FromJson(File.ReadAllText(path));
                if (s.Results.Count > 0) return s;
            }
        }
        catch
        {
            /* 壊れていたら控えで */
        }
        return Bundled();
    }

    public void Save(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, ToJson());
        }
        catch
        {
            /* 保存できなくても続ける */
        }
    }

    /// <summary>1 つのディストリビューションで診断と全実験を流す。</summary>
    public static ProbeResult Capture(string distro, bool withExperiments, Action<string>? progress = null)
    {
        progress?.Invoke($"{distro}: 診断中…");
        var run = WslRunner.Run(distro, ProbeScript.Probe, asRoot: true);
        var r = ProbeResult.Parse(distro, run.Output, DateTime.Now);
        if (!withExperiments) return r;
        foreach (var e in ProbeScript.Experiments)
        {
            progress?.Invoke($"{distro}: {e.Title}…");
            r.Experiments[e.Id] = RunExperiment(distro, e);
        }
        return r;
    }

    public static List<string> RunExperiment(string distro, ProbeScript.Experiment e)
    {
        var run = WslRunner.Run(distro, e.Script, asRoot: true, timeoutMs: 60_000);
        var lines = ProbeResult.ParseExperiment(run.Output);
        if (run.TimedOut) lines.Add("error=時間切れ");
        return lines;
    }
}
