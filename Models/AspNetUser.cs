using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Identity;

namespace VocabCoursework.Models
{
    public partial class AspNetUser : IdentityUser<string>, ISoftDeletable
    {
        public string? FullName { get; set; }

        public int? ClassId { get; set; }

        public bool ForcePasswordChange { get; set; }

        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        // Lớp mà học sinh này thuộc về (Nếu là Student)
        public virtual Class? Class { get; set; }

        // Các lớp mà giáo viên này dạy (Nếu là Teacher - Đã map trong DbContext)
        public virtual ICollection<Class> Classes { get; set; } = new List<Class>();

        // Các bộ từ vựng giáo viên này tạo (Map với StudySet.Creator)
        public virtual ICollection<StudySet> StudySets { get; set; } = new List<StudySet>();

        public virtual ICollection<FlashcardMastery> FlashcardMasteries { get; set; } = new List<FlashcardMastery>();

        public virtual ICollection<StudentProgress> StudentProgresses { get; set; } = new List<StudentProgress>();
    }
}