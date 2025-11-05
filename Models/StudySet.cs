using System;
using System.Collections.Generic;

namespace VocabCoursework.Models;

public partial class StudySet
{
    public int Id { get; set; }

    public string Title { get; set; } = null!;

    public string CreatorId { get; set; } = null!;

    public virtual AspNetUser Creator { get; set; } = null!;

    public virtual ICollection<Flashcard> Flashcards { get; set; } = new List<Flashcard>();

    public virtual ICollection<StudentProgress> StudentProgresses { get; set; } = new List<StudentProgress>();
}
