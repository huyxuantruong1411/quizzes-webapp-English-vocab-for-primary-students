using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Identity; // << THÊM MỚI

namespace VocabCoursework.Models;

// SỬA: Kế thừa từ IdentityUser<string> (string là kiểu của khóa chính Id)
public partial class AspNetUser : IdentityUser<string>
{
    // CÁC THUỘC TÍNH DƯỚI ĐÂY ĐÃ BỊ XÓA BỎ VÌ ĐÃ CÓ TRONG IdentityUser
    // public string Id { get; set; } = null!;
    // public string? UserName { get; set; }
    // public string? NormalizedUserName { get; set; }
    // public string? Email { get; set; }
    // public string? NormalizedEmail { get; set; }
    // public bool EmailConfirmed { get; set; }
    // public string? PasswordHash { get; set; }
    // public string? SecurityStamp { get; set; }
    // public string? ConcurrencyStamp { get; set; }
    // public string? PhoneNumber { get; set; }
    // public bool PhoneNumberConfirmed { get; set; }
    // public bool TwoFactorEnabled { get; set; }
    // public DateTimeOffset? LockoutEnd { get; set; }
    // public bool LockoutEnabled { get; set; }
    // public int AccessFailedCount { get; set; }

    // CÁC THUỘC TÍNH TÙY CHỈNH (CUSTOM) SẼ ĐƯỢC GIỮ LẠI
    public string? FullName { get; set; }

    public int? ClassId { get; set; }

    public bool ForcePasswordChange { get; set; }

    // CÁC NAVIGATION PROPERTIES (QUAN HỆ) VẪN GIỮ NGUYÊN
    public virtual Class? Class { get; set; }

    public virtual ICollection<Class> Classes { get; set; } = new List<Class>();

    public virtual ICollection<FlashcardMastery> FlashcardMasteries { get; set; } = new List<FlashcardMastery>();

    public virtual ICollection<StudentProgress> StudentProgresses { get; set; } = new List<StudentProgress>();

    public virtual ICollection<StudySet> StudySets { get; set; } = new List<StudySet>();

    // XÓA: Bỏ quan hệ Roles, IdentityDbContext sẽ tự xử lý
    // public virtual ICollection<AspNetRole> Roles { get; set; } = new List<AspNetRole>();
}
