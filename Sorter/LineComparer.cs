namespace Sorter;

public sealed class LineComparer : IComparer<LineRecord>
{
    public static readonly LineComparer Instance = new();

    public int Compare(LineRecord x, LineRecord y)
    {
        int textCmp = string.Compare(x.Text, y.Text, StringComparison.Ordinal);
        
        if (textCmp != 0)
            return textCmp;

        return x.Number.CompareTo(y.Number);
    }

}
