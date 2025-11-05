using System;
using System.Collections.Generic;

namespace VocabCoursework.Models;

public partial class Class
{
    public int Id { get; set; }

    public string ClassName { get; set; } = null!;

    public string? Description { get; set; }

    public string? TeacherId { get; set; }

    public virtual ICollection<AspNetUser> AspNetUsers { get; set; } = new List<AspNetUser>();

    public virtual AspNetUser? Teacher { get; set; }
}
