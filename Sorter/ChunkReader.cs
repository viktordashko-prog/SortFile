using System.Diagnostics;

namespace Sorter;

public sealed class ChunkReader : IDisposable
{
    private readonly StreamReader _reader;
    private readonly int _maxLinesPerChunk;
    private bool _exhausted;

    public ChunkReader(string path, int ioBufferSize, int maxLinesPerChunk)
    {
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, ioBufferSize, FileOptions.SequentialScan);
        _reader = new StreamReader(stream);
        _maxLinesPerChunk = maxLinesPerChunk;
    }

    public (LineRecord[] Lines, int Count)? ReadChunk()
    {
        if (_exhausted)
            return null;

        var lines = new LineRecord[_maxLinesPerChunk];
        int count = 0;
        var sw = Stopwatch.StartNew();
        Console.WriteLine("start read");
        while (count < _maxLinesPerChunk)
        {
            string? line = _reader.ReadLine();


            if (line is null)
            {
                _exhausted = true;
                break;
            }

            if (line.Length == 0)
                continue;

            lines[count++] = LineRecord.Parse(line);
        }

        sw.Stop();

        Console.WriteLine($"read {sw.Elapsed.TotalSeconds} seconds");

        if (count == 0)
            return null;

        return (lines, count);
    }

    public void Dispose() => _reader.Dispose();
}
