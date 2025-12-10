using System;
using System.Collections.Generic;

namespace VocabCoursework.Models;

public partial class FlashcardMastery
{
    public int Id { get; set; }
    public string StudentId { get; set; } = null!;
    public int FlashcardId { get; set; }
    public int MasteryState { get; set; } = 0; // 0: New, 1: Learning, 2: Mastered
    public int CorrectStreak { get; set; } = 0;
    public int MissedCount { get; set; } // Tổng số lần sai
    public int WrongCount { get; set; } = 0; // Số lần sai trong phiên hiện tại (reset khi đúng)
    public DateTime LastReviewed { get; set; } = DateTime.UtcNow;

    public virtual Flashcard Flashcard { get; set; } = null!;
    public virtual AspNetUser Student { get; set; } = null!;
}