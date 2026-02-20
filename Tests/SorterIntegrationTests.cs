using Sorter;
using Xunit;

namespace Tests;

public class SorterIntegrationTests : IDisposable
{
    private readonly string _tempDir;

    public SorterIntegrationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"sorter_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public async Task SortSmallFile_ProducesCorrectOrder()
    {
        string inputPath = Path.Combine(_tempDir, "input.txt");
        string outputPath = Path.Combine(_tempDir, "output.txt");

        var lines = new[]
        {
            "3. Cherry Street",
            "1. Apple Avenue",
            "2. Apple Boulevard",
            "5. Banana Lane",
            "1. Banana Lane",
        };

        await File.WriteAllLinesAsync(inputPath, lines);

        var config = new SorterConfig
        {
            InputPath = inputPath,
            OutputPath = outputPath,
            TempDirectory = Path.Combine(_tempDir, "chunks"),
            MaxLinesPerChunk = 2  
        };

        var sorter = new ExternalMergeSorter(config);
        await sorter.SortAsync();

        var result = await File.ReadAllLinesAsync(outputPath);

        Assert.Equal(5, result.Length);
        Assert.Equal("1. Apple Avenue", result[0]);
        Assert.Equal("2. Apple Boulevard", result[1]);
        Assert.Equal("1. Banana Lane", result[2]);
        Assert.Equal("5. Banana Lane", result[3]);
        Assert.Equal("3. Cherry Street", result[4]);
    }

    [Fact]
    public async Task SortEmptyFile_ProducesEmptyOutput()
    {
        string inputPath = Path.Combine(_tempDir, "empty.txt");
        string outputPath = Path.Combine(_tempDir, "output.txt");

        await File.WriteAllTextAsync(inputPath, "");

        var config = new SorterConfig
        {
            InputPath = inputPath,
            OutputPath = outputPath,
            TempDirectory = Path.Combine(_tempDir, "chunks"),
            MaxLinesPerChunk = 100
        };

        var sorter = new ExternalMergeSorter(config);
        await sorter.SortAsync();

        var result = await File.ReadAllTextAsync(outputPath);
        Assert.Equal("", result);
    }

    [Fact]
    public async Task SortSingleLine_ProducesCorrectOutput()
    {
        string inputPath = Path.Combine(_tempDir, "single.txt");
        string outputPath = Path.Combine(_tempDir, "output.txt");

        await File.WriteAllLinesAsync(inputPath, ["42. Hello World"]);

        var config = new SorterConfig
        {
            InputPath = inputPath,
            OutputPath = outputPath,
            TempDirectory = Path.Combine(_tempDir, "chunks"),
            MaxLinesPerChunk = 100
        };

        var sorter = new ExternalMergeSorter(config);
        await sorter.SortAsync();

        var result = (await File.ReadAllLinesAsync(outputPath))
            .Where(l => l.Length > 0).ToArray();
        Assert.Single(result);
        Assert.Equal("42. Hello World", result[0]);
    }

    [Fact]
    public async Task SortAllSameText_SortsByNumberAscending()
    {
        string inputPath = Path.Combine(_tempDir, "sametext.txt");
        string outputPath = Path.Combine(_tempDir, "output.txt");

        var lines = new[]
        {
            "5. Same Text",
            "3. Same Text",
            "1. Same Text",
            "4. Same Text",
            "2. Same Text",
        };

        await File.WriteAllLinesAsync(inputPath, lines);

        var config = new SorterConfig
        {
            InputPath = inputPath,
            OutputPath = outputPath,
            TempDirectory = Path.Combine(_tempDir, "chunks"),
            MaxLinesPerChunk = 100
        };

        var sorter = new ExternalMergeSorter(config);
        await sorter.SortAsync();

        var result = (await File.ReadAllLinesAsync(outputPath))
            .Where(l => l.Length > 0).ToArray();

        for (int i = 0; i < result.Length; i++)
        {
            var record = LineRecord.Parse(result[i]);
            Assert.Equal(i + 1, record.Number);
            Assert.Equal("Same Text", record.Text);
        }
    }

    [Fact]
    public async Task SortAllSameNumber_SortsByTextAlphabetically()
    {
        string inputPath = Path.Combine(_tempDir, "samenum.txt");
        string outputPath = Path.Combine(_tempDir, "output.txt");

        var lines = new[]
        {
            "1. Cherry",
            "1. Apple",
            "1. Banana",
            "1. Date",
        };

        await File.WriteAllLinesAsync(inputPath, lines);

        var config = new SorterConfig
        {
            InputPath = inputPath,
            OutputPath = outputPath,
            TempDirectory = Path.Combine(_tempDir, "chunks"),
            MaxLinesPerChunk = 100
        };

        var sorter = new ExternalMergeSorter(config);
        await sorter.SortAsync();

        var result = (await File.ReadAllLinesAsync(outputPath))
            .Where(l => l.Length > 0).ToArray();

        Assert.Equal("1. Apple", result[0]);
        Assert.Equal("1. Banana", result[1]);
        Assert.Equal("1. Cherry", result[2]);
        Assert.Equal("1. Date", result[3]);
    }

    [Fact]
    public async Task SortMediumFile_OutputIsSorted()
    {
        string inputPath = Path.Combine(_tempDir, "medium.txt");
        string outputPath = Path.Combine(_tempDir, "output.txt");

        var random = new Random(42);
        using (var writer = new StreamWriter(inputPath))
        {
            for (int i = 0; i < 10_000; i++)
            {
                int number = random.Next(1, 100_000);
                var prefix = TestFileGenerator.StringPool.Prefixes[random.Next(TestFileGenerator.StringPool.Prefixes.Length)];
                var baseName = TestFileGenerator.StringPool.BaseNames[random.Next(TestFileGenerator.StringPool.BaseNames.Length)];
                var suffix = TestFileGenerator.StringPool.Suffixes[random.Next(TestFileGenerator.StringPool.Suffixes.Length)];
                writer.WriteLine($"{number}. {prefix} {baseName} {suffix}");
            }
        }

        var config = new SorterConfig
        {
            InputPath = inputPath,
            OutputPath = outputPath,
            TempDirectory = Path.Combine(_tempDir, "chunks"),
            MaxLinesPerChunk = 1_000  
        };

        var sorter = new ExternalMergeSorter(config);
        await sorter.SortAsync();

        var comparer = LineComparer.Instance;
        var resultLines = (await File.ReadAllLinesAsync(outputPath))
            .Where(l => l.Length > 0).ToArray();

        Assert.Equal(10_000, resultLines.Length);

        LineRecord prev = LineRecord.Parse(resultLines[0]);
        for (int i = 1; i < resultLines.Length; i++)
        {
            LineRecord current = LineRecord.Parse(resultLines[i]);
            Assert.True(comparer.Compare(prev, current) <= 0,
                $"Sort violation at line {i}: '{prev}' should come before '{current}'");
            prev = current;
        }
    }

    [Fact]
    public async Task SortWithMultipleChunks_MergesCorrectly()
    {
        string inputPath = Path.Combine(_tempDir, "multichunk.txt");
        string outputPath = Path.Combine(_tempDir, "output.txt");

        var lines = new List<string>();
        var random = new Random(123);
        for (int i = 0; i < 100; i++)
        {
            lines.Add($"{random.Next(1, 1000)}. Word{random.Next(1, 50)}");
        }

        await File.WriteAllLinesAsync(inputPath, lines);

        var config = new SorterConfig
        {
            InputPath = inputPath,
            OutputPath = outputPath,
            TempDirectory = Path.Combine(_tempDir, "chunks"),
            MaxLinesPerChunk = 10  
        };

        var sorter = new ExternalMergeSorter(config);
        await sorter.SortAsync();

        var resultLines = (await File.ReadAllLinesAsync(outputPath))
            .Where(l => l.Length > 0).ToArray();

        Assert.Equal(100, resultLines.Length);

        var comparer = LineComparer.Instance;
        LineRecord prev = LineRecord.Parse(resultLines[0]);
        for (int i = 1; i < resultLines.Length; i++)
        {
            LineRecord current = LineRecord.Parse(resultLines[i]);
            Assert.True(comparer.Compare(prev, current) <= 0,
                $"Sort violation at line {i}");
            prev = current;
        }
    }
}
