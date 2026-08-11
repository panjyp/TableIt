using System.Text;

namespace TableIt.Core.IO;

/// <summary>Writes VB6's binary Put record format — the exact inverse of <see cref="BinaryVbReader"/>.</summary>
public sealed class BinaryVbWriter : IDisposable
{
    private static readonly Encoding Cp1252 = CodePages.Cp1252;

    private readonly BinaryWriter _writer;

    public BinaryVbWriter(Stream stream)
    {
        _writer = new BinaryWriter(stream, Cp1252, leaveOpen: true);
    }

    public void WriteInt16(short value) => _writer.Write(value);

    public void WriteInt32(int value) => _writer.Write(value);

    public void WriteSingle(float value) => _writer.Write(value);

    public void WriteDouble(double value) => _writer.Write(value);

    public void WriteVbBoolean(bool value) => _writer.Write((short)(value ? -1 : 0));

    public void WriteVbDate(DateTime value) => _writer.Write(value.ToOADate());

    /// <summary>Writes a fixed-length "String * 1" field (no length prefix, exactly one byte).</summary>
    public void WriteFixedChar1(char value) => _writer.Write((byte)value);

    /// <summary>Writes a variable-length VB6 String member: Int16 length prefix + raw bytes.</summary>
    public void WriteVbString(string value)
    {
        var bytes = Cp1252.GetBytes(value);
        _writer.Write((short)bytes.Length);
        _writer.Write(bytes);
    }

    public void Flush() => _writer.Flush();

    public void Dispose() => _writer.Dispose();
}
