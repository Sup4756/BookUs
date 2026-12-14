using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace BookUs.Data;
// Tooling must never execute Program/SeedData against a live database.
public class ReadingDesignTimeFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var config = new ConfigurationBuilder().SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true).AddEnvironmentVariables().Build();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>();
        if (config.GetValue<bool>("UseSqlite", true))
            options.UseSqlite(config.GetConnectionString("SqliteConnection") ?? "Data Source=bookus.db");
        else options.UseSqlServer(config.GetConnectionString("DefaultConnection"));
        return new ApplicationDbContext(options.Options);
    }
}
