// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.3.0/snippets/Hungarian.cs
#region 【固定】Hungarian 本体 ｜ Myon の外にそのまま貼る
// 【呼び出し側】各ペアのコストを long[,] に詰める。
// 例: var (total, column) = Hungarian.Solve(cost); // i 行の相手は column[i]
// n 行 m 列 (n <= m)。各行に異なる列を割り当て総コストを最小化。O(n^2 m)。
// 負コスト可。中間値・合計が long に収まる範囲で使う。全辺が存在する前提。
public static class Hungarian
{
    public static (long Cost, int[] Column) Solve(long[,] cost)
    {
        int n = cost.GetLength(0), m = cost.GetLength(1);
        if (n > m) throw new System.ArgumentException("rows > columns");
        var u = new long[n + 1];
        var v = new long[m + 1];
        var row = new int[m + 1];
        var prev = new int[m + 1];
        var dist = new long[m + 1];
        var used = new bool[m + 1];
        for (int i = 1; i <= n; ++i)
        {
            row[0] = i;
            System.Array.Fill(dist, long.MaxValue);
            System.Array.Clear(used);
            int j = 0;
            do
            {
                used[j] = true;
                int a = row[j], next = 0;
                long delta = long.MaxValue;
                for (int k = 1; k <= m; ++k)
                {
                    if (used[k]) continue;
                    long d = cost[a - 1, k - 1] - u[a] - v[k];
                    if (d < dist[k] || j == 0) { dist[k] = d; prev[k] = j; }
                    if (next == 0 || dist[k] < delta) { delta = dist[k]; next = k; }
                }
                for (int k = 0; k <= m; ++k)
                {
                    if (used[k]) { u[row[k]] += delta; v[k] -= delta; }
                    else dist[k] -= delta;
                }
                j = next;
            } while (row[j] != 0);
            while (j != 0)
            {
                int k = prev[j];
                row[j] = row[k];
                j = k;
            }
        }
        var col = new int[n];
        for (int j = 1; j <= m; ++j)
            if (row[j] != 0) col[row[j] - 1] = j - 1;
        return (-v[0], col);
    }
}
#endregion
