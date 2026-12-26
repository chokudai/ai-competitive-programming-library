// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.3.0/snippets/IntSet.cs
#region 【固定】IntSet 本体 ｜ Myon の外にそのまま貼る
// 【呼び出し側】候補の番号を 0 以上 n 未満にして、追加・削除の条件を書く。
// 例: var set = new IntSet(n); set.Add(i); if (set.Contains(i)) set.Remove(i);
// [0, capacity) の集合。追加・削除・存在判定・添字アクセス O(1)。削除で順序は変わる。
// 一様抽出は set[rnd.Next(set.Count)]。空集合に注意。
public sealed class IntSet
{
    readonly int[] values, index;
    public int Count { get; private set; }
    public IntSet(int capacity)
    {
        values = new int[capacity];
        index = new int[capacity];
    }
    public int this[int i] => (uint)i < (uint)Count ? values[i] : throw new System.IndexOutOfRangeException();
    public bool Contains(int v) => index[v] < Count && values[index[v]] == v;
    public void Clear() => Count = 0;
    public bool Add(int v)
    {
        if (Contains(v)) return false;
        index[v] = Count;
        values[Count++] = v;
        return true;
    }
    public bool Remove(int v)
    {
        if (!Contains(v)) return false;
        int i = index[v], last = values[--Count];
        values[i] = last;
        index[last] = i;
        return true;
    }
}
#endregion
