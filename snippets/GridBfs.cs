// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.3.0/snippets/GridBfs.cs
#region 【固定】GridBfs 本体 ｜ Myon の外にそのまま貼る
// 【呼び出し側】高さ・幅・壁判定・始点を指定する。
// 例: var bfs = new GridBfs(h, w, i => wall[i]); bfs.Run([start]); var path = bfs.Path(goal);
// 頂点番号 y * W + x。上下左右。壁は初期化時に除外、辺の通行条件は探索ごとに指定可能。
public sealed class GridBfs
{
    public readonly int[][] Neighbors;
    public readonly int[] Dist, Parent;
    readonly int[] queue;
    public GridBfs(int h, int w, System.Func<int, bool>? wall = null)
    {
        int n = h * w;
        Neighbors = new int[n][];
        Dist = new int[n];
        Parent = new int[n];
        queue = new int[n];
        var a = new System.Collections.Generic.List<int>(4);
        for (int i = 0; i < n; ++i)
        {
            a.Clear();
            if (!(wall?.Invoke(i) ?? false))
            {
                if (i >= w) a.Add(i - w);
                if (i + w < n) a.Add(i + w);
                if (i % w > 0) a.Add(i - 1);
                if (i % w + 1 < w) a.Add(i + 1);
                if (wall != null) a.RemoveAll(v => wall(v));
            }
            Neighbors[i] = a.ToArray();
        }
        System.Array.Fill(Dist, -1);
    }
    // 始点は通行可能な頂点を渡す。未到達は -1。
    public void Run(System.ReadOnlySpan<int> starts, System.Func<int, int, bool>? canMove = null)
    {
        System.Array.Fill(Dist, -1);
        System.Array.Fill(Parent, -1);
        int tail = 0;
        foreach (int s in starts)
        {
            if (Dist[s] >= 0) continue;
            Dist[s] = 0;
            queue[tail++] = s;
        }
        for (int i = 0; i < tail; ++i)
        {
            int v = queue[i];
            foreach (int u in Neighbors[v])
            {
                if (Dist[u] >= 0 || !(canMove?.Invoke(v, u) ?? true)) continue;
                Dist[u] = Dist[v] + 1;
                Parent[u] = v;
                queue[tail++] = u;
            }
        }
    }
    // 始点と終点を含む。到達不能なら空。
    public int[] Path(int goal)
    {
        var path = new int[Dist[goal] + 1];
        for (int i = path.Length - 1; i >= 0; --i)
        {
            path[i] = goal;
            goal = Parent[goal];
        }
        return path;
    }
}
#endregion
