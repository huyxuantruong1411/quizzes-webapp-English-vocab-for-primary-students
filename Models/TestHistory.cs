using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace VocabCoursework.Models
{
    public class TestHistory : BaseEntity
    {
        public string StudentId { get; set; } = null!;
        public int StudySetId { get; set; }
        public int Score { get; set; }
        public int TotalQuestions { get; set; }
        public double TimeTaken { get; set; } // THÊM: Thời gian làm bài (giây)
        public DateTime TestDate { get; set; } = DateTime.UtcNow;
        public string? WrongTerms { get; set; }

        [ForeignKey("StudentId")]
        public virtual AspNetUser Student { get; set; } = null!;

        [ForeignKey("StudySetId")]
        public virtual StudySet StudySet { get; set; } = null!;
    }
}