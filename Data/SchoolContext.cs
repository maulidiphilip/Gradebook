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
    public DbSet<Enrolment> Enrolments => Set<Enrolment>();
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

        modelBuilder.Entity<Enrolment>(e =>
        {
            e.Property(x => x.Year).HasMaxLength(7);
            e.Property(x => x.ClassName).HasMaxLength(10);

            // One class per student per year
            e.HasIndex(x => new { x.StudentId, x.Year }).IsUnique();

            // Class lists are looked up by year and class: this keeps them fast
            e.HasIndex(x => new { x.Year, x.ClassName });
        });

        modelBuilder.Entity<Mark>(mark =>
        {
            mark.Property(m => m.Subject).HasMaxLength(50);

            mark.Property(m => m.Year).HasMaxLength(7);

            // Marks saved before terms existed become 2026/27, Term 1
            mark.Property(m => m.Year).HasDefaultValue("2026/27");
            mark.Property(m => m.Term).HasDefaultValue(1);

            // One mark per student, subject and term
            mark.HasIndex(m => new { m.StudentId, m.Subject, m.Year, m.Term }).IsUnique();

            // Scores outside 0-100 can never be saved
            mark.ToTable(t => t.HasCheckConstraint("CK_Mark_Score", "\"Score\" BETWEEN 0 AND 100"));
            mark.ToTable(t => t.HasCheckConstraint("CK_Mark_Term", "\"Term\" BETWEEN 1 AND 3"));
        });

        modelBuilder.Entity<TeachingAssignment>(a =>
        {
            a.Property(x => x.ClassName).HasMaxLength(10);
            a.Property(x => x.Subject).HasMaxLength(50);
            a.Property(x => x.Year).HasMaxLength(7).HasDefaultValue("2026/27");

            // The same assignment cannot be added twice
            a.HasIndex(x => new { x.TeacherId, x.ClassName, x.Subject, x.Year }).IsUnique();

            // One teacher owns a class and subject for a year
            a.HasIndex(x => new { x.Year, x.ClassName, x.Subject }).IsUnique();

            // Deleting a user also deletes their assignments
            a.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.TeacherId);
        });
    }
}
