using System.ComponentModel.DataAnnotations;

namespace VocabCoursework.Models.ViewModels
{
    public class FlashcardViewModel
    {
        public int Id { get; set; }

        [Required]
        public int StudySetId { get; set; }

        [Required(ErrorMessage = "Term is required.")]
        [StringLength(255)]
        public string Term { get; set; } = string.Empty;

        [Required(ErrorMessage = "Definition is required.")]
        [StringLength(500)]
        public string Definition { get; set; } = string.Empty;
    }
}