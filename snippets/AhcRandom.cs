// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.0.0/snippets/AhcRandom.cs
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
    public void Shuffle<T>(T[] a)
    {
        for (int i = a.Length - 1; i > 0; --i)
        {
            int j = Next(i + 1);
            (a[i], a[j]) = (a[j], a[i]);
        }
    }
}
