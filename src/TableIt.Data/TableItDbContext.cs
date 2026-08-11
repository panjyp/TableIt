using Microsoft.EntityFrameworkCore;
using TableIt.Data.Entities;

namespace TableIt.Data;

public sealed class TableItDbContext : DbContext
{
    public DbSet<ProjectEntity> Projects => Set<ProjectEntity>();
    public DbSet<QuestionEntity> Questions => Set<QuestionEntity>();
    public DbSet<RespondentEntity> Respondents => Set<RespondentEntity>();
    public DbSet<ResponseValueEntity> ResponseValues => Set<ResponseValueEntity>();
    public DbSet<BannerFileEntity> BannerFiles => Set<BannerFileEntity>();
    public DbSet<BannerColumnEntity> BannerColumns => Set<BannerColumnEntity>();
    public DbSet<BannerRunEntity> BannerRuns => Set<BannerRunEntity>();
    public DbSet<WeightSchemeEntity> WeightSchemes => Set<WeightSchemeEntity>();
    public DbSet<WeightValueEntity> WeightValues => Set<WeightValueEntity>();

    public TableItDbContext(DbContextOptions<TableItDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProjectEntity>(e =>
        {
            e.HasIndex(p => p.Name);
        });

        modelBuilder.Entity<QuestionEntity>(e =>
        {
            e.HasOne(q => q.Project).WithMany(p => p.Questions).HasForeignKey(q => q.ProjectId);
            e.HasIndex(q => new { q.ProjectId, q.Qid }).IsUnique();
        });

        modelBuilder.Entity<RespondentEntity>(e =>
        {
            e.HasOne(r => r.Project).WithMany(p => p.Respondents).HasForeignKey(r => r.ProjectId);
            e.HasIndex(r => new { r.ProjectId, r.RowNumber }).IsUnique();
        });

        modelBuilder.Entity<ResponseValueEntity>(e =>
        {
            e.HasOne(v => v.Respondent).WithMany(r => r.Values).HasForeignKey(v => v.RespondentId);
            // Fast per-question loads: pull one column across every respondent in a project without joining Respondent first.
            e.HasIndex(v => new { v.ProjectId, v.ColumnIndex });
            e.HasIndex(v => new { v.RespondentId, v.ColumnIndex }).IsUnique();
        });

        modelBuilder.Entity<BannerFileEntity>(e =>
        {
            e.HasOne(b => b.Project).WithMany(p => p.BannerFiles).HasForeignKey(b => b.ProjectId);
        });

        modelBuilder.Entity<BannerColumnEntity>(e =>
        {
            e.HasOne(c => c.BannerFile).WithMany(b => b.Columns).HasForeignKey(c => c.BannerFileId);
            e.HasIndex(c => new { c.BannerFileId, c.Ordinal }).IsUnique();
        });

        modelBuilder.Entity<BannerRunEntity>(e =>
        {
            e.HasOne(r => r.BannerFile).WithMany(b => b.Runs).HasForeignKey(r => r.BannerFileId);
            // The lookup that makes "any individual table quickly accessed" real: most-recent run for a project+banner.
            e.HasIndex(r => new { r.ProjectId, r.BannerFileId, r.RunAtUtc });
        });

        modelBuilder.Entity<WeightSchemeEntity>(e =>
        {
            e.HasOne(s => s.Project).WithMany(p => p.WeightSchemes).HasForeignKey(s => s.ProjectId);
            e.HasIndex(s => new { s.ProjectId, s.Ordinal }).IsUnique();
        });

        modelBuilder.Entity<WeightValueEntity>(e =>
        {
            e.HasOne(v => v.Respondent).WithMany().HasForeignKey(v => v.RespondentId);
            e.HasOne(v => v.WeightScheme).WithMany().HasForeignKey(v => v.WeightSchemeId);
            e.HasIndex(v => new { v.RespondentId, v.WeightSchemeId }).IsUnique();
        });
    }
}
