// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.4.0/snippets/RouteOrder.cs
#region 【固定】RouteOrder 本体 ｜ Myon の外にそのまま貼る
// 【呼び出し側】都市番号は 0～n-1。始点・終点の -1 は自由。(a,b) は a を b より先に訪れる。
// 例: var order = new RouteOrder(n, start: 0, before: [(2, 1)]); if (order.CanReverse(l, r)) order.Reverse(l, r);
// 編集用テンプレート: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.4.0/examples/Anneal.cs
public sealed class RouteOrder
{
    // 読み取り用。直接変更すると判定が壊れるので、変更は Reverse 経由で行う。
    public int[] Route { get; }
    public int FirstFree { get; }
    public int FreeCount { get; }
    readonly (int A, int B)[] rules;
    readonly int[] pos, limit;

    public RouteOrder(int n, int start = -1, int end = -1, (int A, int B)[]? before = null)
    {
        if (n < 1 || start < -1 || start >= n || end < -1 || end >= n)
            throw new System.ArgumentOutOfRangeException();
        if (n > 1 && start >= 0 && start == end) throw new System.ArgumentException("Same endpoints");
        FirstFree = start < 0 ? 0 : 1;
        FreeCount = System.Math.Max(0, n - FirstFree - (end < 0 ? 0 : 1));
        rules = before == null ? [] : ((int, int)[])before.Clone();
        Route = new int[n];
        pos = new int[n];
        limit = new int[n];

        // トポロジカルソート。始点を最初に出し、終点は最後まで保留する。
        var adj = new System.Collections.Generic.List<int>?[n];
        var degree = new int[n];
        foreach (var (a, b) in rules)
        {
            if ((uint)a >= (uint)n || (uint)b >= (uint)n) throw new System.ArgumentOutOfRangeException(nameof(before));
            if (a == end || b == start) throw new System.ArgumentException("Endpoint conflicts with precedence");
            (adj[a] ??= new()).Add(b);
            ++degree[b];
        }
        int count = 0;
        if (start >= 0) Route[count++] = start;
        for (int i = 0; i < n; ++i)
            if (i != start && i != end && degree[i] == 0) Route[count++] = i;
        for (int i = 0; i < count; ++i)
        {
            var edges = adj[Route[i]];
            if (edges == null) continue;
            foreach (int v in edges)
                if (--degree[v] == 0 && v != end) Route[count++] = v;
        }
        if (end >= 0 && end != start) Route[count++] = end;
        if (count != n) throw new System.ArgumentException("Cyclic precedence");
        Refresh();
    }

    // 自作の初期解を使う場合。組み込み制約を検査してから差し替える。
    public void SetRoute(int[] route)
    {
        int n = Route.Length;
        if (route.Length != n || (FirstFree > 0 && route[0] != Route[0]) ||
            (FirstFree + FreeCount < n && route[^1] != Route[^1]))
            throw new System.ArgumentException("Wrong length or endpoints");
        var index = new int[n];
        System.Array.Fill(index, -1);
        for (int i = 0; i < n; ++i)
        {
            int v = route[i];
            if ((uint)v >= (uint)n || index[v] >= 0) throw new System.ArgumentException("Not a permutation");
            index[v] = i;
        }
        foreach (var (a, b) in rules)
            if (index[a] >= index[b]) throw new System.ArgumentException("Wrong order");
        System.Array.Copy(route, Route, n);
        Refresh();
    }

    // 区間内に順序制約の両端があれば反転不可。
    // limit[l] は位置 l 以降から出る制約のうち、右端の位置が最小のもの。
    void Refresh()
    {
        if (rules.Length == 0) return;
        int n = Route.Length;
        for (int i = 0; i < n; ++i) { pos[Route[i]] = i; limit[i] = n; }
        foreach (var (a, b) in rules) limit[pos[a]] = System.Math.Min(limit[pos[a]], pos[b]);
        for (int i = n - 2; i >= 0; --i) limit[i] = System.Math.Min(limit[i], limit[i + 1]);
    }

    public bool CanReverse(int l, int r) =>
        FirstFree <= l && l <= r && r < FirstFree + FreeCount && (rules.Length == 0 || r < limit[l]);

    public void Reverse(int l, int r)
    {
        if (!CanReverse(l, r)) throw new System.ArgumentException("Forbidden reversal");
        System.Array.Reverse(Route, l, r - l + 1);
        Refresh();
    }
}
#endregion
