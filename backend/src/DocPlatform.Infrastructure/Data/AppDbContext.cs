using DocPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocPlatform.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Template> Templates => Set<Template>();
    public DbSet<TemplateSection> TemplateSections => Set<TemplateSection>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // No two templates may share the same type, kind and version.
        modelBuilder.Entity<Template>()
            .HasIndex(t => new { t.Type, t.Kind, t.Version }).IsUnique();

        modelBuilder.Entity<TemplateSection>(section =>
        {
            section.HasIndex(s => new { s.TemplateId, s.Key }).IsUnique();
            section.Property(s => s.SchemaJson).HasColumnType("jsonb");
            section.Property(s => s.UiSchemaJson).HasColumnType("jsonb");
        });
    }
}