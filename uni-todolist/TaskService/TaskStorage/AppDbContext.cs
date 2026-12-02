using Microsoft.EntityFrameworkCore;
using uni_todolist.TaskServices;

public class AppDbContext : DbContext
{
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<TaskCategory> Categories => Set<TaskCategory>();

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TaskItem>()
            .HasMany(x => x.Categories)
            .WithMany()
            .UsingEntity("TaskCategoryAssignments");

        modelBuilder.Entity<TaskItem>()
            .HasMany(x => x.Subtasks)
            .WithOne()
            .HasForeignKey("ParentTaskId")
            .OnDelete(DeleteBehavior.Restrict);
    }
}