namespace TableIt.Data.Entities;

/// <summary>One named weight column from a .wgt file (module1.Bas's wlarray/weightarray columns 1..numweights — column 0, "unweighted", is implicit and not stored).</summary>
public sealed class WeightSchemeEntity
{
    public int Id { get; set; }
    public int ProjectId { get; set; }
    public ProjectEntity Project { get; set; } = null!;

    public string Name { get; set; } = "";

    /// <summary>Position in the .wgt header row (0-based).</summary>
    public int Ordinal { get; set; }
}
