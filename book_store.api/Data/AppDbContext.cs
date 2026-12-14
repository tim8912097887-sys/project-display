using book_store.api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace book_store.api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options): IdentityDbContext<ApplicationUser>(options)
{
     public DbSet<Category> Categories => Set<Category>();
     public DbSet<Project> Projects => Set<Project>();

     public DbSet<ProjectCategories> ProjectCategories => Set<ProjectCategories>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");

        // Primary Key
        entity.HasKey(c => c.Id);

        entity.Property(c => c.Id)
              .IsRequired();

        entity.Property(c => c.Name)
              .HasMaxLength(100)
              .IsRequired();

        // Unique Category Name
        entity.HasIndex(c => c.Name)
              .IsUnique();
        });

        modelBuilder.Entity<Project>(entity =>
        {
            entity.ToTable("Projects");

            entity.HasKey(p => p.Id);

            entity.Property(p => p.Id)
                  .IsRequired();

            entity.Property(p => p.Name)

                  .HasMaxLength(100)
                  .IsRequired();

            entity.Property(p => p.Description)
                  .HasMaxLength(250)
                  .IsRequired();

            entity.Property(p => p.ImageUrl)
                  .HasMaxLength(250);

            entity.Property(p => p.OwnerId)
                  .HasMaxLength(450)
                  .IsRequired();
                  
            entity.HasOne<ApplicationUser>()
                  .WithMany()
                  .HasForeignKey(p => p.OwnerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProjectCategories>(entity =>
        {
            entity.ToTable("ProjectCategories");

            entity.HasKey(pc => pc.Id);

            entity.Property(pc => pc.Id)
                  .IsRequired();

            entity.Property(pc => pc.ProjectId)
                  .IsRequired();

            entity.Property(pc => pc.CategoryId)
                  .IsRequired();

            // Prevent duplicate project-category relationships
            entity.HasIndex(pc => new
            {
                  pc.ProjectId,
                  pc.CategoryId
            }).IsUnique();

            // Project foreign key
            entity.HasOne<Project>()
                  .WithMany()
                  .HasForeignKey(pc => pc.ProjectId)
                  .OnDelete(DeleteBehavior.Cascade);

            // Category foreign key
            entity.HasOne<Category>()
                  .WithMany()
                  .HasForeignKey(pc => pc.CategoryId)
                  .OnDelete(DeleteBehavior.Cascade);
                  });
    }
}
