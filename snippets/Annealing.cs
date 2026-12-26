// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.1.0/snippets/Annealing.cs
// 最大化なら Accept(newScore - score)、最小化なら Accept(cost - newCost)。
public sealed class Annealing
{
    const int Size = 1 << 16;
    static readonly double[] thresholds = Build();
    static double[] Build()
    {
        var a = new double[Size];
        for (int i = 0; i < Size; ++i)
            a[i] = -System.Math.Log((i + 0.5) / Size);
        return a;
    }

    readonly double start, logStart, logEnd;
    uint random;
    public double Temperature { get; private set; }

    public Annealing(double startTemp, double endTemp, uint seed = 123456789)
    {
        if (!(startTemp > 0 && endTemp > 0 && double.IsFinite(startTemp) && double.IsFinite(endTemp)))
            throw new System.ArgumentOutOfRangeException();
        start = Temperature = startTemp;
        logStart = System.Math.Log(startTemp);
        logEnd = System.Math.Log(endTemp);
        random = seed == 0 ? 1u : seed;
        _ = thresholds.Length;
    }

    // 進捗 [0,1]。例えば 256 試行に一度だけ呼ぶ。幾何冷却。
    public void Update(double progress)
    {
        double t = System.Math.Clamp(progress, 0, 1);
        Temperature = t == 0 ? start : System.Math.Exp(logStart + (logEnd - logStart) * t);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public bool Accept(double gain)
    {
        return gain >= 0 || -gain < DrawLossLimit();
    }

    // 近傍ごとに一度だけ引く。悪化幅の下界が limit 以上になったら評価を打ち切れる。
    // 最終判定は loss < limit。同じ近傍に Accept を再度呼ばない。
    public double DrawLossLimit()
    {
        uint x = random;
        x ^= x << 13;
        x ^= x >> 17;
        random = x ^= x << 5;
        return Temperature * thresholds[x >> 16];
    }
}
