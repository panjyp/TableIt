using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TableIt.Data;

/// <summary>Lets `dotnet ef migrations add` create a context without a startup project wiring up DI.</summary>
public sealed class TableItDbContextFactory : IDesignTimeDbContextFactory<TableItDbContext>
{
    public TableItDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TableItDbContext>()
            .UseSqlite("Data Source=tableit.design.db")
            .Options;
        return new TableItDbContext(options);
    }
}
