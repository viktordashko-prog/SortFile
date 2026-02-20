namespace Sorter;

public sealed class SorterConfig
{
    public string InputPath { get; init; } = "";
    public string OutputPath { get; init; } = "";
    public string TempDirectory { get; init; } = Path.GetTempPath();
    public int MaxLinesPerChunk { get; init; } = 20_000_000;
    public int MaxMergeFiles { get; init; } = 256;
    public int IoBufferSize { get; init; } = 1024 * 1024; 
    public int SortParallelism { get; init; } = Environment.ProcessorCount;
}
