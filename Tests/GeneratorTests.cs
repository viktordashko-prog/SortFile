using System.Text.RegularExpressions;
using Xunit;

namespace Tests;

public partial class GeneratorTests
{
    [GeneratedRegex(@"^\d+\. .+$")]
    private static partial Regex LineFormatRegex();

    [Fact]
    public void GeneratedLines_MatchExpectedFormat()
    {
        var random = new Random(42);
        var lines = new List<string>();

        for (int i = 0; i < 100; i++)
        {
            int number = random.Next(1, 100_000);
            var prefix = TestFileGenerator.StringPool.Prefixes[random.Next(TestFileGenerator.StringPool.Prefixes.Length)];
            var baseName = TestFileGenerator.StringPool.BaseNames[random.Next(TestFileGenerator.StringPool.BaseNames.Length)];
            var suffix = TestFileGenerator.StringPool.Suffixes[random.Next(TestFileGenerator.StringPool.Suffixes.Length)];

            lines.Add($"{number}. {prefix} {baseName} {suffix}");
        }

        var regex = LineFormatRegex();
        foreach (var line in lines)
        {
            Assert.Matches(regex, line);
        }
    }

    [Fact]
    public void GeneratedLines_AreParsableByLineRecord()
    {
        var random = new Random(42);

        for (int i = 0; i < 100; i++)
        {
            int number = random.Next(1, 100_000);
            var prefix = TestFileGenerator.StringPool.Prefixes[random.Next(TestFileGenerator.StringPool.Prefixes.Length)];
            var baseName = TestFileGenerator.StringPool.BaseNames[random.Next(TestFileGenerator.StringPool.BaseNames.Length)];
            var suffix = TestFileGenerator.StringPool.Suffixes[random.Next(TestFileGenerator.StringPool.Suffixes.Length)];

            string line = $"{number}. {prefix} {baseName} {suffix}";
            var record = Sorter.LineRecord.Parse(line);

            Assert.Equal(number, record.Number);
            Assert.Equal($"{prefix} {baseName} {suffix}", record.Text);
        }
    }

    [Fact]
    public void StringPool_ArraysAreNotEmpty()
    {
        Assert.NotEmpty(TestFileGenerator.StringPool.Prefixes);
        Assert.NotEmpty(TestFileGenerator.StringPool.BaseNames);
        Assert.NotEmpty(TestFileGenerator.StringPool.Suffixes);
    }
}
