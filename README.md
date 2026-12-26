# AHC 用 C# コピペライブラリ

**[キーワードで検索・出典付きでまとめてコピー](https://chokudai.github.io/ai-competitive-programming-library/)**

C# / .NET 9。各 [snippets](snippets) のファイルを **先頭の出典 URL ごと Program.cs の末尾**（Myon クラスの外側）に貼る。追加の using、外部パッケージ、他のスニペットへの依存はない。

最初から 1 ファイルで試すなら **[焼きなましの完成例](examples/Anneal.cs)** または **[ビームサーチの完成例](examples/Beam.cs)** を丸ごとコピーして、先頭の Myon の中で次の目印を探す。必要なクラスはすでに下に入っている。

| 目印 | ビームサーチ | 焼きなまし |
|---|---|---|
| 【編集】 | ①状態と操作 ②入力 ③候補と評価 ④適用 ⑤出力 | ①入力と初期解 ②近傍と差分 ③更新と保存 ④出力 |
| 【Tree 用】【Copy 用】 | Tree なら Undo、Copy なら Copy を実装。使わない方も宣言は残す | — |
| 【調整】 | ビーム幅・方式・重複排除 | 時間・温度・乱数種 |
| 【固定】 | Main と BeamSearch | Main と末尾の補助クラス |

[ビームの編集箇所へ](https://chokudai.github.io/ai-competitive-programming-library/#Beam) ／ [焼きなましの編集箇所へ](https://chokudai.github.io/ai-competitive-programming-library/#Anneal)。各見出しのボタンで該当コードに移動できる。エディタでは #region ごとに折りたためる。

AI を使って作成したコード。コンテスト開始前に公開された版を使い、該当部分の URL コメントを残すこと。利用時は各大会の規定と [短期 AHC 生成 AI 利用ルール](https://info.atcoder.jp/entry/short-ahc-llm-rules-ja) を確認する。

## 焼きなまし · [Annealing.cs](snippets/Annealing.cs)

既存の開始済み Stopwatch sw、制限ミリ秒 LIMIT を使う例。最大化では **新評価 − 旧評価**、最小化では **旧コスト − 新コスト** を渡す。

```cs
var sa = new Annealing(100, 0.2, seed: 42);
for (int iter = 0; ; ++iter)
{
    if ((iter & 255) == 0)
    {
        double t = sw.Elapsed.TotalMilliseconds / LIMIT;
        if (t >= 1) break;
        sa.Update(t);
    }
    // 問題ごとの近傍を生成し、変更前に差分を計算する例
    var move = MakeMove();
    double gain = CalcGain(move);
    if (!sa.Accept(gain)) continue;
    Apply(move);
    score += gain;
    if (score > bestScore) { bestScore = score; SaveBest(); }
}
```

- 改善・同点は即受理。悪化幅 d のときは d < 温度 × (−log U) を判定する。−log U は静的な 65,536 要素の表（512 KiB）に一度だけ作る。Accept 内に Exp、Log、除算はない。確率は離散近似で、d が温度の約 11.78 倍を超える場合は受理しない。
- Update は幾何冷却。Exp は温度更新時だけ。重い近傍なら更新間隔を狭める。典型的な悪化幅 d を確率 p で通したいときの温度は −d / log(p)。
- 先に状態を変更して評価する場合は、棄却時に必ず戻す。最良解は別に保存する。[2-opt 例](examples/Anneal.cs) は距離 4 本で差分を計算する。

## 制約付きの巡回セールスマン問題

[1 ファイル版](https://chokudai.github.io/ai-competitive-programming-library/#Anneal) の【調整】だけで以下を指定できる。都市番号は 0 始まり。各都市を一度ずつ訪れ、出力の末尾には始点を重複させない。

```cs
const bool Closed = false; // 全都市を訪れれば終了。true なら最後から始点までの距離も加算
const int Start = 0, End = -1; // 始点 0、終点自由。固定したい側に都市番号を指定
static readonly (int, int)[] Before = [(2, 1), (1, 3)]; // 2 → 1 → 3。間に別の都市が入ってもよい
```

- 閉路で End を指定した場合は帰還直前の都市を固定する。順序制約の基準は出力の先頭。戻り先を始点にしたいときは Closed = true とし、End は自由にしてよい。
- RouteOrder はトポロジカルソートで初期解を作る。循環や端点との矛盾があると例外。自作の初期解なら `order.SetRoute(initialRoute)` で組み込み制約を検査してから使える。
- `order.CanReverse(l, r)` は O(1)。固定端点を動かす反転や、先行関係にある 2 都市が両方とも区間内に入る反転を除く。受理時は `order.Reverse(l, r)` を呼ぶ。順序制約があるときだけ O(N + 制約数) で判定表を再構築する。
- 独自の反転条件は【任意】の `ExtraAllowed(l, r)` に書く。初期解もその条件を満たすように用意する。反転後の位置 i の都市は区間内なら `route[l + r - i]`、区間外なら `route[i]`。
- 距離は対称とする。方向でコストが違う場合や時刻・積載量で費用が変わる場合は、差分評価も変更する。DoubleBridge は制約を検査しない。

## ビームサーチ · [BeamSearch.cs](snippets/BeamSearch.cs)

[グリッド探索例](examples/Beam.cs) の Mode 定数を変えるだけで切り替え可能。幅 1 なら貪欲法。

```cs
var result = BeamSearch.Run<State, Move>(
    initial, depth: 100, width: 500, mode: BeamSearch.Mode.Tree,
    expand: Expand, apply: Apply, clone: s => s.Copy(), undo: Undo,
    deduplicate: true, stop: () => sw.ElapsedMilliseconds >= LIMIT,
    initialScore: initial.Score);
foreach (var m in result.Moves) Apply(initial, m);
```

| モード | 必須の処理 | 向いている状況 |
|---|---|---|
| Mode.Copy | clone で独立した State を返す | 状態が小さい、巻き戻しが複雑。選ばれた候補だけ複製する |
| Mode.Tree | undo で直前の apply を完全に戻す | 大きな盤面の一部だけが変わる。1 個の State で木を深さ優先に巡回する |

- State は class。Move は小さい readonly record struct が便利。Copy の場合、変更する配列の共有に注意。Tree の場合、評価値やハッシュも含めて戻す。共通の一本道は適用を維持し、不要な枝は刈る。正常終了時には初期状態が戻る。
- Expand(State s, Action<Move, double, ulong> emit) の中で各合法手について emit(手, 遷移後の評価値, 遷移後のハッシュ) を呼ぶ。評価値は大きいほど良い。最小化なら符号を反転する。差分だけを渡さない。Expand 終了時には s を元に戻す。
- deduplicate の既定は false。このときハッシュは 0 でよい。true なら同じ層の同じハッシュから最高評価の 1 件を残す。将来の遷移に影響する情報をすべてハッシュに含める。衝突は区別できない。
- 候補は幅 W のヒープで選別し、候補あたり最悪 O(log W)。操作履歴は最大 O(深さ × W)。木上版は分岐が根元に多く残ると往復が増える。
- stop は各層の開始前に確認する。最後の 1 層と出力の時間を確保する。時間切れ・候補なしなら最後に完成した層の最高評価と手順を返す。**Moves.Length が目標深さに届いたか確認すること。** 途中で終了できる問題では終了解を別途保存する。

## 補助クラス

| ファイル | 用途 |
|---|---|
| [AhcRandom.cs](snippets/AhcRandom.cs) | 固定 seed。Next(n) は 0 以上 n 未満、Pair(n) は異なる 2 添字。Sample で重複なしの k 個、Shuffle、NextULong、NextDouble |
| [SearchTimer.cs](snippets/SearchTimer.cs) | new SearchTimer(1800) で開始。Progress は 0～1、Remaining はミリ秒。stop: timer.Expired |
| [IntSet.cs](snippets/IntSet.cs) | 整数集合の追加・削除・添字アクセス・全消去が O(1)。候補集合からランダム抽出 |
| [Zobrist.cs](snippets/Zobrist.cs) | 盤面のハッシュ。h = z.Change(h, i, oldValue, newValue) で差分更新 |
| [GridBfs.cs](snippets/GridBfs.cs) | 4 近傍の事前計算、多始点 BFS、経路復元。grid.Run([start]) の後に grid.Path(goal) |
| [RollbackUnionFind.cs](snippets/RollbackUnionFind.cs) | 連結判定とサイズ管理。Snapshot から追加した辺を Rollback で取り消す |
| [MultiStart.cs](snippets/MultiStart.cs) | 多点スタート。残り時間を再配分し、最大評価の試行を採用 |
| [WeightedPicker.cs](snippets/WeightedPicker.cs) | 複数の近傍を任意の比率で選択 |
| [TwoOpt.cs](snippets/TwoOpt.cs) | 対称距離の開路・閉路の 2-opt 差分評価と制約なしの double bridge キック |
| [RouteOrder.cs](snippets/RouteOrder.cs) | 端点と先行関係を守る初期解構築・反転判定 |
| [UndoArray.cs](snippets/UndoArray.cs) | 配列への変更だけを記録してまとめて取り消す |
| [VisitStamp.cs](snippets/VisitStamp.cs) | 世代番号で visited の初期化を省略 |
| [Hungarian.cs](snippets/Hungarian.cs) | 最小費用の一対一割当。長方形にも対応 |

## 異なる整数を k 個引く

```cs
var rnd = new AhcRandom(42);
int[] indices = rnd.Sample(n, k);              // 0 ～ n-1
int[] ids = rnd.SampleInclusive(1, n, k);      // 1 ～ n
int[] values = rnd.SampleInclusive(0, n, k);   // 0 ～ n
int[] buffer = new int[k];                    // ループの外で確保
rnd.Sample(n, buffer);                        // 0 ～ n-1 から buffer.Length 個
```

順序もランダム。k は 0 以上、候補数以下。SampleInclusive の候補数は 1 ～ int.MaxValue。小さい k（8 以下）と全件抽出は作業領域不要。それ以外は辞書を使い回し、期待 O(k) 時間。昇順が必要なら抽出後に Array.Sort(indices)。

## 探索の工夫と参考記事

- [AHC020 2位解説](https://atcoder.jp/contests/ahc020/editorial/6584) のように何度か初期解を作り直す場合は、`MultiStart.Run<State>(4, 1800, (i, progress) => Solve(i, progress))`。試行ごとに seed を変え、Solve 内で progress() が 1 に達したら終了する。解は試行間で共有しない。
- [焼きなましの足切り](https://qiita.com/thun-c/items/ecd438fde4d237b1f7bc) を使う場合は、評価前に `double limit = sa.DrawLossLimit();` を 1 回だけ実行。悪化幅の下界が limit 以上なら棄却できる。最終判定も `loss < limit` を使い、Accept で引き直さない。後から改善する可能性のある途中値をそのまま下界にしない。

## 検索ページの更新

`site/catalog.txt` に検索語と使い方を記入し、`python3 site/build.py` で `docs/index.html` を再生成する。各クラスの先頭にはその内容と一致する公開タグの URL を記載。変更のないクラスは旧版の URL を維持する。

## 検証

.NET 9 SDK で `dotnet run -c Release --project tests`。単一ファイル例の埋め込み内容の一致、ビルドと実行も含める場合は `bash tests/check.sh`。
