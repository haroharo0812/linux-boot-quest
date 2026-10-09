using System.Text;
using LinuxBootQuest.Core.Lab;

namespace LinuxBootQuest.Tests;

internal static class Program
{
    /// <summary>
    /// dotnet run                    … 全テストを実行
    /// dotnet run -- --filter Lab    … 名前に Lab を含むものだけ
    /// dotnet run -- --capture &lt;リポジトリのルート&gt;
    ///                               … この PC の WSL を全部調べ (実験も全部)、控え lab-snapshot.json を作り直す
    /// dotnet run -- --make-icon &lt;パス&gt;
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        var cap = Array.IndexOf(args, "--capture");
        if (cap >= 0 && cap + 1 < args.Length)
        {
            Capture(args[cap + 1]);
            return 0;
        }

        if (args.Contains("--facts"))
        {
            // 控えから作った差し込み値と、差し込み後の全台詞を表示する (台本の確認用)
            var facts = new LinuxBootQuest.Core.Content.LabFacts(LabSnapshot.Bundled());
            foreach (var (k, v) in facts.Placeholders()) Console.WriteLine($"{k} = {v}");
            foreach (var st in LinuxBootQuest.Core.Content.StageCatalog.All)
                foreach (var b in st.Beats) Console.WriteLine($"[{b.Scene}] {facts.Fill(b.Text)}");
            return 0;
        }

        var icon = Array.IndexOf(args, "--make-icon");
        if (icon >= 0 && icon + 1 < args.Length)
        {
            IconMaker.Write(args[icon + 1]);
            Console.WriteLine($"アイコンを書き出しました: {args[icon + 1]}");
            return 0;
        }

        var fi = Array.IndexOf(args, "--filter");
        return TestRunner.Run(fi >= 0 && fi + 1 < args.Length ? args[fi + 1] : null);
    }

    private static void Capture(string root)
    {
        var lab = new LabSnapshot { Machine = "作者の PC (Intel N95 / WSL2)" };
        foreach (var d in WslRunner.ListDistros())
        {
            var r = LabSnapshot.Capture(d, withExperiments: true, Console.WriteLine);
            if (!r.IsComplete)
            {
                Console.WriteLine($"  {d}: 不完全なので控えに入れません");
                continue;
            }
            lab.Upsert(r);
        }
        File.WriteAllText(Path.Combine(root, "src", "LinuxBootQuest.Core", "Data", "lab-snapshot.json"), lab.ToJson(), new UTF8Encoding(false));
        Console.WriteLine($"ラボの控え: {lab.Results.Count} ディストリビューション");
    }
}
