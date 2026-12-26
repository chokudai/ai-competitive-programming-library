using System;
using System.Collections.Generic;
using System.Linq;

static void Check(bool ok)
{
    if (!ok) throw new Exception("check failed");
}

// Compare both implementations against an independent sort-based beam.
for (int trial = 0; trial < 500; ++trial)
{
    int width = 1 + trial % 17, depth = trial % 23;
    bool dedup = trial % 2 == 0;
    var initial = new Stack<int>();
    initial.Push(1);
    int Value(int v, int m) => (v * 31 + m * 19 + trial) % 257;
    IEnumerable<int> Children(int v) => Enumerable.Range(0, (v + trial) % 7);
    ulong Key(int v) => (ulong)(v % 11);
    void Expand(Stack<int> state, Action<int, double, ulong> emit)
    {
        foreach (int m in Children(state.Peek()))
        {
            int v = Value(state.Peek(), m);
            emit(m, v, Key(v));
        }
    }
    var layer = new List<int> { 1 };
    int steps = 0;
    while (steps < depth)
    {
        IEnumerable<int> candidates = layer.SelectMany(v => Children(v).Select(m => Value(v, m))).OrderDescending();
        if (dedup) candidates = candidates.DistinctBy(Key);
        var next = candidates.Take(width).ToList();
        if (next.Count == 0) break;
        layer = next;
        steps++;
    }
    int[]? first = null;
    foreach (var mode in new[] { BeamSearch.Mode.Copy, BeamSearch.Mode.Tree })
    {
        var result = BeamSearch.Run<Stack<int>, int>(initial, depth, width, mode, Expand,
            (s, m) => s.Push(Value(s.Peek(), m)), s => new Stack<int>(s.Reverse()),
            (s, m) => s.Pop(), dedup, initialScore: 1);
        Check(result.Moves.Length == steps && result.Score == layer.Max());
        Check(initial.Count == 1 && initial.Peek() == 1);
        int v = 1;
        foreach (int m in result.Moves)
        {
            Check(Children(v).Contains(m));
            v = Value(v, m);
        }
        Check(v == result.Score);
        first ??= result.Moves;
        Check(first.SequenceEqual(result.Moves));
    }
}
int calls = 0;
var one = new int[1];
var path = BeamSearch.Run<int[], int>(one, 30000, 1, BeamSearch.Mode.Tree,
    (s, emit) => emit(1, s[0] + 1, 0), (s, m) => s[0]++, undo: (s, m) => s[0]--,
    stop: () => calls++ == 20000);
Check(path.Score == 20000 && path.Moves.Length == 20000 && one[0] == 0);

var sa = new Annealing(100, 1);
sa.Update(0.5);
Check(Math.Abs(sa.Temperature - 10) < 1e-10 && sa.Accept(0) && sa.Accept(1));
int accepted = 0;
for (int i = 0; i < 1000000; ++i) if (sa.Accept(-10)) accepted++;
Check(Math.Abs(accepted / 1e6 - Math.Exp(-1)) < 0.002);
Console.WriteLine($"SA accepted {accepted}/1000000");

var rnd = new AhcRandom(0);
var set = new IntSet(100);
var reference = new HashSet<int>();
for (int i = 0; i < 20000; ++i)
{
    var (x, y) = rnd.Pair(100);
    Check(x != y && rnd.NextDouble() is >= 0 and < 1);
    if (i % 1000 == 0) { set.Clear(); reference.Clear(); }
    Check(set.Add(x) == reference.Add(x));
    Check(set.Remove(y) == reference.Remove(y));
    Check(set.Count == reference.Count && reference.SetEquals(Enumerable.Range(0, set.Count).Select(j => set[j])));
}
var a = Enumerable.Range(0, 100).ToArray();
rnd.Shuffle(a);
Check(a.Order().SequenceEqual(Enumerable.Range(0, 100)));
var zob = new Zobrist(100, 100);
ulong hash = zob.Hash(a);
for (int i = 0; i < 100; ++i)
{
    hash = zob.Change(hash, i, a[i], 0);
    a[i] = 0;
    Check(hash == zob.Hash(a));
}
var grid = new GridBfs(3, 3, v => v == 4);
grid.Run([0, 8, 0]);
Check(grid.Dist[4] == -1 && grid.Dist[5] == 1 && grid.Path(4).Length == 0);
grid.Run([0], (v, u) => u != 1);
Check(grid.Path(2).SequenceEqual(new[] { 0, 3, 6, 7, 8, 5, 2 }));
var uf = new RollbackUnionFind(4);
uf.Union(0, 1);
int mark = uf.Snapshot();
uf.Union(2, 3);
uf.Union(0, 2);
Check(uf.Size(3) == 4 && !uf.Union(0, 1));
uf.Rollback(mark);
Check(uf.Components == 3 && uf.Size(1) == 2 && uf.Size(3) == 1);
var undo = new UndoArray<int>(2);
undo[1] = 3;
undo.Commit();
undo[1] = 4;
int saved = undo.Mark;
undo[1] = 8;
undo[0] = 9;
undo.Undo(saved);
Check(undo[1] == 4 && undo[0] == 0);
undo.Undo(0);
Check(undo[1] == 3);
var picker = new WeightedPicker(0, 2, 0, 3, 0);
Check(picker.Pick(0) == 1 && picker.Pick(0.4) == 3 && picker.Pick(Math.BitDecrement(1)) == 3);
var visit = new VisitStamp(4);
Check(visit.Add(2) && !visit.Add(2));
visit.Clear();
Check(!visit.Seen(2));
var multi = MultiStart.Run<int>(4, 10000, (i, progress) => (i, -(i-2)*(i-2)));
Check(multi.Solution == 2 && multi.Score == 0);
var s1 = new Annealing(5, 1);
var s2 = new Annealing(5, 1);
for (int t = 0; t < 1000; ++t) Check(s1.Accept(-3) == (3 < s2.DrawLossLimit()));
for (int t = 0; t < 120; ++t)
{
    int n = 1 + rnd.Next(5), m = n + rnd.Next(3);
    var costs = new long[n,m];
    for (int i = 0; i < n; ++i)
        for (int j = 0; j < m; ++j) costs[i,j] = rnd.Next(31) - 15;
    long Brute(int i, int mask) => i == n ? 0 :
        Enumerable.Range(0, m).Where(j => (mask & (1 << j)) == 0)
        .Min(j => costs[i,j] + Brute(i+1, mask | (1 << j)));
    var (c, col) = Hungarian.Solve(costs);
    Check(col.Distinct().Count() == n && c == Brute(0, 0) && c == col.Select((j,i) => costs[i,j]).Sum());
    var tour = Enumerable.Range(0, 10).ToArray();
    rnd.Shuffle(tour);
    double D(int i, int j) => Math.Abs(i - j);
    double Length() => tour.Select((v,i) => D(v,tour[(i+1)%10])).Sum();
    for (int i = 0; i < 10; ++i)
        for (int j = i; j < 10; ++j)
        {
            double expected = Length() - TwoOpt.Gain(tour,i,j,D);
            Array.Reverse(tour,i,j-i+1);
            Check(Length() == expected);
        }
    int[] old = (int[])tour.Clone();
    TwoOpt.DoubleBridge(tour,2,5,9);
    Check(tour.SequenceEqual(old[..2].Concat(old[9..]).Concat(old[5..9]).Concat(old[2..5])));
}
var sampler = new AhcRandom(123);
var mirror = new AhcRandom(123);
foreach (int n in new[] { 0, 1, 2, 8, 9, 10, 30, 100, int.MaxValue })
{
    for (int k = 0; k <= Math.Min(n, 100); ++k)
    {
        var buf = new int[k+2];
        sampler.Sample(n, buf.AsSpan(1,k));
        var sample = mirror.Sample(n,k);
        Check(buf[0] == 0 && buf[^1] == 0 && buf.AsSpan(1,k).SequenceEqual(sample));
        Check(sample.Length == k && sample.Distinct().Count() == k && sample.All(x => x >= 0 && x < n));
    }
}
Check(sampler.SampleInclusive(1, 10, 10).Order().SequenceEqual(Enumerable.Range(1,10)));
Check(sampler.SampleInclusive(-4, 4, 9).Order().SequenceEqual(Enumerable.Range(-4,9)));
Check(sampler.SampleInclusive(int.MaxValue, int.MaxValue, 1)[0] == int.MaxValue);
foreach (Action bad in new Action[] { () => sampler.Sample(3,4), () => sampler.Sample(1,-1),
    () => sampler.Sample(2,new int[3]), () => sampler.SampleInclusive(5,2,0) })
{
    try { bad(); throw new Exception("invalid sample accepted"); }
    catch (ArgumentOutOfRangeException) {}
}
foreach (var (n,k) in new[] { (4,3), (10,9), (5,5) })
{
    int[,] freq = new int[k,n];
    var buf = new int[k];
    for (int t = 0; t < 100000; ++t)
    {
        sampler.Sample(n, buf);
        for (int i = 0; i < k; ++i) freq[i,buf[i]]++;
    }
    foreach (int f in freq) Check(Math.Abs(f - 100000/n) < 650);
}
for (int trial = 0; trial < 250; ++trial)
{
    int n = 1 + rnd.Next(12);
    int[] seed = Enumerable.Range(0,n).ToArray();
    rnd.Shuffle(seed);
    int start = trial % 2 == 0 ? seed[0] : -1;
    int end = trial % 4 >= 2 ? seed[^1] : -1;
    var rules = new List<(int a,int b)>();
    for (int i = 0; i < n; ++i)
        for (int j = i+1; j < n; ++j)
            if (rnd.Next(5) == 0) rules.Add((seed[i], seed[j]));
    var order = new RouteOrder(n,start,end,rules.ToArray());
    bool Valid(int[] route) => (start < 0 || route[0] == start) && (end < 0 || route[^1] == end)
        && rules.All(p => Array.IndexOf(route,p.a) < Array.IndexOf(route,p.b));
    Check(Valid(order.Route) && order.Route.Order().SequenceEqual(Enumerable.Range(0,n)));
    order.SetRoute(seed);
    double D(int i, int j) => (i-j)*(i-j);
    double Cost(int[] a, bool closed) => Enumerable.Range(0,closed?n:n-1).Sum(i => D(a[i],a[(i+1)%n]));
    for (int step = 0; step < 5; ++step)
    {
        var legal = new List<(int l,int r)>();
        for (int l = 0; l < n; ++l)
            for (int r = l+1; r < n; ++r)
            {
                var next = (int[])order.Route.Clone();
                Array.Reverse(next,l,r-l+1);
                Check(order.CanReverse(l,r) == Valid(next));
                if (Valid(next)) legal.Add((l,r));
                foreach (bool closed in new[] { true, false })
                    Check(TwoOpt.Gain(order.Route,l,r,D,closed) == Cost(order.Route,closed)-Cost(next,closed));
            }
        if (legal.Count == 0) break;
        var move = legal[rnd.Next(legal.Count)];
        order.Reverse(move.l,move.r);
        Check(Valid(order.Route));
    }
}
var constraint = new RouteOrder(4, start:0, before:[(2,1)]);
foreach (Action bad in new Action[] {
    () => new RouteOrder(3, before:[(1,2),(2,1)]),
    () => new RouteOrder(3, start:0, before:[(1,0)]),
    () => new RouteOrder(3, end:2, before:[(2,0)]),
    () => constraint.SetRoute([0,1,2,3]), () => constraint.SetRoute([0,2,2,1]),
    () => constraint.Reverse(1,3) })
{
    try { bad(); throw new Exception("invalid route accepted"); }
    catch (ArgumentException) {}
}
Console.WriteLine("All checks passed");
