using Sorter;
using Xunit;

namespace Tests;

public class LineComparerTests
{
    private readonly LineComparer _comparer = LineComparer.Instance;

    [Fact]
    public void Compare_DifferentText_SortsByTextAscending()
    {
        var a = new LineRecord(1, "Apple");
        var b = new LineRecord(1, "Banana");

        Assert.True(_comparer.Compare(a, b) < 0);
        Assert.True(_comparer.Compare(b, a) > 0);
    }

    [Fact]
    public void Compare_SameText_SortsByNumberAscending()
    {
        var a = new LineRecord(1, "Apple");
        var b = new LineRecord(5, "Apple");

        Assert.True(_comparer.Compare(a, b) < 0);
        Assert.True(_comparer.Compare(b, a) > 0);
    }

    [Fact]
    public void Compare_Equal_ReturnsZero()
    {
        var a = new LineRecord(42, "Same");
        var b = new LineRecord(42, "Same");

        Assert.Equal(0, _comparer.Compare(a, b));
    }

    [Fact]
    public void Compare_OrdinalComparison_UppercaseBeforeLowercase()
    {
        // Ordinal: 'A' (65) < 'a' (97)
        var upper = new LineRecord(1, "Apple");
        var lower = new LineRecord(1, "apple");

        Assert.True(_comparer.Compare(upper, lower) < 0);
    }

    [Fact]
    public void Compare_SortsList_Correctly()
    {
        var lines = new[]
        {
            new LineRecord(3, "Cherry"),
            new LineRecord(1, "Apple"),
            new LineRecord(2, "Apple"),
            new LineRecord(1, "Banana"),
        };

        Array.Sort(lines, _comparer);

        Assert.Equal("Apple", lines[0].Text);
        Assert.Equal(1, lines[0].Number);
        Assert.Equal("Apple", lines[1].Text);
        Assert.Equal(2, lines[1].Number);
        Assert.Equal("Banana", lines[2].Text);
        Assert.Equal("Cherry", lines[3].Text);
    }
}
