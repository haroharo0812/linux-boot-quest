namespace LinuxBootQuest.Core.Content;

/// <summary>
/// 1 コマ分の解説。画面上のアニメーション (Scene) と、下の会話窓に出す台詞の組。
/// 台詞の {key} は <see cref="MachineFacts"/> の値 (この PC で調べた値) に置き換えて表示する。
/// </summary>
public sealed record Beat(string Scene, string Speaker, string Text);

/// <summary>ステージ終わりのクイズ 1 問。Answer は Choices の添字。</summary>
public sealed record QuizQuestion(string Question, string[] Choices, int Answer, string Explanation);

/// <summary>図鑑に載る用語。クリアしたステージの用語だけ読める。</summary>
public sealed record Term(string Word, string Description, int Stage);

public sealed class Stage
{
    public required int No { get; init; }
    public required string Title { get; init; }
    public required string MapName { get; init; }
    public required Phase Phase { get; init; }
    public required string Goal { get; init; }
    public required IReadOnlyList<Beat> Beats { get; init; }
    public required IReadOnlyList<QuizQuestion> Quiz { get; init; }
    public required IReadOnlyList<Term> Terms { get; init; }
}

/// <summary>旅の地方 (電源から順に)。</summary>
public enum Phase
{
    Hardware,
    Firmware,
    Loader,
    Kernel,
    UserMode,
    Middleware,
}

public static class PhaseText
{
    public static string Name(Phase p) => p switch
    {
        Phase.Hardware => "ハード",
        Phase.Firmware => "ファーム",
        Phase.Loader => "ローダー",
        Phase.Kernel => "カーネル",
        Phase.UserMode => "systemd",
        _ => "ミドル・アプリ",
    };
}
