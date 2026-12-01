using Microsoft.EntityFrameworkCore;
using LostAndFound.Api.Features.Items;
using LostAndFound.Api.Features.Alerts;
namespace LostAndFound.Api.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }
    
    public DbSet<FoundItem> FoundItems { get; set; }
    public DbSet<SavedSearch> SavedSearches => Set<SavedSearch>();
    public DbSet<SavedSearchNotification> SavedSearchNotifications => Set<SavedSearchNotification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}

