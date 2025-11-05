namespace VocabCoursework.Models.ViewModels
{
    using System.Collections.Generic;
    using System.ComponentModel.DataAnnotations;

    public class ClassViewModel
    {
        public int Id { get; set; }

        [Required]
        public string ClassName { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty; 

        public string TeacherId { get; set; } = string.Empty;

        public List<string> SelectedStudentIds { get; set; } = new List<string>();

        public string TeacherName { get; set; } = string.Empty;
        public int StudentCount { get; set; }
    }
}