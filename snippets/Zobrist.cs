// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.0.0/snippets/Zobrist.cs
// 各位置の値は [0, kinds)。空マスも値として含める。衝突の可能性あり。
public sealed class Zobrist
{
    readonly ulong[,] keys;
    public Zobrist(int length, int kinds, int seed = 1)
    {
        keys = new ulong[length, kinds];
        var rng = new System.Random(seed);
        for (int i = 0; i < length; ++i)
            for (int k = 0; k < kinds; ++k)
                keys[i, k] = (ulong)rng.NextInt64() << 1 | (uint)rng.Next(2);
    }
    public ulong Hash(System.ReadOnlySpan<int> state)
    {
        ulong h = 0;
        for (int i = 0; i < state.Length; ++i) h ^= keys[i, state[i]];
        return h;
    }
    public ulong Change(ulong h, int i, int before, int after) => h ^ keys[i, before] ^ keys[i, after];
}
