using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineLearningPlatform.Models;

namespace OnlineLearningPlatform.Configurations
{
    internal class InstructorConfiguration : IEntityTypeConfiguration<Instructor>
    {
        public void Configure(EntityTypeBuilder<Instructor> builder)
        {
            builder.HasKey(i => i.Id);

            builder.Property(i => i.FullName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(i => i.Email)
                .IsRequired()
                .HasMaxLength(150);

            builder.HasIndex(i => i.Email)
                .IsUnique();

            builder.Property(i => i.Bio)
                .HasMaxLength(500);

            builder.Property(i => i.JoinedDate)
                .IsRequired()
                .HasDefaultValueSql("GETDATE()");

            builder.HasData(
                new Instructor
                {
                    Id = 1,
                    FullName = "Ahmed Shaker",
                    Email = "ahmed.shaker@platform.com",
                    Bio = "Senior .NET and EF Core instructor.",
                    JoinedDate = new DateTime(2024, 1, 15)
                },
                new Instructor
                {
                    Id = 2,
                    FullName = "Sara Ali",
                    Email = "sara.ali@platform.com",
                    Bio = "Full-stack web and UI/UX trainer.",
                    JoinedDate = new DateTime(2024, 3, 10)
                }
            );
        }
    }
}
