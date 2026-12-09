using Microsoft.EntityFrameworkCore;
using OnlineLearningPlatform.Contexts;
using OnlineLearningPlatform.Enums;
using OnlineLearningPlatform.Models;

namespace OnlineLearningPlatform
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            using PlatformDbContext dbContext = new PlatformDbContext();
            await dbContext.Database.MigrateAsync(); // Auto-apply any pending migrations

            #region Create Operations
            Console.WriteLine("=== 1. Add Instructor ===");
            int newInstructorId = await AddInstructorAsync(
                dbContext,
                "Karim Nabil",
                "karim.nabil@platform.com",
                "Backend engineer and SQL Server specialist.");

            Console.WriteLine("\n=== 2. Add Course ===");
            await AddCourseAsync(
                dbContext,
                "SQL Server Performance Tuning",
                "Indexing, execution plans, and query optimization.",
                275.00m,
                CourseLevel.Intermediate,
                newInstructorId,
                categoryId: 2);
            // Missing instructor check
            await AddCourseAsync(
                dbContext,
                "Invalid Course Test",
                null,
                100.00m,
                CourseLevel.Beginner,
                instructorId: 999,
                categoryId: 2);

            Console.WriteLine("\n=== 3. Add Several Students (AddRange) ===");
            await AddStudentsAsync(dbContext);

            Console.WriteLine("\n=== 4. Enroll Student ===");
            // Valid enrollment in a published course (Course 2: ASP.NET Core Web API)
            await EnrollStudentAsync(dbContext, studentId: 1, courseId: 2);
            // Refused: unpublished course (Course 3: Entity Framework Core Deep Dive)
            await EnrollStudentAsync(dbContext, studentId: 1, courseId: 3);
            // Refused: duplicate enrollment (Student 1 is already enrolled in Course 1)
            await EnrollStudentAsync(dbContext, studentId: 1, courseId: 1);
            #endregion

            #region Read Operations
            Console.WriteLine("\n=== 5. Find Course ===");
            await FindCourseAsync(dbContext, courseId: 1, title: "ASP.NET Core Web API");
            await FindCourseAsync(dbContext, courseId: 999, title: "Non Existent Course");

            Console.WriteLine("\n=== 6. Filter Courses By Price ===");
            await FilterCoursesByPriceAsync(dbContext, minPrice: 150m, maxPrice: 300m);

            Console.WriteLine("\n=== 7. Sub-Categories & Top-Level Categories ===");
            await PrintCategoriesAsync(dbContext, parentCategoryId: 1);

            Console.WriteLine("\n=== 8. Course Roster (Without Joins) ===");
            await PrintCourseRosterAsync(dbContext, courseId: 4);
            #endregion

            #region Update Operations
            Console.WriteLine("\n=== 9. Change Course Price ===");
            await ChangeCoursePriceAsync(dbContext, courseId: 1, newPrice: 220.00m);

            Console.WriteLine("\n=== 10. Update Enrollment Progress ===");
            await UpdateEnrollmentProgressAsync(dbContext, studentId: 1, courseId: 1, newProgress: 120); // Invalid
            await UpdateEnrollmentProgressAsync(dbContext, studentId: 1, courseId: 1, newProgress: 100); // Completed

            Console.WriteLine("\n=== 11. Publish Course ===");
            await PublishCourseAsync(dbContext, courseId: 3);
            #endregion

            #region Delete Operations
            Console.WriteLine("\n=== 12. Unenroll Student ===");
            await UnenrollStudentAsync(dbContext, studentId: 1, courseId: 2);

            Console.WriteLine("\n=== 13. Delete Category (Unsafe vs Safe) ===");
            await DeleteCategoryUnsafeAsync(dbContext, categoryId: 1);
            await DeleteCategorySafeAsync(dbContext, categoryId: 1);

            Console.WriteLine("\n=== 14. Delete Course With Enrollments ===");
            await DeleteCourseWithEnrollmentsAsync(dbContext, courseId: 4);
            #endregion
        }

        #region Create

        // 1. Add an instructor and print the generated Id
        static async Task<int> AddInstructorAsync(
            PlatformDbContext dbContext,
            string fullName,
            string email,
            string? bio)
        {
            Instructor? existing = await dbContext.Instructors.FirstOrDefaultAsync(i => i.Email == email);
            if (existing is not null)
            {
                Console.WriteLine($"Instructor with email '{email}' already exists (Id = {existing.Id}).");
                return existing.Id;
            }

            Instructor instructor = new Instructor
            {
                FullName = fullName,
                Email = email,
                Bio = bio,
                JoinedDate = DateTime.Now
            };

            dbContext.Instructors.Add(instructor);
            await dbContext.SaveChangesAsync();

            Console.WriteLine($"Added Instructor: {instructor.FullName} (Id = {instructor.Id})");
            return instructor.Id;
        }

        // 2. Add a course after checking that both instructor and category exist
        static async Task AddCourseAsync(
            PlatformDbContext dbContext,
            string title,
            string? description,
            decimal price,
            CourseLevel level,
            int instructorId,
            int categoryId)
        {
            bool instructorExists = await dbContext.Instructors.AnyAsync(i => i.Id == instructorId);
            if (!instructorExists)
            {
                Console.WriteLine($"Cannot add course: Instructor with Id {instructorId} was not found.");
                return;
            }

            bool categoryExists = await dbContext.Categories.AnyAsync(c => c.Id == categoryId);
            if (!categoryExists)
            {
                Console.WriteLine($"Cannot add course: Category with Id {categoryId} was not found.");
                return;
            }

            Course course = new Course
            {
                Title = title,
                Description = description,
                Price = price,
                Level = level,
                IsPublished = false,
                PublishedDate = null,
                InstructorId = instructorId,
                CategoryId = categoryId
            };

            dbContext.Courses.Add(course);
            await dbContext.SaveChangesAsync();

            Console.WriteLine($"Added Course: {course.Title} (Id = {course.Id})");
        }

        // 3. Insert three students using one AddRange and one SaveChangesAsync
        static async Task AddStudentsAsync(PlatformDbContext dbContext)
        {
            List<Student> candidates = new List<Student>
            {
                new Student
                {
                    FullName = "Nourhan Magdy",
                    Email = "nourhan.magdy@student.com",
                    DateOfBirth = new DateTime(2003, 2, 14)
                },
                new Student
                {
                    FullName = "Mostafa Essam",
                    Email = "mostafa.essam@student.com",
                    DateOfBirth = new DateTime(2001, 9, 30)
                },
                new Student
                {
                    FullName = "Salma Khaled",
                    Email = "salma.khaled@student.com",
                    DateOfBirth = new DateTime(2002, 4, 19)
                }
            };

            List<string> candidateEmails = candidates.Select(s => s.Email).ToList();
            List<string> existingEmails = await dbContext.Students
                .Where(s => candidateEmails.Contains(s.Email))
                .Select(s => s.Email)
                .ToListAsync();

            List<Student> newStudents = candidates
                .Where(s => !existingEmails.Contains(s.Email))
                .ToList();

            if (newStudents.Count == 0)
            {
                Console.WriteLine("All sample students already exist.");
                return;
            }

            dbContext.Students.AddRange(newStudents);
            await dbContext.SaveChangesAsync();

            foreach (Student student in newStudents)
            {
                Console.WriteLine($"Added Student: {student.FullName} (Id = {student.Id})");
            }
        }

        // 4. Enroll a student with full business-rule checks
        static async Task EnrollStudentAsync(PlatformDbContext dbContext, int studentId, int courseId)
        {
            Student? student = await dbContext.Students.FindAsync(studentId);
            if (student is null)
            {
                Console.WriteLine($"Enrollment refused: Student {studentId} was not found.");
                return;
            }

            Course? course = await dbContext.Courses.FindAsync(courseId);
            if (course is null)
            {
                Console.WriteLine($"Enrollment refused: Course {courseId} was not found.");
                return;
            }

            if (!course.IsPublished)
            {
                Console.WriteLine($"Enrollment refused: Course '{course.Title}' is not published yet.");
                return;
            }

            Enrollment? existingEnrollment = await dbContext.Enrollments.FindAsync(studentId, courseId);
            if (existingEnrollment is not null)
            {
                Console.WriteLine($"Enrollment refused: Student '{student.FullName}' is already enrolled in '{course.Title}'.");
                return;
            }

            Enrollment enrollment = new Enrollment
            {
                StudentId = studentId,
                CourseId = courseId,
                EnrollmentDate = DateTime.Now,
                Progress = 0,
                Status = EnrollmentStatus.Active,
                FinalGrade = null
            };

            dbContext.Enrollments.Add(enrollment);
            await dbContext.SaveChangesAsync();

            Console.WriteLine($"Enrolled Student {studentId} ('{student.FullName}') in Course {courseId} ('{course.Title}').");
        }

        #endregion

        #region Read

        // 5. Find a course by Id using FindAsync, then by Title using FirstOrDefaultAsync
        static async Task FindCourseAsync(PlatformDbContext dbContext, int courseId, string title)
        {
            Course? byId = await dbContext.Courses.FindAsync(courseId);
            if (byId is null)
                Console.WriteLine($"By Id ({courseId}): not found");
            else
                Console.WriteLine($"By Id ({courseId}): {byId.Title} - ${byId.Price:F2}");

            Course? byTitle = await dbContext.Courses.FirstOrDefaultAsync(c => c.Title == title);
            if (byTitle is null)
                Console.WriteLine($"By Title ('{title}'): not found");
            else
                Console.WriteLine($"By Title ('{title}'): Id = {byTitle.Id}, Level = {byTitle.Level}");
        }

        // 6. Filter courses between two prices, ordered by price descending (Title, Level, Price only)
        static async Task FilterCoursesByPriceAsync(PlatformDbContext dbContext, decimal minPrice, decimal maxPrice)
        {
            var courses = await dbContext.Courses
                .Where(c => c.Price >= minPrice && c.Price <= maxPrice)
                .OrderByDescending(c => c.Price)
                .Select(c => new { c.Title, c.Level, c.Price })
                .ToListAsync();

            if (courses.Count == 0)
            {
                Console.WriteLine($"No courses found between ${minPrice:F2} and ${maxPrice:F2}.");
                return;
            }

            foreach (var course in courses)
            {
                Console.WriteLine($"{course.Title} | {course.Level} | ${course.Price:F2}");
            }
        }

        // 7. Print direct sub-categories of a given category, then print top-level categories
        static async Task PrintCategoriesAsync(PlatformDbContext dbContext, int parentCategoryId)
        {
            var subCategories = await dbContext.Categories
                .Where(c => c.ParentCategoryId == parentCategoryId)
                .ToListAsync();

            Console.WriteLine($"Direct sub-categories of Category {parentCategoryId}:");
            if (subCategories.Count == 0)
            {
                Console.WriteLine("  (none)");
            }
            else
            {
                foreach (Category sub in subCategories)
                {
                    Console.WriteLine($"  - [{sub.Id}] {sub.Name}");
                }
            }

            var topCategories = await dbContext.Categories
                .Where(c => c.ParentCategoryId == null)
                .ToListAsync();

            Console.WriteLine("Top-level categories:");
            foreach (Category top in topCategories)
            {
                Console.WriteLine($"  - [{top.Id}] {top.Name}");
            }
        }

        // 8. Print course roster without joins: get StudentIds from Enrollments, then query Students with Contains
        static async Task PrintCourseRosterAsync(PlatformDbContext dbContext, int courseId)
        {
            Course? course = await dbContext.Courses.FindAsync(courseId);
            if (course is null)
            {
                Console.WriteLine($"Course {courseId} was not found.");
                return;
            }

            List<int> studentIds = await dbContext.Enrollments
                .Where(e => e.CourseId == courseId)
                .Select(e => e.StudentId)
                .ToListAsync();

            Console.WriteLine($"Course '{course.Title}' has {studentIds.Count} enrolled student(s):");

            if (studentIds.Count == 0)
                return;

            List<string> studentNames = await dbContext.Students
                .Where(s => studentIds.Contains(s.Id))
                .Select(s => s.FullName)
                .ToListAsync();

            foreach (string name in studentNames)
            {
                Console.WriteLine($"  - {name}");
            }
        }

        #endregion

        #region Update

        // 9. Load a course, change its price, and save
        static async Task ChangeCoursePriceAsync(PlatformDbContext dbContext, int courseId, decimal newPrice)
        {
            Course? course = await dbContext.Courses.FindAsync(courseId);
            if (course is null)
            {
                Console.WriteLine($"Course {courseId} was not found.");
                return;
            }

            decimal oldPrice = course.Price;
            course.Price = newPrice;
            await dbContext.SaveChangesAsync();

            Console.WriteLine($"Updated price for '{course.Title}': ${oldPrice:F2} -> ${course.Price:F2}");
        }

        // 10. Find enrollment by composite key and update progress (100 => Completed)
        static async Task UpdateEnrollmentProgressAsync(
            PlatformDbContext dbContext,
            int studentId,
            int courseId,
            int newProgress)
        {
            if (newProgress < 0 || newProgress > 100)
            {
                Console.WriteLine($"Invalid progress ({newProgress}). Progress must be between 0 and 100.");
                return;
            }

            Enrollment? enrollment = await dbContext.Enrollments.FindAsync(studentId, courseId);
            if (enrollment is null)
            {
                Console.WriteLine($"Enrollment for Student {studentId} in Course {courseId} was not found.");
                return;
            }

            enrollment.Progress = newProgress;
            if (newProgress == 100)
            {
                enrollment.Status = EnrollmentStatus.Completed;
            }

            await dbContext.SaveChangesAsync();
            Console.WriteLine($"Updated Enrollment (Student {studentId}, Course {courseId}): Progress = {enrollment.Progress}%, Status = {enrollment.Status}");
        }

        // 11. Set the published flag and published date
        static async Task PublishCourseAsync(PlatformDbContext dbContext, int courseId)
        {
            Course? course = await dbContext.Courses.FindAsync(courseId);
            if (course is null)
            {
                Console.WriteLine($"Course {courseId} was not found.");
                return;
            }

            if (course.IsPublished)
            {
                Console.WriteLine($"Course '{course.Title}' is already published.");
                return;
            }

            course.IsPublished = true;
            course.PublishedDate = DateTime.Now;
            await dbContext.SaveChangesAsync();

            Console.WriteLine($"Published Course '{course.Title}' on {course.PublishedDate:yyyy-MM-dd}.");
        }

        #endregion

        #region Delete

        // 12. Unenroll a student using the composite key
        static async Task UnenrollStudentAsync(PlatformDbContext dbContext, int studentId, int courseId)
        {
            Enrollment? enrollment = await dbContext.Enrollments.FindAsync(studentId, courseId);
            if (enrollment is null)
            {
                Console.WriteLine($"Enrollment for Student {studentId} in Course {courseId} was not found.");
                return;
            }

            dbContext.Enrollments.Remove(enrollment);
            await dbContext.SaveChangesAsync();

            Console.WriteLine($"Unenrolled Student {studentId} from Course {courseId}.");
        }

        // 13a. Unsafe delete: try removing a category that still has sub-categories and catch DbUpdateException
        static async Task DeleteCategoryUnsafeAsync(PlatformDbContext dbContext, int categoryId)
        {
            Category? category = await dbContext.Categories.FindAsync(categoryId);
            if (category is null)
            {
                Console.WriteLine($"Category {categoryId} was not found.");
                return;
            }

            try
            {
                dbContext.Categories.Remove(category);
                await dbContext.SaveChangesAsync();
                Console.WriteLine($"Deleted Category '{category.Name}'.");
            }
            catch (DbUpdateException ex)
            {
                Console.WriteLine($"DbUpdateException caught while deleting Category '{category.Name}':");
                Console.WriteLine($"  {ex.InnerException?.Message ?? ex.Message}");

                // Reset entity state so the failed delete is not re-attempted on later SaveChangesAsync calls
                dbContext.Entry(category).State = EntityState.Unchanged;
            }
        }

        // 13b. Safe delete: check for sub-categories before deleting
        static async Task DeleteCategorySafeAsync(PlatformDbContext dbContext, int categoryId)
        {
            Category? category = await dbContext.Categories.FindAsync(categoryId);
            if (category is null)
            {
                Console.WriteLine($"Category {categoryId} was not found.");
                return;
            }

            bool hasSubCategories = await dbContext.Categories.AnyAsync(c => c.ParentCategoryId == categoryId);
            if (hasSubCategories)
            {
                Console.WriteLine($"Safe check: Cannot delete Category '{category.Name}' because it still has sub-categories.");
                return;
            }

            bool hasCourses = await dbContext.Courses.AnyAsync(c => c.CategoryId == categoryId);
            if (hasCourses)
            {
                Console.WriteLine($"Safe check: Cannot delete Category '{category.Name}' because it still has courses.");
                return;
            }

            dbContext.Categories.Remove(category);
            await dbContext.SaveChangesAsync();
            Console.WriteLine($"Safely deleted Category '{category.Name}'.");
        }

        // 14. Delete a course that has enrollments and print enrollment counts before and after
        static async Task DeleteCourseWithEnrollmentsAsync(PlatformDbContext dbContext, int courseId)
        {
            Course? course = await dbContext.Courses.FindAsync(courseId);
            if (course is null)
            {
                Console.WriteLine($"Course {courseId} was not found.");
                return;
            }

            int enrollmentsBefore = await dbContext.Enrollments.CountAsync(e => e.CourseId == courseId);
            Console.WriteLine($"Enrollments for '{course.Title}' before delete: {enrollmentsBefore}");

            dbContext.Courses.Remove(course);
            await dbContext.SaveChangesAsync();

            // Why the enrollments were removed:
            // In EnrollmentConfiguration, the relationship Course -> Enrollment is configured
            // with DeleteBehavior.Cascade (ON DELETE CASCADE in SQL Server). When the parent
            // Course row is deleted, SQL Server automatically deletes all child Enrollment rows
            // referencing that CourseId.
            int enrollmentsAfter = await dbContext.Enrollments.CountAsync(e => e.CourseId == courseId);
            Console.WriteLine($"Deleted Course '{course.Title}'. Enrollments after delete: {enrollmentsAfter}");
        }

        #endregion
    }
}
