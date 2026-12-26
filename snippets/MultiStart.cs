// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.3.0/snippets/MultiStart.cs
#region 【固定】MultiStart 本体 ｜ Myon の外にそのまま貼る
// 【呼び出し側】Solve が進捗を確認しながら探索し、独立した (解, 評価値) を返すようにする。
// 例: var best = MultiStart.Run<State>(4, 1800, (i, progress) => Solve(i, progress));
// 総時間を残り回数で配分。run は (試行番号, その試行の進捗関数) を受け取る。
// 最大化。各試行は独立した解を返す（同じ配列を使い回す場合は複製する）。
public static class MultiStart
{
    public static (T Solution, double Score) Run<T>(int count, double milliseconds,
        System.Func<int, System.Func<double>, (T Solution, double Score)> run)
    {
        if (count < 1 || !(milliseconds > 0)) throw new System.ArgumentOutOfRangeException();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        (T Solution, double Score) best = default;
        for (int i = 0; i < count; ++i)
        {
            double start = sw.Elapsed.TotalMilliseconds;
            if (i > 0 && start >= milliseconds) break;
            double duration = (milliseconds - start) / (count - i);
            double Progress() => duration <= 0 ? 1 :
                System.Math.Min(1, (sw.Elapsed.TotalMilliseconds - start) / duration);
            var candidate = run(i, Progress);
            if (i == 0 || candidate.Score > best.Score) best = candidate;
        }
        return best;
    }
}
#endregion
