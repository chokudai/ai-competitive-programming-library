// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.3.0/snippets/SearchTimer.cs
#region 【固定】SearchTimer 本体 ｜ Myon の外にそのまま貼る
// 【呼び出し側】制限時間をミリ秒で指定し、探索ループに終了判定を置く。
// 例: var timer = new SearchTimer(1800); while (!timer.Expired()) { Step(); }
// 生成時に開始。既存の Stopwatch を使う場合は第2引数に渡す（開始時点からの総予算）。
public sealed class SearchTimer
{
    readonly System.Diagnostics.Stopwatch sw;
    readonly double limit;
    public SearchTimer(double milliseconds, System.Diagnostics.Stopwatch? watch = null)
    {
        if (!(milliseconds > 0)) throw new System.ArgumentOutOfRangeException(nameof(milliseconds));
        sw = watch ?? System.Diagnostics.Stopwatch.StartNew();
        limit = milliseconds;
    }
    public double Elapsed => sw.Elapsed.TotalMilliseconds;
    public double Remaining => System.Math.Max(0, limit - Elapsed);
    public double Progress => System.Math.Min(1, Elapsed / limit);
    public bool Expired() => Elapsed >= limit;
}
#endregion
