using System.Text;

namespace Sorter;

public static class ChunkSorter
{

    public static string SortAndWrite(LineRecord[] lines, int count, string tempDirectory, int chunkIndex, int ioBufferSize)
    {
        string tempPath = Path.Combine(tempDirectory, $"chunk_{chunkIndex:D4}.tmp");

        Array.Sort(lines, 0, count, LineComparer.Instance);
        using var writer = new StreamWriter(tempPath, append: false, encoding: new UTF8Encoding(false),
            bufferSize: ioBufferSize);

        for (int i = 0; i < count; i++)
        {
            lines[i].WriteTo(writer);
        }

        return tempPath;

        //}

    }
}
