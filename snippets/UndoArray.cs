// Source: https://github.com/chokudai/ai-competitive-programming-library/blob/v1.1.0/snippets/UndoArray.cs
// 差分だけを記録。int mark = a.Mark; ... a.Undo(mark); で巻き戻す。
// 要素自体の内部変更は追跡しない。数値や不変値向け。
public sealed class UndoArray<T>
{
    readonly T[] data;
    readonly System.Collections.Generic.Stack<(int Index, T Value)> changes = new();
    public UndoArray(int n) => data = new T[n];
    public UndoArray(T[] initial) => data = (T[])initial.Clone();
    public int Mark => changes.Count;
    public T this[int i]
    {
        get => data[i];
        set { changes.Push((i, data[i])); data[i] = value; }
    }
    public void Undo(int mark)
    {
        if ((uint)mark > (uint)Mark) throw new System.ArgumentOutOfRangeException(nameof(mark));
        while (Mark > mark)
        {
            var (i, value) = changes.Pop();
            data[i] = value;
        }
    }
    // 現在の状態を新しい基準にする。過去の mark は無効。
    public void Commit() => changes.Clear();
}
