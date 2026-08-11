using TableIt.Core.IO;
using TableIt.Core.Models;

namespace TableIt.Core.FileFormats;

/// <summary>
/// Reads/writes .qst files: ported from qsetup.Frm's openqfile/savequestions (the
/// binary Get/Put loop over questversion, numquestions, then that many Question
/// records). Only the current v3 schema is supported so far — older v1/v2 files
/// need the convertv1questformat/convertv2questformat migration, not yet ported.
/// </summary>
public static class QuestFile
{
    private const short CurrentVersion = 3;

    public static QuestionFile Read(string path)
    {
        using var stream = File.OpenRead(path);
        using var reader = new BinaryVbReader(stream);

        var version = reader.ReadInt16();
        if (version != CurrentVersion)
        {
            throw new NotSupportedException(
                $"questversion {version} is a legacy v1/v2 .qst schema; only the current v{CurrentVersion} schema is supported so far.");
        }

        var file = new QuestionFile { QuestVersion = version };
        var numQuestions = reader.ReadInt16();
        for (var i = 0; i < numQuestions; i++)
        {
            file.Questions.Add(ReadQuestion(reader));
        }

        return file;
    }

    public static void Write(string path, QuestionFile file)
    {
        using var stream = File.Create(path);
        using var writer = new BinaryVbWriter(stream);

        writer.WriteInt16(CurrentVersion);
        writer.WriteInt16((short)file.Questions.Count);
        foreach (var question in file.Questions)
        {
            WriteQuestion(writer, question);
        }

        writer.Flush();
    }

    private static Question ReadQuestion(BinaryVbReader r) => new()
    {
        Qid = r.ReadVbString(),
        QType = r.ReadInt16(),
        VarName = r.ReadVbString(),
        QText = r.ReadVbString(),
        NumKeys = r.ReadInt16(),
        MaxResp = r.ReadInt16(),
        RespList = r.ReadVbString(),
        NumNets = r.ReadInt16(),
        NetList = r.ReadVbString(),
        BaseType = r.ReadInt16(),
        BaseCriteria = r.ReadVbString(),
        Percent = r.ReadVbBoolean(),
        TopBox = r.ReadInt16(),
        BottomBox = r.ReadInt16(),
        ShowMean = r.ReadVbBoolean(),
        ShowMedian = r.ReadVbBoolean(),
        ShowStdev = r.ReadVbBoolean(),
        ShowStdErr = r.ReadVbBoolean(),
        MeanDiff = r.ReadVbBoolean(),
        PropDiff = r.ReadVbBoolean(),
        PropDiffCol = r.ReadVbBoolean(),
        TbDiff = r.ReadVbBoolean(),
        StatConf = r.ReadInt16(),
        DkIn = r.ReadVbBoolean(),
        RefIn = r.ReadVbBoolean(),
        DisplayOrder = r.ReadInt16(),
        DisplayOrderList = r.ReadVbString(),
        OmitZeroes = r.ReadVbBoolean(),
        ShowCv = r.ReadVbBoolean(),
        ShowMode = r.ReadVbBoolean(),
        ShowVariance = r.ReadVbBoolean(),
        GroupName = r.ReadVbString(),
    };

    private static void WriteQuestion(BinaryVbWriter w, Question q)
    {
        w.WriteVbString(q.Qid);
        w.WriteInt16(q.QType);
        w.WriteVbString(q.VarName);
        w.WriteVbString(q.QText);
        w.WriteInt16(q.NumKeys);
        w.WriteInt16(q.MaxResp);
        w.WriteVbString(q.RespList);
        w.WriteInt16(q.NumNets);
        w.WriteVbString(q.NetList);
        w.WriteInt16(q.BaseType);
        w.WriteVbString(q.BaseCriteria);
        w.WriteVbBoolean(q.Percent);
        w.WriteInt16(q.TopBox);
        w.WriteInt16(q.BottomBox);
        w.WriteVbBoolean(q.ShowMean);
        w.WriteVbBoolean(q.ShowMedian);
        w.WriteVbBoolean(q.ShowStdev);
        w.WriteVbBoolean(q.ShowStdErr);
        w.WriteVbBoolean(q.MeanDiff);
        w.WriteVbBoolean(q.PropDiff);
        w.WriteVbBoolean(q.PropDiffCol);
        w.WriteVbBoolean(q.TbDiff);
        w.WriteInt16(q.StatConf);
        w.WriteVbBoolean(q.DkIn);
        w.WriteVbBoolean(q.RefIn);
        w.WriteInt16(q.DisplayOrder);
        w.WriteVbString(q.DisplayOrderList);
        w.WriteVbBoolean(q.OmitZeroes);
        w.WriteVbBoolean(q.ShowCv);
        w.WriteVbBoolean(q.ShowMode);
        w.WriteVbBoolean(q.ShowVariance);
        w.WriteVbString(q.GroupName);
    }
}
