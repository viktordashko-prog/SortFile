namespace Sorter;

public readonly record struct LineRecord(int Number, string Text
    )
{
    public static LineRecord Parse(ReadOnlySpan<char> line)
    {
        int dotIndex = line.IndexOf(". ");
        if (dotIndex < 1)
            throw new FormatException($"Invalid line format: '{line}'");

        int number = ParseIntFast(line[..dotIndex]);
        string text = line[(dotIndex + 2)..].ToString();
        return new LineRecord(number, text);
    }



    static int ParseIntFast(ReadOnlySpan<char> s)
    {
        int result = 0;
        for (int i = 0; i < s.Length; i++)
            result = result * 10 + (s[i] - '0');
        return result;
    }


    public void WriteTo(TextWriter writer)
    {
        writer.Write(Number);
        writer.Write(". ");
        writer.Write(Text);
        writer.Write('\n');
    }
}
