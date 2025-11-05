namespace VocabCoursework.Models.ViewModels
{
    // ViewModel cho Game Trắc Nghiệm (UC-HS-04)
    public class MultipleChoiceQuestionViewModel
    {
        public int QuestionFlashcardId { get; set; }
        public string QuestionText { get; set; } = string.Empty;
        public string CorrectAnswer { get; set; } = string.Empty;
        public List<string> Options { get; set; } = new List<string>();
    }
}