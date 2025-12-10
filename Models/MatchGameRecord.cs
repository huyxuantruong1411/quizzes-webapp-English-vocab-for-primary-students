using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VocabCoursework.Models
{
    public class MatchGameRecord
    {
        [Key]
        public int Id { get; set; }
        public string StudentId { get; set; } = null!;
        public int StudySetId { get; set; }
        public double TimeTaken { get; set; } // Giây
        public int DifficultyLevel { get; set; } // 6, 8, 10
        public DateTime PlayedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("StudentId")]
        public virtual AspNetUser Student { get; set; } = null!;

        [ForeignKey("StudySetId")]
        public virtual StudySet StudySet { get; set; } = null!;
    }
}