namespace VocabCoursework.Models.ViewModels
{
    public class TermPerformanceViewModel
    {
        public int FlashcardId { get; set; }
        public string Term { get; set; } = string.Empty;
        public string Definition { get; set; } = string.Empty;
        public int MissedCount { get; set; }
        public int MasteryState { get; set; } // 0: New, 1: Learning, 2: Mastered
    }
}