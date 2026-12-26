// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.3.0/examples/Beam.cs
// 【編集】①～⑤ を自分の問題に置き換える。Tree は Undo、Copy は Copy を使う。
// 【調整】探索幅・方式・重複排除。 【固定】Main と末尾の BeamSearch はそのまま。
// 例題: H W K と H×W 個の得点。左上から再訪なしで K 歩。最大64マス。
public class Myon
{
    #region 【調整】探索設定
    const BeamSearch.Mode Mode = BeamSearch.Mode.Tree; // または BeamSearch.Mode.Copy
    const int Width = 500;
    const bool Deduplicate = true; // ハッシュを使わない場合は false
    #endregion

    #region 【編集】① 状態と操作
    sealed class State
    {
        public int Pos, Score;
        public ulong Used;
    }
    // Undo に必要な変更前の情報も持たせる。
    readonly record struct Move(int From, int To);
    #endregion

    #region 【編集】② 入力・初期状態・探索の深さ
    static int w;
    static int[] value = null!;
    static ulong[] keys = null!;

    static (State Start, int Depth, double InitialScore) Init()
    {
        var input = System.Console.In.ReadToEnd().Split((char[]?)null, System.StringSplitOptions.RemoveEmptyEntries);
        int at = 0;
        int Read() => int.Parse(input[at++]);
        int h = Read();
        w = Read();
        int k = Read();
        value = new int[h * w];
        for (int i = 0; i < value.Length; ++i) value[i] = Read();
        keys = new ulong[value.Length];
        var rng = new System.Random(1);
        for (int i = 0; i < keys.Length; ++i) keys[i] = (ulong)rng.NextInt64();
        var start = new State { Used = 1, Score = value[0] };
        return (start, k, start.Score);
    }
    #endregion

    #region 【編集】③ 候補生成・評価
    // 合法手ごとに emit(操作, 遷移後の評価値, ハッシュ)。s は変更しない。
    // 大きいほど良い。最小化なら -cost。Deduplicate が false ならハッシュは 0 でよい。
    static void Expand(State s, System.Action<Move, double, ulong> emit)
    {
        int v = s.Pos;
        System.Span<int> dest = stackalloc int[] { v - w, v + w, v - 1, v + 1 };
        for (int d = 0; d < 4; ++d)
        {
            int u = dest[d];
            if (u < 0 || u >= value.Length) continue;
            if (d == 2 && v % w == 0 || d == 3 && v % w == w - 1) continue;
            if ((s.Used & (1UL << u)) != 0) continue;
            ulong used = s.Used | (1UL << u);
            emit(new Move(v, u), s.Score + value[u], used ^ keys[u]);
        }
    }
    #endregion

    #region 【編集】④ 操作の適用
    static void Apply(State s, Move m)
    {
        s.Pos = m.To;
        s.Score += value[m.To];
        s.Used |= 1UL << m.To;
    }
    #endregion

    #region 【Tree 用】Undo ｜ Apply の全変更を戻す
    static void Undo(State s, Move m)
    {
        s.Pos = m.From;
        s.Score -= value[m.To];
        s.Used ^= 1UL << m.To;
    }
    #endregion

    #region 【Copy 用】Copy ｜ 変更する配列も複製する
    static State Copy(State s) => new State { Pos = s.Pos, Score = s.Score, Used = s.Used };
    #endregion

    #region 【編集】⑤ 出力
    static void Output(Move[] moves, double score)
    {
        System.Console.Error.WriteLine($"steps={moves.Length} score={score}");
        System.Console.WriteLine(string.Join(" ", System.Array.ConvertAll(moves, m => m.To)));
    }
    #endregion

    #region 【固定】探索の呼び出し
    // 片方しか使わない場合も未使用メソッドの宣言は残す。中身は throw new System.NotImplementedException(); でよい。
    public static void Main()
    {
        var (start, depth, score) = Init();
        var result = BeamSearch.Run<State, Move>(start, depth, Width, Mode, Expand, Apply,
            clone: Copy, undo: Undo, deduplicate: Deduplicate, initialScore: score);
        Output(result.Moves, result.Score);
    }
    #endregion
}
// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.3.0/snippets/BeamSearch.cs
#region 【固定】BeamSearch 本体 ｜ Myon の外にそのまま貼る
// 【呼び出し側】State・Move・候補生成・評価・状態更新を書く。Tree は Undo、Copy は複製が必要。
// 例: var result = BeamSearch.Run<State, Move>(start, depth, width, BeamSearch.Mode.Tree, Expand, Apply, undo: Undo);
// 編集用テンプレート: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.3.0/examples/Beam.cs
// 固定深さ・最大化。expand(state, emit) 内で emit(操作, 遷移後の評価値, 遷移後のハッシュ)。
// Copy は clone、Tree は undo が必要。Tree は初期状態を一時変更し、正常終了時に戻す。
public static class BeamSearch
{
    public enum Mode { Copy, Tree }

    sealed class Node<S, M> where S : class
    {
        public S? State;
        public Node<S, M>? Parent, First, Prev, Next;
        public M Move = default!;
        public double Score;

        public void RemoveDeadBranch(Node<S, M> root)
        {
            var n = this;
            while (n != root && n.First == null)
            {
                var p = n.Parent!;
                if (n.Prev == null) p.First = n.Next;
                else n.Prev.Next = n.Next;
                if (n.Next != null) n.Next.Prev = n.Prev;
                n = p;
            }
        }
    }

    readonly record struct Candidate<S, M>(Node<S, M> Parent, M Move, double Score, ulong Key, long Order)
        where S : class;

    // 最悪の候補を根に置く。重複排除の辞書も幅以内に収める。
    sealed class Top<S, M> where S : class
    {
        readonly Candidate<S, M>[] heap;
        readonly System.Collections.Generic.Dictionary<ulong, int>? pos;
        public int Count { get; private set; }
        public Top(int width, bool unique)
        {
            heap = new Candidate<S, M>[width];
            if (unique) pos = new(width);
        }
        public Candidate<S, M> this[int i] => heap[i];
        public void Clear()
        {
            System.Array.Clear(heap, 0, Count);
            Count = 0;
            pos?.Clear();
        }
        static bool Worse(Candidate<S, M> a, Candidate<S, M> b)
            => a.Score < b.Score || (a.Score == b.Score && a.Order > b.Order);
        void Set(int i, Candidate<S, M> c)
        {
            heap[i] = c;
            if (pos != null) pos[c.Key] = i;
        }
        public void Add(Candidate<S, M> c)
        {
            if (Count == heap.Length && !Worse(heap[0], c)) return;
            int i;
            if (pos != null && pos.TryGetValue(c.Key, out i))
            {
                if (!Worse(heap[i], c)) return;
            }
            else if (Count < heap.Length)
            {
                i = Count++;
                while (i > 0 && Worse(c, heap[(i - 1) / 2]))
                {
                    Set(i, heap[(i - 1) / 2]);
                    i = (i - 1) / 2;
                }
                Set(i, c);
                return;
            }
            else
            {
                pos?.Remove(heap[0].Key);
                i = 0;
            }
            while (2 * i + 1 < Count)
            {
                int j = 2 * i + 1;
                if (j + 1 < Count && Worse(heap[j + 1], heap[j])) ++j;
                if (!Worse(heap[j], c)) break;
                Set(i, heap[j]);
                i = j;
            }
            Set(i, c);
        }
    }

    public static (M[] Moves, double Score) Run<S, M>(
        S initial, int depth, int width, Mode mode,
        System.Action<S, System.Action<M, double, ulong>> expand,
        System.Action<S, M> apply, System.Func<S, S>? clone = null,
        System.Action<S, M>? undo = null, bool deduplicate = false,
        System.Func<bool>? stop = null, double initialScore = 0) where S : class
    {
        if (depth < 0 || width < 1) throw new System.ArgumentOutOfRangeException();
        bool tree = mode == Mode.Tree;
        if (tree ? undo == null : clone == null)
            throw new System.ArgumentException(tree ? "Tree requires undo" : "Copy requires clone");

        var root = new Node<S, M> { State = initial, Score = initialScore };
        var leaves = new System.Collections.Generic.List<Node<S, M>>(width) { root };
        var next = new System.Collections.Generic.List<Node<S, M>>(width);
        var top = new Top<S, M>(width, deduplicate);
        var current = root;
        long order = 0;
        void Emit(M move, double score, ulong key)
        {
            if (!double.IsNaN(score)) top.Add(new(current, move, score, key, order++));
        }
        System.Action<M, double, ulong> emit = Emit;

        // 子の挿入順と次の DFS 順を揃え、両モードで同点時の挙動も合わせる。
        int done = 0;
        while (done < depth && !(stop?.Invoke() ?? false))
        {
            top.Clear();
            if (!tree)
            {
                foreach (var leaf in leaves)
                {
                    current = leaf;
                    expand(leaf.State!, emit);
                }
            }
            else
            {
                // 共有する一本道は次の層でも適用したままにする。
                while (root.First != null && root.First.Next == null)
                {
                    root = root.First;
                    apply(initial, root.Move);
                }
                current = root;
                while (true)
                {
                    while (current.First != null)
                    {
                        current = current.First;
                        apply(initial, current.Move);
                    }
                    expand(initial, emit);
                    while (current != root && current.Next == null)
                    {
                        undo!(initial, current.Move);
                        current = current.Parent!;
                    }
                    if (current == root) break;
                    undo!(initial, current.Move);
                    current = current.Next!;
                    apply(initial, current.Move);
                }
            }
            if (top.Count == 0) break;
            next.Clear();
            for (int i = top.Count - 1; i >= 0; --i)
            {
                var c = top[i];
                var p = c.Parent;
                var child = new Node<S, M> { Parent = p, Move = c.Move, Score = c.Score };
                child.Next = p.First;
                if (p.First != null) p.First.Prev = child;
                p.First = child;
                if (!tree)
                {
                    child.State = clone!(p.State!);
                    apply(child.State, child.Move);
                }
            }
            foreach (var leaf in leaves)
            {
                for (var child = leaf.First; child != null;)
                {
                    next.Add(child);
                    var sibling = child.Next;
                    if (!tree) child.Prev = child.Next = null;
                    child = sibling;
                }
                if (tree) leaf.RemoveDeadBranch(root);
                else
                {
                    leaf.First = null;
                    leaf.State = null;
                }
            }
            (leaves, next) = (next, leaves);
            ++done;
        }
        if (tree)
            while (root.Parent != null)
            {
                undo!(initial, root.Move);
                root = root.Parent;
            }
        var best = leaves[0];
        foreach (var leaf in leaves)
            if (leaf.Score > best.Score) best = leaf;
        var moves = new M[done];
        double score = best.Score;
        for (int i = done - 1; i >= 0; --i)
        {
            moves[i] = best.Move;
            best = best.Parent!;
        }
        return (moves, score);
    }
}
#endregion
