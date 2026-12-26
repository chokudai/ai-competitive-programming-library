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
Console.WriteLine("All checks passed");
