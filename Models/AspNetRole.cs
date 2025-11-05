using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Identity; // << THÊM MỚI

namespace VocabCoursework.Models;

// SỬA: Kế thừa từ IdentityRole<string>
public partial class AspNetRole : IdentityRole<string>
{
    // CÁC THUỘC TÍNH DƯỚI ĐÂY ĐÃ BỊ XÓA BỎ VÌ ĐÃ CÓ TRONG IdentityRole
    // public string Id { get; set; } = null!;
    // public string? Name { get; set; }
    // public string? NormalizedName { get; set; }
    // public string? ConcurrencyStamp { get; set; }

    // XÓA: Bỏ quan hệ Users, IdentityDbContext sẽ tự xử lý
    // public virtual ICollection<AspNetUser> Users { get; set; } = new List<AspNetUser>();
}
