using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineLearningPlatform.Enums;
using OnlineLearningPlatform.Models;

namespace OnlineLearningPlatform.Configurations
{
    internal class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
    {
        public void Configure(EntityTypeBuilder<Enrollment> builder)
        {
            // Composite key: a student can enroll in the same course only once
            builder.HasKey(e => new { e.StudentId, e.CourseId });

            builder.Property(e => e.EnrollmentDate)
                .IsRequired()
                .HasDefaultValueSql("GETDATE()");

            builder.Property(e => e.Progress)
                .IsRequired()
                .HasDefaultValue(0);

            builder.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            builder.Property(e => e.FinalGrade)
                .HasPrecision(5, 2);

            builder.ToTable(tb =>
            {
                tb.HasCheckConstraint("CK_Enrollment_Progress", "[Progress] BETWEEN 0 AND 100");
            });

            builder.HasOne(e => e.Student)
                .WithMany(s => s.Enrollments)
                .HasForeignKey(e => e.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(e => e.Course)
                .WithMany(c => c.Enrollments)
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasData(
                new Enrollment
                {
                    StudentId = 1,
                    CourseId = 1,
                    EnrollmentDate = new DateTime(2025, 5, 1),
                    Progress = 60,
                    Status = EnrollmentStatus.Active,
                    FinalGrade = null
                },
                new Enrollment
                {
                    StudentId = 2,
                    CourseId = 1,
                    EnrollmentDate = new DateTime(2025, 5, 3),
                    Progress = 100,
                    Status = EnrollmentStatus.Completed,
                    FinalGrade = 95.50m
                },
                new Enrollment
                {
                    StudentId = 1,
                    CourseId = 4,
                    EnrollmentDate = new DateTime(2025, 5, 10),
                    Progress = 40,
                    Status = EnrollmentStatus.Active,
                    FinalGrade = null
                },
                new Enrollment
                {
                    StudentId = 3,
                    CourseId = 4,
                    EnrollmentDate = new DateTime(2025, 5, 12),
                    Progress = 80,
                    Status = EnrollmentStatus.Active,
                    FinalGrade = null
                }
            );
        }
    }
}
