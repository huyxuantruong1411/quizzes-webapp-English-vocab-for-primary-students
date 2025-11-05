using System;
using System.Collections.Generic;

namespace VocabCoursework.Models;

public partial class FlashcardMastery
{
    public int Id { get; set; }

    public string StudentId { get; set; } = null!;

    public int FlashcardId { get; set; }

    public int MasteryState { get; set; }

    public int CorrectStreak { get; set; }

    public DateTime LastReviewed { get; set; }

    public virtual Flashcard Flashcard { get; set; } = null!;

    public virtual AspNetUser Student { get; set; } = null!;
}
