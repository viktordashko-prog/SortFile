using System.Diagnostics;
using System.Threading.Channels;

namespace Sorter;

public sealed class ExternalMergeSorter
{
    private readonly SorterConfig _config;

    public ExternalMergeSorter(SorterConfig config)
    {
        _config = config;
    }

    public async Task SortAsync()
    {
        var totalSw = Stopwatch.StartNew();

        Directory.CreateDirectory(_config.TempDirectory);

        var inputSize = new FileInfo(_config.InputPath).Length;
        Console.WriteLine($"Input:  {_config.InputPath} ({inputSize / (1024.0 * 1024.0 * 1024.0):F2} GB)");
        Console.WriteLine($"Output: {_config.OutputPath}");
        Console.WriteLine($"Temp:   {_config.TempDirectory}");
        Console.WriteLine($"Chunk size: {_config.MaxLinesPerChunk:N0} lines");
        Console.WriteLine($"Sort parallelism: {_config.SortParallelism}");
        Console.WriteLine("");

        // Phase 1: Sort
        var splitSw = Stopwatch.StartNew();
        var (chunkFiles, totalLinesRead) = await SplitAndSortAsync();
        splitSw.Stop();

        Console.WriteLine("");
        Console.WriteLine($"Phase 1 complete: {chunkFiles.Count} chunks, {totalLinesRead:N0} lines in {splitSw.Elapsed:hh\\:mm\\:ss\\.fff}");
        Console.WriteLine($"Memory after split: {GC.GetTotalMemory(false) / (1024 * 1024)} MB");
        Console.WriteLine("");

        // Phase 2: Merge
        var mergeSw = Stopwatch.StartNew();
        long totalLinesWritten = MergeChunks(chunkFiles);
        mergeSw.Stop();

        totalSw.Stop();

        var outputSize = new FileInfo(_config.OutputPath).Length;
        Console.WriteLine("");
        Console.WriteLine($"Phase 2 complete: {totalLinesWritten:N0} lines merged in {mergeSw.Elapsed:hh\\:mm\\:ss\\.fff}");
        Console.WriteLine($"Lines read: {totalLinesRead:N0} | Lines written: {totalLinesWritten:N0} | Match: {totalLinesRead == totalLinesWritten}");
        Console.WriteLine($"Input size:  {inputSize:N0} bytes");
        Console.WriteLine($"Output size: {outputSize:N0} bytes");
        Console.WriteLine($"Total time: {totalSw.Elapsed:hh\\:mm\\:ss\\.fff}");

        double throughputMbS = (inputSize / (1024.0 * 1024.0)) / totalSw.Elapsed.TotalSeconds;
        Console.WriteLine($"Throughput: {throughputMbS:F0} MB/s");
    }

    private async Task<(List<string> Files, long TotalLines)> SplitAndSortAsync()
    {
        var chunkFiles = new List<string>();
        long totalLinesRead = 0;

        var sortChannel = Channel.CreateBounded<(LineRecord[] Lines, int Count, int Index)>(
            new BoundedChannelOptions(_config.SortParallelism)
            {
                SingleReader = false,
                SingleWriter = true,
                FullMode = BoundedChannelFullMode.Wait
            });

        var resultChannel = Channel.CreateUnbounded<string>(
            new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });

        var sortWorkers = new Task[_config.SortParallelism];
        for (int w = 0; w < _config.SortParallelism; w++)
        {
            sortWorkers[w] = Task.Run(() => SortWorkerAsync(sortChannel.Reader, resultChannel.Writer));
        }

        var collectorTask = Task.Run(async () =>
        {
            await foreach (var path in resultChannel.Reader.ReadAllAsync())
            {
                chunkFiles.Add(path);
            }
        });

        using (var chunkReader = new ChunkReader(_config.InputPath, _config.IoBufferSize, _config.MaxLinesPerChunk))
        {
            int chunkIndex = 0;
            while (true)
            {
                var chunk = chunkReader.ReadChunk();
                if (chunk is null)
                    break;

                totalLinesRead += chunk.Value.Count;
                Console.WriteLine($"  Read chunk {chunkIndex}: {chunk.Value.Count:N0} lines (total: {totalLinesRead:N0})");
                await sortChannel.Writer.WriteAsync((chunk.Value.Lines, chunk.Value.Count, chunkIndex));
                chunkIndex++;
            }
        }

        sortChannel.Writer.Complete();
        await Task.WhenAll(sortWorkers);
        resultChannel.Writer.Complete();
        await collectorTask;

        chunkFiles.Sort(StringComparer.Ordinal);
        return (chunkFiles, totalLinesRead);
    }

    private async Task SortWorkerAsync(
        ChannelReader<(LineRecord[] Lines, int Count, int Index)> reader,
        ChannelWriter<string> resultWriter)
    {
        await foreach (var (lines, count, index) in reader.ReadAllAsync())
        {
            Console.WriteLine($"  Sorting chunk {index}: {count:N0} lines...");
            var sw = Stopwatch.StartNew();

            string tempPath = ChunkSorter.SortAndWrite(lines, count, _config.TempDirectory, index, _config.IoBufferSize);

            sw.Stop();
            Console.WriteLine($"  Chunk {index} sorted and written in {sw.Elapsed.TotalSeconds:F1}s");

            await resultWriter.WriteAsync(tempPath);
        }
    }

    private long MergeChunks(List<string> chunkFiles)
    {
        if (chunkFiles.Count == 0)
        {
            File.Create(_config.OutputPath).Dispose();
            return 0;
        }

        if (chunkFiles.Count == 1)
        {
            File.Move(chunkFiles[0], _config.OutputPath, overwrite: true);
            return CountLines(_config.OutputPath);
        }

        Console.WriteLine($"Merging {chunkFiles.Count} sorted chunks...");

        long linesWritten;
        if (chunkFiles.Count <= _config.MaxMergeFiles)
        {
            linesWritten = KWayMerger.Merge(chunkFiles, _config.OutputPath, _config.IoBufferSize);

            foreach (var f in chunkFiles)
            {
                try { File.Delete(f); }
                catch { /* best effort */ }
            }
        }
        else
        {
            linesWritten = KWayMerger.MultiPassMerge(chunkFiles, _config.OutputPath, _config.TempDirectory,
                _config.MaxMergeFiles, _config.IoBufferSize);
        }

        return linesWritten;
    }

    private static long CountLines(string path)
    {
        long count = 0;
        using var reader = new StreamReader(path);
        while (reader.ReadLine() is { } line)
        {
            if (line.Length > 0) count++;
        }
        return count;
    }
}
