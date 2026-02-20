using Sorter;
using Xunit;

namespace Tests;

public class LineRecordTests
{
    [Fact]
    public void Parse_ValidLine_ReturnsCorrectRecord()
    {
        var record = LineRecord.Parse("415. Apple Something");

        Assert.Equal(415, record.Number);
        Assert.Equal("Apple Something", record.Text);
    }

    [Fact]
    public void Parse_SingleDigitNumber_Works()
    {
        var record = LineRecord.Parse("1. Hello");

        Assert.Equal(1, record.Number);
        Assert.Equal("Hello", record.Text);
    }

    [Fact]
    public void Parse_LargeNumber_Works()
    {
        var record = LineRecord.Parse("99999. Some Text Here");

        Assert.Equal(99999, record.Number);
        Assert.Equal("Some Text Here", record.Text);
    }

    [Fact]
    public void Parse_TextWithDots_OnlyFirstDotSpaceIsSeparator()
    {
        var record = LineRecord.Parse("10. Dr. Smith St.");

        Assert.Equal(10, record.Number);
        Assert.Equal("Dr. Smith St.", record.Text);
    }

    [Fact]
    public void Parse_InvalidFormat_NoDotSpace_Throws()
    {
        Assert.Throws<FormatException>(() => LineRecord.Parse("nodot"));
    }

    [Fact]
    public void Parse_InvalidFormat_DotWithoutSpace_Throws()
    {
        Assert.Throws<FormatException>(() => LineRecord.Parse("123.NoSpace"));
    }

    [Fact]
    public void WriteTo_ProducesCorrectFormat()
    {
        var record = new LineRecord(42, "North Oak Street");
        using var sw = new StringWriter();
        record.WriteTo(sw);

        Assert.Equal("42. North Oak Street\n", sw.ToString());
    }

    [Fact]
    public void Parse_RoundTrip_PreservesData()
    {
        var original = new LineRecord(12345, "Grand Maple Avenue");
        using var sw = new StringWriter();
        original.WriteTo(sw);

        string written = sw.ToString().TrimEnd('\r', '\n');
        var parsed = LineRecord.Parse(written);

        Assert.Equal(original, parsed);
    }
}
