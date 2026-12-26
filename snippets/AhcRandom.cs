// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.3.0/snippets/AhcRandom.cs
#region 【固定】AhcRandom 本体 ｜ Myon の外にそのまま貼る
// 【呼び出し側】乱数の種と候補数を決める。インスタンスはループ外で作る。
// 例: var rnd = new AhcRandom(42); var (i, j) = rnd.Pair(n); var ids = rnd.Sample(n, k);
// 固定 seed。Next の上限は含まない。
public sealed class AhcRandom
{
    ulong state;
    public AhcRandom(ulong seed = 1) => state = seed;

    // SplitMix64
    public ulong NextULong()
    {
        unchecked
        {
            ulong z = state += 0x9e3779b97f4a7c15UL;
            z = (z ^ (z >> 30)) * 0xbf58476d1ce4e5b9UL;
            z = (z ^ (z >> 27)) * 0x94d049bb133111ebUL;
            return z ^ (z >> 31);
        }
    }
    public double NextDouble() => (NextULong() >> 11) * (1.0 / (1UL << 53));
    public int Next(int n)
    {
        if (n <= 0) throw new System.ArgumentOutOfRangeException(nameof(n));
        ulong x = (NextULong() >> 32) * (uint)n;
        if ((uint)x < (uint)n)
        {
            uint limit = unchecked(0u - (uint)n) % (uint)n;
            while ((uint)x < limit) x = (NextULong() >> 32) * (uint)n;
        }
        return (int)(x >> 32);
    }
    public (int i, int j) Pair(int n)
    {
        int i = Next(n), j = Next(n - 1);
        return (i, j < i ? j : j + 1);
    }
    // [0, n) から重複なしで k 個。順序もランダム。0 <= k <= n。
    public int[] Sample(int n, int k)
    {
        if (n < 0 || k < 0 || k > n) throw new System.ArgumentOutOfRangeException();
        var result = new int[k];
        Sample(n, result);
        return result;
    }

    // 両端を含む。例: SampleInclusive(1, n, k) で 1～n から k 個。
    public int[] SampleInclusive(int min, int max, int k)
    {
        long count = (long)max - min + 1;
        if (count < 1 || count > int.MaxValue) throw new System.ArgumentOutOfRangeException();
        var result = Sample((int)count, k);
        for (int i = 0; i < k; ++i) result[i] += min;
        return result;
    }

    System.Collections.Generic.Dictionary<int, int>? swaps;

    // 配列や stackalloc の Span を使い回す。出力の長さが k。
    public void Sample(int n, System.Span<int> output)
    {
        int k = output.Length;
        if (k > n) throw new System.ArgumentOutOfRangeException(nameof(n));
        if (k == n)
        {
            for (int i = 0; i < k; ++i)
            {
                int j = Next(i + 1);
                if (j != i) output[i] = output[j];
                output[j] = i;
            }
            return;
        }
        if (k <= 8)
        {
            // 候補を 1 個ずつ増やす。既出の値を引いたら、その位置を新候補に置き換える。
            for (int i = 0; i < k; ++i)
            {
                int last = n - k + i;
                int x = Next(last + 1);
                for (int j = 0; j < i; ++j)
                    if (output[j] == x) { output[j] = last; break; }
                output[i] = x;
            }
            return;
        }
        // 部分 Fisher–Yates。仮想配列の変更箇所だけ保持し、n が巨大でも期待 O(k)。
        var map = swaps ??= new System.Collections.Generic.Dictionary<int, int>(k);
        for (int i = 0; i < k; ++i)
        {
            int last = n - 1 - i;
            int j = Next(last + 1);
            output[i] = map.TryGetValue(j, out int x) ? x : j;
            map[j] = map.TryGetValue(last, out int y) ? y : last;
        }
        map.Clear();
    }

    public void Shuffle<T>(T[] a)
    {
        for (int i = a.Length - 1; i > 0; --i)
        {
            int j = Next(i + 1);
            (a[i], a[j]) = (a[j], a[i]);
        }
    }
}
#endregion
