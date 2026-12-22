using Microsoft.EntityFrameworkCore;
using SchoolResults.Models;

namespace SchoolResults.Data;

// The "DbContext" is the doorway to the database.
// Entity Framework Core turns C# queries on it into SQL.
public class SchoolContext(DbContextOptions<SchoolContext> options) : DbContext(options)
{
    public DbSet<Student> Students => Set<Student>();

    // Extra rules that the database itself enforces
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Student>(student =>
        {
            student.Property(s => s.Name).HasMaxLength(100);
            student.Property(s => s.ClassName).HasMaxLength(10);
        });

        modelBuilder.Entity<Mark>(mark =>
        {
            mark.Property(m => m.Subject).HasMaxLength(50);

            // A student can have only one mark per subject
            mark.HasIndex(m => new { m.StudentId, m.Subject }).IsUnique();

            // Scores outside 0-100 can never be saved
            mark.ToTable(t => t.HasCheckConstraint("CK_Mark_Score", "\"Score\" BETWEEN 0 AND 100"));
        });
    }
}
