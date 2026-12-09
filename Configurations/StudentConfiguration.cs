using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineLearningPlatform.Models;

namespace OnlineLearningPlatform.Configurations
{
    internal class StudentConfiguration : IEntityTypeConfiguration<Student>
    {
        public void Configure(EntityTypeBuilder<Student> builder)
        {
            builder.HasKey(s => s.Id);

            builder.Property(s => s.FullName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(s => s.Email)
                .IsRequired()
                .HasMaxLength(150);

            builder.HasIndex(s => s.Email)
                .IsUnique();

            builder.Property(s => s.DateOfBirth)
                .IsRequired();

            builder.HasData(
                new Student
                {
                    Id = 1,
                    FullName = "Omar Hassan",
                    Email = "omar.hassan@student.com",
                    DateOfBirth = new DateTime(2001, 5, 12)
                },
                new Student
                {
                    Id = 2,
                    FullName = "Mona Tarek",
                    Email = "mona.tarek@student.com",
                    DateOfBirth = new DateTime(2002, 8, 23)
                },
                new Student
                {
                    Id = 3,
                    FullName = "Youssef Adel",
                    Email = "youssef.adel@student.com",
                    DateOfBirth = new DateTime(2000, 11, 4)
                }
            );
        }
    }
}
