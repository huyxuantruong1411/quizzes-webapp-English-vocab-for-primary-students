namespace VocabCoursework.Models.ViewModels
{
    public class ExamViewModel
    {
        public List<ExamQuestionViewModel> Questions { get; set; } = new();
    }

    public class ExamQuestionViewModel
    {
        public int Id { get; set; }
        public int FlashcardId { get; set; }
        public string QuestionText { get; set; } = string.Empty;
        public string CorrectAnswer { get; set; } = string.Empty;

        // Types: "MultipleChoice", "Written", "TrueFalse", "Matching"
        public string QuestionType { get; set; } = "MultipleChoice";

        // --- Dùng cho Multiple Choice ---
        public List<string>? Options { get; set; }

        // --- Dùng cho True/False ---
        // Term được hiển thị để người dùng check xem có khớp với Definition (QuestionText) không
        public string? DisplayedTerm { get; set; }

        // --- Dùng cho Matching ---
        // Matching là một câu hỏi gộp, chứa nhiều cặp con
        public List<MatchingSubQuestion>? MatchingPairs { get; set; }
    }

    public class MatchingSubQuestion
    {
        public int FlashcardId { get; set; }
        public string Term { get; set; } = string.Empty;
        public string Definition { get; set; } = string.Empty;
    }
}