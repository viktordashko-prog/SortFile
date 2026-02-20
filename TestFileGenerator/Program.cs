using System.Buffers;
using System.Diagnostics;
using System.Text;
using System.Threading.Channels;
using TestFileGenerator;


var path = Path.Combine("C:\\TestSort", "testfile.txt");
Console.WriteLine($"Please enter the path to create the file.\n Default:{path}");

var pathConsole = Console.ReadLine();
if (!string.IsNullOrWhiteSpace(pathConsole))
{
    path= pathConsole;
}

string? directory = Path.GetDirectoryName(path);

if (!string.IsNullOrEmpty(directory))
{
    Directory.CreateDirectory(directory);
}

long sizeInGb = 100;


Console.WriteLine($"Please enter the size of the generated file in GB.\n Default:{sizeInGb}");

var size = Console.ReadLine();


if (!string.IsNullOrEmpty(size))
{
    long.TryParse(size, out sizeInGb);
}

long targetBytes = sizeInGb * 1024L * 1024L * 1024L;

int producerCount = Environment.ProcessorCount;
const int BufferSize = 16 * 1024 * 1024;

Console.WriteLine($"Generating {sizeInGb} GB file: {path}");
Console.WriteLine($"Producers: {producerCount}");

var sw = Stopwatch.StartNew();

using var fs = new FileStream(
    path,
    FileMode.Create,
    FileAccess.Write,
    FileShare.None,
    bufferSize: BufferSize,
    FileOptions.SequentialScan);

var channel = Channel.CreateBounded<(byte[] Buffer, int Length)>(
    new BoundedChannelOptions(producerCount * 2)
    {
        SingleReader = true,
        SingleWriter = false,
        FullMode = BoundedChannelFullMode.Wait
    });

long totalBytesTarget = targetBytes;
long bytesAssigned = 0;
long totalLines = 0;
long totalWritten = 0;
long lastReportedMb = 0;

var writerTask = Task.Run(async () =>
{
    await foreach (var (buffer, length) in channel.Reader.ReadAllAsync())
    {
        await fs.WriteAsync(buffer.AsMemory(0, length));
        Interlocked.Add(ref totalWritten, length);
        ArrayPool<byte>.Shared.Return(buffer);

        long currentMb = Interlocked.Read(ref totalWritten) / (1024 * 1024);
        long lastMb = Interlocked.Read(ref lastReportedMb);
        if (currentMb - lastMb >= 1024)
        {
            if (Interlocked.CompareExchange(ref lastReportedMb, currentMb, lastMb) == lastMb)
            {
                double elapsedSec = sw.Elapsed.TotalSeconds;
                double throughputMbS = currentMb / elapsedSec;
                Console.WriteLine($"  {currentMb / 1024.0:F1} GB written | {throughputMbS:F0} MB/s");
            }
        }
    }
});

var producers = new Task[producerCount];
for (int p = 0; p < producerCount; p++)
{
    producers[p] = Task.Run(async () =>
    {
        var rng = Random.Shared;

        while (true)
        {
            long myTarget = Interlocked.Add(ref bytesAssigned, BufferSize);
            if (myTarget - BufferSize >= totalBytesTarget)
                break;

            long bytesToGenerate = Math.Min(BufferSize, totalBytesTarget - (myTarget - BufferSize));

            byte[] buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
            int offset = 0;
            long localLines = 0;

            while (offset < bytesToGenerate - 200)
            {
                int number = rng.Next(1, 100_000);

                number.TryFormat(buffer.AsSpan(offset), out int charsWritten);
                offset += charsWritten;

                buffer[offset++] = (byte)'.';
                buffer[offset++] = (byte)' ';

                var prefix = StringPool.Prefixes[rng.Next(StringPool.Prefixes.Length)];
                offset += Encoding.ASCII.GetBytes(prefix, buffer.AsSpan(offset));

                buffer[offset++] = (byte)' ';

                var baseName = StringPool.BaseNames[rng.Next(StringPool.BaseNames.Length)];
                offset += Encoding.ASCII.GetBytes(baseName, buffer.AsSpan(offset));

                buffer[offset++] = (byte)' ';

                var suffix = StringPool.Suffixes[rng.Next(StringPool.Suffixes.Length)];
                offset += Encoding.ASCII.GetBytes(suffix, buffer.AsSpan(offset));

                buffer[offset++] = (byte)'\n';
                localLines++;
            }

            Interlocked.Add(ref totalLines, localLines);
            await channel.Writer.WriteAsync((buffer, offset));
        }
    });
}

await Task.WhenAll(producers);
channel.Writer.Complete();
await writerTask;

sw.Stop();
long finalWritten = Interlocked.Read(ref totalWritten);
long finalLines = Interlocked.Read(ref totalLines);
double totalSec = sw.Elapsed.TotalSeconds;
double finalThroughput = (finalWritten / (1024.0 * 1024.0)) / totalSec;

Console.WriteLine();
Console.WriteLine($"Done: {finalLines:N0} lines, {finalWritten / (1024.0 * 1024.0 * 1024.0):F2} GB");
Console.WriteLine($"Elapsed: {sw.Elapsed:hh\\:mm\\:ss\\.fff}");
Console.WriteLine($"Throughput: {finalThroughput:F0} MB/s");
