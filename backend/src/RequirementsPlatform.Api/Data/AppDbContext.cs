using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RequirementsPlatform.Api.Domain.Entities;

namespace RequirementsPlatform.Api.Data;

/// <summary>
/// EF Core database context using ASP.NET Core Identity with Guid keys.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<Document> Documents => Set<Document>();

    public DbSet<DocumentVersion> DocumentVersions => Set<DocumentVersion>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Project>(entity =>
        {
            entity.Property(p => p.Name).HasMaxLength(200).IsRequired();
            entity.Property(p => p.Customer).HasMaxLength(200);
            entity.Property(p => p.Domain).HasMaxLength(200);
            entity.Property(p => p.TechnologyStack).HasMaxLength(500);
            entity.Property(p => p.Status).HasConversion<string>().HasMaxLength(32);

            entity.HasOne(p => p.CreatedBy)
                .WithMany()
                .HasForeignKey(p => p.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Document>(entity =>
        {
            entity.Property(d => d.Name).HasMaxLength(300).IsRequired();
            entity.Property(d => d.Type).HasConversion<string>().HasMaxLength(32);
            entity.Property(d => d.Status).HasConversion<string>().HasMaxLength(32);

            entity.HasOne(d => d.Project)
                .WithMany()
                .HasForeignKey(d => d.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(d => d.Versions)
                .WithOne(v => v.Document)
                .HasForeignKey(v => v.DocumentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<DocumentVersion>(entity =>
        {
            entity.Property(v => v.FileName).HasMaxLength(300);
            entity.Property(v => v.StoredFileName).HasMaxLength(300);
            entity.Property(v => v.ContentType).HasMaxLength(150);

            entity.HasOne(v => v.UploadedBy)
                .WithMany()
                .HasForeignKey(v => v.UploadedById)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
