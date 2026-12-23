using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SchoolResults.Models;

namespace SchoolResults.Data;

// The "DbContext" is the doorway to the database.
// IdentityDbContext adds the tables for users and roles.
public class SchoolContext(DbContextOptions<SchoolContext> options)
    : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Student> Students => Set<Student>();
    public DbSet<TeachingAssignment> Assignments => Set<TeachingAssignment>();

    // Extra rules that the database itself enforces
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); // sets up the Identity tables first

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

        modelBuilder.Entity<TeachingAssignment>(a =>
        {
            a.Property(x => x.ClassName).HasMaxLength(10);
            a.Property(x => x.Subject).HasMaxLength(50);

            // The same assignment cannot be added twice
            a.HasIndex(x => new { x.TeacherId, x.ClassName, x.Subject }).IsUnique();

            // Deleting a user also deletes their assignments
            a.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.TeacherId);
        });
    }
}
