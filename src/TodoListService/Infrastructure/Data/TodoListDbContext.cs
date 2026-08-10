using Microsoft.EntityFrameworkCore;
using TodoListService.Domain;

namespace TodoListService.Infrastructure.Data;

public class TodoListDbContext : DbContext
{
    public TodoListDbContext(DbContextOptions<TodoListDbContext> options) : base(options)
    {
    }

    public DbSet<TodoList> TodoLists => Set<TodoList>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TodoList>(entity =>
        {
            entity.HasKey(t => t.Id);

            entity.Property(t => t.Title)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(t => t.Colour)
                .HasMaxLength(50);

            entity.Property(t => t.Created);
            entity.Property(t => t.CreatedBy)
                .HasMaxLength(450);
            entity.Property(t => t.LastModified);
            entity.Property(t => t.LastModifiedBy)
                .HasMaxLength(450);
        });
    }
}
