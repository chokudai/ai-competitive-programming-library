// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.3.0/snippets/RollbackUnionFind.cs
#region 【固定】RollbackUnionFind 本体 ｜ Myon の外にそのまま貼る
// 【呼び出し側】頂点数を決め、仮に追加したい辺を指定する。
// 例: var uf = new RollbackUnionFind(n); int mark = uf.Snapshot(); uf.Union(a, b); uf.Rollback(mark);
// int mark = uf.Snapshot(); ... uf.Rollback(mark); で連結状態を復元。
public sealed class RollbackUnionFind
{
    readonly int[] parent;
    readonly System.Collections.Generic.Stack<(int a, int b, int sizeB)> history = new();
    public int Components { get; private set; }
    public RollbackUnionFind(int n)
    {
        Components = n;
        parent = new int[n];
        System.Array.Fill(parent, -1);
    }
    public int Find(int x)
    {
        while (parent[x] >= 0) x = parent[x];
        return x;
    }
    public int Size(int x) => -parent[Find(x)];
    public int Snapshot() => history.Count;
    public bool Union(int a, int b)
    {
        a = Find(a);
        b = Find(b);
        if (a == b) return false;
        if (parent[a] > parent[b]) (a, b) = (b, a);
        history.Push((a, b, parent[b]));
        parent[a] += parent[b];
        parent[b] = a;
        --Components;
        return true;
    }
    public void Rollback(int mark)
    {
        if ((uint)mark > (uint)history.Count) throw new System.ArgumentOutOfRangeException(nameof(mark));
        while (history.Count > mark)
        {
            var (a, b, sizeB) = history.Pop();
            parent[b] = sizeB;
            parent[a] -= sizeB;
            ++Components;
        }
    }
}
#endregion
