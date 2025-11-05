using System.ComponentModel.DataAnnotations;
namespace VocabCoursework.Models.ViewModels
{
    public class StudySetViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Title is required")]
        [StringLength(150, MinimumLength = 1, ErrorMessage = "Title must be between 1 and 150 characters.")]
        public string Title { get; set; } = string.Empty;
    }
}