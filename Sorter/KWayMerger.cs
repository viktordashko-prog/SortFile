using System.Text;

namespace Sorter;

public static class KWayMerger
{

    public static long Merge(IReadOnlyList<string> sortedFiles, string outputPath, int ioBufferSize)
    {
        long linesWritten = 0;
        var readers = new StreamReader[sortedFiles.Count];
        try
        {
            var queue = new PriorityQueue<int, LineRecord>(LineComparer.Instance);
            var currentLines = new LineRecord?[sortedFiles.Count];

            for (int i = 0; i < sortedFiles.Count; i++)
            {
                var stream = new FileStream(sortedFiles[i], FileMode.Open, FileAccess.Read, FileShare.Read, ioBufferSize, FileOptions.SequentialScan);
                readers[i] = new StreamReader(stream);
                if (TryReadRecord(readers[i], out var record))
                {
                    currentLines[i] = record;
                    queue.Enqueue(i, record);
                }
            }

            using var writer = new StreamWriter(outputPath, append: false, encoding: new UTF8Encoding(false), bufferSize: ioBufferSize);

            while (queue.Count > 0)
            {
                int fileIndex = queue.Dequeue();
                LineRecord record = currentLines[fileIndex]!.Value;

                record.WriteTo(writer);
                linesWritten++;

                if (TryReadRecord(readers[fileIndex], out var nextRecord))
                {
                    currentLines[fileIndex] = nextRecord;
                    queue.Enqueue(fileIndex, nextRecord);
                }
            }
        }
        finally
        {
            foreach (var reader in readers)
                reader?.Dispose();
        }

        return linesWritten;
    }

    public static long MultiPassMerge(
        IReadOnlyList<string> sortedFiles,
        string outputPath,
        string tempDirectory,
        int maxMergeFiles,
        int ioBufferSize)
    {
        var currentFiles = new List<string>(sortedFiles);
        int pass = 0;

        while (currentFiles.Count > maxMergeFiles)
        {
            pass++;
            var nextFiles = new List<string>();
            Console.WriteLine($"  Merge pass {pass}: {currentFiles.Count} files -> groups of {maxMergeFiles}");

            for (int i = 0; i < currentFiles.Count; i += maxMergeFiles)
            {
                int groupSize = Math.Min(maxMergeFiles, currentFiles.Count - i);
                var group = currentFiles.GetRange(i, groupSize);

                string intermediatePath = Path.Combine(tempDirectory, $"merge_p{pass}_{i / maxMergeFiles:D4}.tmp");
                Merge(group, intermediatePath, ioBufferSize);
                nextFiles.Add(intermediatePath);

                if (pass > 1)
                {
                    foreach (var f in group)
                        TryDelete(f);
                }
            }

            if (pass == 1)
            {
                foreach (var f in currentFiles)
                    TryDelete(f);
            }

            currentFiles = nextFiles;
        }

        long linesWritten = Merge(currentFiles, outputPath, ioBufferSize);

        foreach (var f in currentFiles)
            TryDelete(f);

        return linesWritten;
    }

    private static bool TryReadRecord(StreamReader reader, out LineRecord record)
    {
        while (true)
        {
            string? line = reader.ReadLine();
            if (line is null)
            {
                record = default;
                return false;
            }
            if (line.Length == 0)
                continue;

            record = LineRecord.Parse(line);
            return true;
        }
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch { /* best effort cleanup */ }
    }
}
