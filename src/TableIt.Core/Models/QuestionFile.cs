namespace TableIt.Core.Models;

/// <summary>
/// The full contents of a .qst file: version + question count header, followed by
/// that many Question records. questversion 3 = current schema (Question); older
/// files (0/1) use the v1/v2 schemas and are migrated on load - see QuestFileReader.
/// </summary>
public sealed class QuestionFile
{
    public short QuestVersion { get; set; }
    public List<Question> Questions { get; } = new();
}
