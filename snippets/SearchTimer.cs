// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.0.0/snippets/SearchTimer.cs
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
