using Sorter;


var inputPath = Path.Combine("C:\\TestSort", "testfile.txt");
Console.WriteLine($"Enter the path to the file you want to sort.\n Default:{inputPath}");

var pathConsole = Console.ReadLine();
if (!string.IsNullOrWhiteSpace(pathConsole))
{
    inputPath = pathConsole;
}



var outputPath = Path.Combine("C:\\TestSort", "sortfile.txt");
Console.WriteLine($"Enter output file.\n Default:{outputPath}");

var outputPathConsole = Console.ReadLine();
if (!string.IsNullOrWhiteSpace(outputPathConsole))
{
    outputPath = outputPathConsole;
}

string? directory = Path.GetDirectoryName(outputPath);

if (!string.IsNullOrEmpty(directory))
{
    Directory.CreateDirectory(directory);
}

int maxLines = 10_000_000;
Console.WriteLine($"Enter the number of rows to sort.\n Default:{maxLines}");

var maxLinesConsole = Console.ReadLine();
if (!string.IsNullOrWhiteSpace(maxLinesConsole))
{

    int.TryParse(maxLinesConsole, out maxLines);
}



if (!File.Exists(inputPath))
{
    Console.Error.WriteLine($"Input file not found: {inputPath}");
    return 1;
}

string tempDir = Path.Combine(directory, $"sorter_{Guid.NewGuid():N}");

try
{
    var config = new SorterConfig
    {
        InputPath = inputPath,
        OutputPath = outputPath,
        TempDirectory = tempDir,
        MaxLinesPerChunk = maxLines
    };

    var sorter = new ExternalMergeSorter(config);
    await sorter.SortAsync();
    return 0;
}
finally
{
    if (Directory.Exists(tempDir))
    {
        try { Directory.Delete(tempDir, recursive: true); }
        catch { /* best effort cleanup */ }
    }
}
