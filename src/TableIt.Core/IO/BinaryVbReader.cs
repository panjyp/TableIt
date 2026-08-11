using System.Text;

namespace TableIt.Core.IO;

/// <summary>
/// Reads VB6's binary Put/Get record format, byte-for-byte, as verified against real
/// sample .qst/.ban files: fixed-size numeric types are little-endian (Integer=Int16,
/// Long=Int32, Single/Double as IEEE754, Date as an 8-byte OLE Automation double,
/// Boolean as an Int16 0/-1), and variable-length String fields are a 2-byte length
/// prefix followed by that many raw (CP1252) bytes - no null terminator, no padding.
/// </summary>
public sealed class BinaryVbReader : IDisposable
{
    private static readonly Encoding Cp1252 = CodePages.Cp1252;

    private readonly BinaryReader _reader;

    public BinaryVbReader(Stream stream)
    {
        _reader = new BinaryReader(stream, Cp1252, leaveOpen: true);
    }

    public bool EndOfStream => _reader.BaseStream.Position >= _reader.BaseStream.Length;

    public short ReadInt16() => _reader.ReadInt16();

    public int ReadInt32() => _reader.ReadInt32();

    public float ReadSingle() => _reader.ReadSingle();

    public double ReadDouble() => _reader.ReadDouble();

    public bool ReadVbBoolean() => _reader.ReadInt16() != 0;

    public DateTime ReadVbDate() => DateTime.FromOADate(_reader.ReadDouble());

    /// <summary>Reads a fixed-length "String * 1" field (no length prefix, exactly one byte).</summary>
    public char ReadFixedChar1() => (char)_reader.ReadByte();

    /// <summary>Reads a variable-length VB6 String member: Int16 length prefix + raw bytes.</summary>
    public string ReadVbString()
    {
        var length = _reader.ReadInt16();
        if (length <= 0)
        {
            return "";
        }

        var bytes = _reader.ReadBytes(length);
        return Cp1252.GetString(bytes);
    }

    public void Dispose() => _reader.Dispose();
}
