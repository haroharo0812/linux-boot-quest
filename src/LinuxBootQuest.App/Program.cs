using LinuxBootQuest.App.Engine;
using LinuxBootQuest.Core.Game;
using LinuxBootQuest.Core.Lab;

namespace LinuxBootQuest.App;

internal static class Program
{
    /// <summary>
    /// 起動。引数:
    ///   --shots &lt;フォルダ&gt;   全画面を PNG に書き出して終了 (窓は開かず、この PC も調べない)
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        var shots = Array.IndexOf(args, "--shots");
        if (shots >= 0 && shots + 1 < args.Length)
        {
            Shots.Run(Path.GetFullPath(args[shots + 1]), LabSnapshot.Bundled());
            return 0;
        }

        var progressPath = GameProgress.DefaultPath;
        var labPath = LabSnapshot.DefaultPath;
        using var game = new Game(GameProgress.Load(progressPath), progressPath, LabSnapshot.LoadOrBundled(labPath), labPath);
        Application.Run(new GameForm(game));
        return 0;
    }
}
