// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.3.0/snippets/VisitStamp.cs
#region 【固定】VisitStamp 本体 ｜ Myon の外にそのまま貼る
// 【呼び出し側】頂点数を決め、探索ごとに Clear、初訪問時の処理を書く。
// 例: var seen = new VisitStamp(n); seen.Clear(); if (seen.Add(v)) Visit(v);
// BFS などの訪問配列。Clear は世代を進めるだけ（約21億回に一度だけ全消去）。
public sealed class VisitStamp
{
    readonly int[] stamp;
    int generation = 1;
    public VisitStamp(int n) => stamp = new int[n];
    public bool Seen(int i) => stamp[i] == generation;
    public bool Add(int i)
    {
        if (Seen(i)) return false;
        stamp[i] = generation;
        return true;
    }
    public void Clear()
    {
        if (generation == int.MaxValue)
        {
            System.Array.Clear(stamp);
            generation = 1;
        }
        else ++generation;
    }
}
#endregion
