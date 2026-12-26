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
