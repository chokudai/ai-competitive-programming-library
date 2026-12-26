// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.3.0/snippets/Zobrist.cs
#region 【固定】Zobrist 本体 ｜ Myon の外にそのまま貼る
// 【呼び出し側】盤面の長さと値の種類数を決め、状態変更と同時にハッシュも更新する。
// 例: var z = new Zobrist(board.Length, kinds); ulong h = z.Hash(board); h = z.Change(h, i, board[i], next); board[i] = next;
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
#endregion
