using System;
using System.Collections.Generic;

namespace VocabCoursework.Models
{
    public partial class Class : ISoftDeletable
    {
        public int Id { get; set; }

        public string ClassName { get; set; } = null!;

        public string? Description { get; set; }

        public string? TeacherId { get; set; }

        public bool IsDeleted { get; set; } = false;
        public DateTime? DeletedAt { get; set; }

        // Danh sách học sinh trong lớp
        public virtual ICollection<AspNetUser> AspNetUsers { get; set; } = new List<AspNetUser>();

        // Giáo viên chủ nhiệm
        public virtual AspNetUser? Teacher { get; set; }

        // Quan hệ nhiều-nhiều với StudySet (thông qua bảng trung gian)
        public virtual ICollection<ClassStudySet> ClassStudySets { get; set; } = new List<ClassStudySet>();

        // ĐÃ XÓA: public virtual ICollection<StudySet> StudySets ... (Gây lỗi)
    }
}