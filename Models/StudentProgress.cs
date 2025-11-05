using System;
using System.Collections.Generic;

namespace VocabCoursework.Models;

public partial class StudentProgress
{
    public int Id { get; set; }

    public string StudentId { get; set; } = null!;

    public int StudySetId { get; set; }

    public double MasteryPercentage { get; set; }

    public DateTime LastStudied { get; set; }

    public int? LastTestScore { get; set; }

    public virtual AspNetUser Student { get; set; } = null!;

    public virtual StudySet StudySet { get; set; } = null!;
}
