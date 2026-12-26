// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.4.0/examples/Anneal.cs
// 【編集】①～④ を自分の問題に置き換える。改善量はプラスが良い。
// 【調整】経路・時間・温度・乱数種。 【固定】Main の探索ループと末尾のクラスはそのまま。
// 例題: 対称巡回セールスマン問題。入力 N と N 組の座標。出力は 0 始まりの巡回順。
public class Myon
{
    #region 【調整】経路・時間・温度・乱数種
    const bool Closed = true;         // true: 最後に始点へ戻る。false: 全点を訪れたら終了
    const int Start = -1, End = -1;   // 固定する都市番号。-1 は自由。End は帰還前の最後の都市
    static readonly (int, int)[] Before = []; // 例: [(2, 1), (1, 3)] なら 2 → 1 → 3 の順
    const int LimitMs = 1800;
    const double StartTemp = 100, EndTemp = 0.1;
    static readonly AhcRandom rnd = new AhcRandom(42);
    #endregion

    #region 【編集】① 入力・初期解・ベスト解
    static int n;
    static double[] x = null!, y = null!;
    static RouteOrder order = null!;
    static int[] route => order.Route;
    static int[] best = null!;
    static double cost, bestCost;
    static double D(int a, int b)
    {
        double dx = x[a] - x[b], dy = y[a] - y[b];
        return System.Math.Sqrt(dx * dx + dy * dy);
    }

    // 探索できる場合は true。false の場合は初期解を出力する。
    static bool Init()
    {
        var input = System.Console.In.ReadToEnd().Split((char[]?)null, System.StringSplitOptions.RemoveEmptyEntries);
        int at = 0;
        int Read() => int.Parse(input[at++]);
        n = Read();
        x = new double[n];
        y = new double[n];
        order = new RouteOrder(n, Start, End, Before);
        for (int i = 0; i < n; ++i)
        {
            x[i] = Read();
            y[i] = Read();
        }
        // 自作の初期解があればここで order.SetRoute(initialRoute);
        cost = 0;
        for (int i = 1; i < n; ++i) cost += D(route[i - 1], route[i]);
        if (Closed && n > 1) cost += D(route[^1], route[0]);
        bestCost = cost;
        best = (int[])route.Clone();
        return order.FreeCount >= 2 && n >= (Closed ? 4 : 3);
    }
    #endregion

    #region 【任意】問題固有の反転条件
    // 組み込みの始点・終点・順序チェックを通った後に呼ばれる。route はまだ反転前。
    // 例: 都市 5 を位置 2 に固定するなら、初期解もその条件を満たした上で
    // return r < 2 || l > 2 || l + r == 4; とする。
    static bool ExtraAllowed(int l, int r) => true;
    #endregion

    #region 【編集】② 近傍生成・差分評価
    readonly record struct Move(int L, int R, double Gain);
    // 無効な候補なら null。ここではまだ状態を変更しない。
    // Gain は最小化なら旧コスト − 新コスト、最大化なら新評価 − 旧評価。
    static Move? Propose()
    {
        var (l, r) = rnd.Pair(order.FreeCount);
        l += order.FirstFree;
        r += order.FirstFree;
        if (l > r) (l, r) = (r, l);
        if (r - l == n - 1 || (Closed && r - l == n - 2)) return null; // 距離不変
        if (!order.CanReverse(l, r) || !ExtraAllowed(l, r)) return null;
        double gain = TwoOpt.Gain(route, l, r, D, Closed);
        return new Move(l, r, gain);
    }
    #endregion

    #region 【編集】③ 受理時の更新・最良解の保存
    static void Apply(Move m)
    {
        order.Reverse(m.L, m.R);
        cost -= m.Gain;
        if (cost < bestCost)
        {
            bestCost = cost;
            System.Array.Copy(route, best, n);
        }
    }
    #endregion

    #region 【編集】④ 出力
    static void Output() => System.Console.WriteLine(string.Join(" ", best));
    #endregion

    #region 【固定】探索ループ
    public static void Main()
    {
        var timer = new SearchTimer(LimitMs);
        var sa = new Annealing(StartTemp, EndTemp);
        if (Init())
        {
            for (int iter = 0; ; ++iter)
            {
                if ((iter & 255) == 0)
                {
                    double progress = timer.Progress;
                    if (progress >= 1) break;
                    sa.Update(progress);
                }
                if (Propose() is Move m && sa.Accept(m.Gain)) Apply(m);
            }
        }
        Output();
    }
    #endregion
}
// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.4.0/snippets/Annealing.cs
#region 【固定】Annealing 本体 ｜ Myon の外にそのまま貼る
// 【呼び出し側】近傍と改善量を計算し、受理したときの更新と最良解の保存を書く。
// 例: var sa = new Annealing(100, 0.1); // ループ内で sa.Update(progress); if (sa.Accept(gain)) Apply();
// 編集用テンプレート: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.4.0/examples/Anneal.cs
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
#endregion
// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.3.0/snippets/SearchTimer.cs
#region 【固定】SearchTimer 本体 ｜ Myon の外にそのまま貼る
// 【呼び出し側】制限時間をミリ秒で指定し、探索ループに終了判定を置く。
// 例: var timer = new SearchTimer(1800); while (!timer.Expired()) { Step(); }
// 生成時に開始。既存の Stopwatch を使う場合は第2引数に渡す（開始時点からの総予算）。
public sealed class SearchTimer
{
    readonly System.Diagnostics.Stopwatch sw;
    readonly double limit;
    public SearchTimer(double milliseconds, System.Diagnostics.Stopwatch? watch = null)
    {
        if (!(milliseconds > 0)) throw new System.ArgumentOutOfRangeException(nameof(milliseconds));
        sw = watch ?? System.Diagnostics.Stopwatch.StartNew();
        limit = milliseconds;
    }
    public double Elapsed => sw.Elapsed.TotalMilliseconds;
    public double Remaining => System.Math.Max(0, limit - Elapsed);
    public double Progress => System.Math.Min(1, Elapsed / limit);
    public bool Expired() => Elapsed >= limit;
}
#endregion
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
// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.4.0/snippets/TwoOpt.cs
#region 【固定】TwoOpt 本体 ｜ Myon の外にそのまま貼る
// 【呼び出し側】巡回順 route、対称距離関数 D と区間 [l,r] を用意する。
// 例: double gain = TwoOpt.Gain(route, l, r, D); if (gain > 0) System.Array.Reverse(route, l, r-l+1);
// closed=true は閉路、false は最後から始点へ戻らない経路。対称コスト専用。閉路末尾に始点を重複して置かない。[l, r] を反転。
// gain > 0 なら短縮。sa.Accept(gain) なら System.Array.Reverse(route, l, r-l+1)。
public static class TwoOpt
{
    public static double Gain(int[] route, int l, int r, System.Func<int, int, double> distance, bool closed = true)
    {
        int n = route.Length;
        if (l < 0 || l > r || r >= n) throw new System.ArgumentOutOfRangeException();
        if (l == r || r - l == n - 1 || (closed && r - l == n - 2)) return 0;
        int b = route[l], c = route[r];
        double gain = 0;
        if (l > 0 || closed)
        {
            int a = route[l == 0 ? n - 1 : l - 1];
            gain += distance(a, b) - distance(a, c);
        }
        if (r + 1 < n || closed)
        {
            int d = route[r + 1 == n ? 0 : r + 1];
            gain += distance(c, d) - distance(b, d);
        }
        return gain;
    }
    // 順序制約や終点固定は検査しない。RouteOrder.Route には直接使わない。
    // 4 区間 ABCD → ADCB。局所解を抜けるためのキック。0 < a < b < c < n。
    public static void DoubleBridge(int[] route, int a, int b, int c)
    {
        int n = route.Length;
        if (!(0 < a && a < b && b < c && c < n)) throw new System.ArgumentOutOfRangeException();
        System.Array.Reverse(route, a, b - a);
        System.Array.Reverse(route, b, c - b);
        System.Array.Reverse(route, c, n - c);
        System.Array.Reverse(route, a, n - a);
    }
}
#endregion
// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.4.0/snippets/RouteOrder.cs
#region 【固定】RouteOrder 本体 ｜ Myon の外にそのまま貼る
// 【呼び出し側】都市番号は 0～n-1。始点・終点の -1 は自由。(a,b) は a を b より先に訪れる。
// 例: var order = new RouteOrder(n, start: 0, before: [(2, 1)]); if (order.CanReverse(l, r)) order.Reverse(l, r);
// 編集用テンプレート: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.4.0/examples/Anneal.cs
public sealed class RouteOrder
{
    // 読み取り用。直接変更すると判定が壊れるので、変更は Reverse 経由で行う。
    public int[] Route { get; }
    public int FirstFree { get; }
    public int FreeCount { get; }
    readonly (int A, int B)[] rules;
    readonly int[] pos, limit;

    public RouteOrder(int n, int start = -1, int end = -1, (int A, int B)[]? before = null)
    {
        if (n < 1 || start < -1 || start >= n || end < -1 || end >= n)
            throw new System.ArgumentOutOfRangeException();
        if (n > 1 && start >= 0 && start == end) throw new System.ArgumentException("Same endpoints");
        FirstFree = start < 0 ? 0 : 1;
        FreeCount = System.Math.Max(0, n - FirstFree - (end < 0 ? 0 : 1));
        rules = before == null ? [] : ((int, int)[])before.Clone();
        Route = new int[n];
        pos = new int[n];
        limit = new int[n];

        // トポロジカルソート。始点を最初に出し、終点は最後まで保留する。
        var adj = new System.Collections.Generic.List<int>?[n];
        var degree = new int[n];
        foreach (var (a, b) in rules)
        {
            if ((uint)a >= (uint)n || (uint)b >= (uint)n) throw new System.ArgumentOutOfRangeException(nameof(before));
            if (a == end || b == start) throw new System.ArgumentException("Endpoint conflicts with precedence");
            (adj[a] ??= new()).Add(b);
            ++degree[b];
        }
        int count = 0;
        if (start >= 0) Route[count++] = start;
        for (int i = 0; i < n; ++i)
            if (i != start && i != end && degree[i] == 0) Route[count++] = i;
        for (int i = 0; i < count; ++i)
        {
            var edges = adj[Route[i]];
            if (edges == null) continue;
            foreach (int v in edges)
                if (--degree[v] == 0 && v != end) Route[count++] = v;
        }
        if (end >= 0 && end != start) Route[count++] = end;
        if (count != n) throw new System.ArgumentException("Cyclic precedence");
        Refresh();
    }

    // 自作の初期解を使う場合。組み込み制約を検査してから差し替える。
    public void SetRoute(int[] route)
    {
        int n = Route.Length;
        if (route.Length != n || (FirstFree > 0 && route[0] != Route[0]) ||
            (FirstFree + FreeCount < n && route[^1] != Route[^1]))
            throw new System.ArgumentException("Wrong length or endpoints");
        var index = new int[n];
        System.Array.Fill(index, -1);
        for (int i = 0; i < n; ++i)
        {
            int v = route[i];
            if ((uint)v >= (uint)n || index[v] >= 0) throw new System.ArgumentException("Not a permutation");
            index[v] = i;
        }
        foreach (var (a, b) in rules)
            if (index[a] >= index[b]) throw new System.ArgumentException("Wrong order");
        System.Array.Copy(route, Route, n);
        Refresh();
    }

    // 区間内に順序制約の両端があれば反転不可。
    // limit[l] は位置 l 以降から出る制約のうち、右端の位置が最小のもの。
    void Refresh()
    {
        if (rules.Length == 0) return;
        int n = Route.Length;
        for (int i = 0; i < n; ++i) { pos[Route[i]] = i; limit[i] = n; }
        foreach (var (a, b) in rules) limit[pos[a]] = System.Math.Min(limit[pos[a]], pos[b]);
        for (int i = n - 2; i >= 0; --i) limit[i] = System.Math.Min(limit[i], limit[i + 1]);
    }

    public bool CanReverse(int l, int r) =>
        FirstFree <= l && l <= r && r < FirstFree + FreeCount && (rules.Length == 0 || r < limit[l]);

    public void Reverse(int l, int r)
    {
        if (!CanReverse(l, r)) throw new System.ArgumentException("Forbidden reversal");
        System.Array.Reverse(Route, l, r - l + 1);
        Refresh();
    }
}
#endregion
