using System;
using System.Collections.Generic;

namespace VocabCoursework.Models
{
    public partial class StudySet : ISoftDeletable
    {
        public int Id { get; set; }

        public string Title { get; set; } = null!;

        public string CreatorId { get; set; } = null!;

        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        public virtual AspNetUser Creator { get; set; } = null!;
        public virtual ICollection<Flashcard> Flashcards { get; set; } = new List<Flashcard>();

        public virtual ICollection<StudentProgress> StudentProgresses { get; set; } = new List<StudentProgress>();

        // Quan hệ nhiều-nhiều với Class (thông qua bảng trung gian)
        public virtual ICollection<ClassStudySet> ClassStudySets { get; set; } = new List<ClassStudySet>();

        // ĐÃ XÓA: public virtual ICollection<Class> Classes ... (Gây lỗi)
    }
}