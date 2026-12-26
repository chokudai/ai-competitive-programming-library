// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.3.0/snippets/WeightedPicker.cs
#region 【固定】WeightedPicker 本体 ｜ Myon の外にそのまま貼る
// 【呼び出し側】近傍の重みを指定し、選ばれた番号に対応する操作を書く。
// 例: var pick = new WeightedPicker(7, 2, 1); int kind = pick.Pick(rnd.NextDouble());
// 少数の近傍を重み付きで選ぶ。選択 O(log n)。重み 0 は選ばない。
public sealed class WeightedPicker
{
    readonly double[] prefix;
    public WeightedPicker(params double[] weights)
    {
        prefix = new double[weights.Length];
        double sum = 0;
        for (int i = 0; i < weights.Length; ++i)
        {
            if (weights[i] < 0) throw new System.ArgumentOutOfRangeException(nameof(weights));
            prefix[i] = sum += weights[i];
        }
        if (!(sum > 0 && double.IsFinite(sum))) throw new System.ArgumentException(nameof(weights));
    }
    // picker.Pick(rnd.NextDouble())。u は [0,1)。
    public int Pick(double u)
    {
        if (!(u >= 0 && u < 1)) throw new System.ArgumentOutOfRangeException(nameof(u));
        double x = System.Math.Min(u * prefix[^1], System.Math.BitDecrement(prefix[^1]));
        int l = 0, r = prefix.Length;
        while (l < r)
        {
            int m = (l + r) / 2;
            if (prefix[m] <= x) l = m + 1;
            else r = m;
        }
        return l;
    }
}
#endregion
