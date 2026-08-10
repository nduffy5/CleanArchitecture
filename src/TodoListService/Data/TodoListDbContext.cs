using Microsoft.EntityFrameworkCore;
using TodoListService.Models;

namespace TodoListService.Data;

public class TodoListDbContext : DbContext
{
    public TodoListDbContext(DbContextOptions<TodoListDbContext> options) : base(options) { }

    public DbSet<TodoListItem> TodoLists => Set<TodoListItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TodoListItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.OwnerId).IsRequired();
        });
    }
}
