using Microsoft.EntityFrameworkCore;
namespace GameServerApi.Models;

public class BDDContext(DbContextOptions<BDDContext> options) : DbContext(options)
{
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        if (!options.IsConfigured)
        {
            options.UseSqlite("Data Source=BDD.db");
        }
        
    }

    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Progression> Progressions { get; set; } = null!;
    public DbSet<InventoryEntry> InventoryEntries { get; set; } = null!;
    public DbSet<Item> Items { get; set; } = null!;
}