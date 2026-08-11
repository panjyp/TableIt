using TableIt.Core.IO;
using TableIt.Core.Models;

namespace TableIt.Core.FileFormats;

/// <summary>
/// Reads/writes .ban files: ported from banner.Frm's savebanners/getbanners
/// (numcolumns, acolumn, bnumber, jobnumber, bdate, title, then that many Banner records).
/// </summary>
public static class BanFile
{
    public static BannerFile Read(string path)
    {
        using var stream = File.OpenRead(path);
        using var reader = new BinaryVbReader(stream);

        var file = new BannerFile
        {
            NumColumns = reader.ReadInt16(),
            AColumn = reader.ReadInt16(),
            BNumber = reader.ReadInt16(),
            JobNumber = reader.ReadInt32(),
            BDate = reader.ReadVbDate(),
            Title = reader.ReadVbString(),
        };

        for (var i = 0; i < file.NumColumns; i++)
        {
            file.Banners.Add(ReadBanner(reader));
        }

        return file;
    }

    public static void Write(string path, BannerFile file)
    {
        using var stream = File.Create(path);
        using var writer = new BinaryVbWriter(stream);

        writer.WriteInt16(file.NumColumns);
        writer.WriteInt16(file.AColumn);
        writer.WriteInt16(file.BNumber);
        writer.WriteInt32(file.JobNumber);
        writer.WriteVbDate(file.BDate);
        writer.WriteVbString(file.Title);

        foreach (var banner in file.Banners)
        {
            WriteBanner(writer, banner);
        }

        writer.Flush();
    }

    private static Banner ReadBanner(BinaryVbReader r) => new()
    {
        CNumber = r.ReadInt16(),
        CtLabel = r.ReadVbString(),
        ClLabel = r.ReadVbString(),
        BCriteria = r.ReadVbString(),
        BoolIndex = r.ReadInt16(),
        IsDiff = r.ReadVbBoolean(),
        Diff1 = r.ReadInt16(),
        Diff2 = r.ReadInt16(),
        StatLabel = r.ReadVbString(),
    };

    private static void WriteBanner(BinaryVbWriter w, Banner b)
    {
        w.WriteInt16(b.CNumber);
        w.WriteVbString(b.CtLabel);
        w.WriteVbString(b.ClLabel);
        w.WriteVbString(b.BCriteria);
        w.WriteInt16(b.BoolIndex);
        w.WriteVbBoolean(b.IsDiff);
        w.WriteInt16(b.Diff1);
        w.WriteInt16(b.Diff2);
        w.WriteVbString(b.StatLabel);
    }
}
