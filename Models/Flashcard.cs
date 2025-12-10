using System;
using System.Collections.Generic;

namespace VocabCoursework.Models;

public partial class Flashcard : ISoftDeletable
{
    public int Id { get; set; }

    public string Term { get; set; } = null!;

    public string Definition { get; set; } = null!;

    public int StudySetId { get; set; }

    // Soft Delete properties
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<FlashcardMastery> FlashcardMasteries { get; set; } = new List<FlashcardMastery>();

    public virtual StudySet StudySet { get; set; } = null!;
}
