// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.1.0/snippets/VisitStamp.cs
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
