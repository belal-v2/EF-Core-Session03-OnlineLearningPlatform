namespace OnlineLearningPlatform.Models
{
    internal class Instructor
    {
        public int Id { get; set; }
        public string FullName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? Bio { get; set; }
        public DateTime JoinedDate { get; set; }

        public ICollection<Course> Courses { get; set; } = new HashSet<Course>();
    }
}
