using VocabCoursework.Areas.Student.Controllers;
using VocabCoursework.Models;
using VocabCoursework.Models.ViewModels;

namespace VocabCoursework.Services
{
    public interface IStudentService
    {
        string? GetCurrentStudentId();
        Task<AspNetUser?> GetStudentWithClassAsync(string studentId);

        // Dashboard & Progress
        Task<IEnumerable<StudentProgress>> GetMyProgressAsync(string studentId);
        Task UpdateLastStudiedAsync(string studentId, int studySetId);

        // Learn Mode
        Task<List<Flashcard>> GetLearnSessionAsync(int studySetId, string studentId);
        Task RecordLearnAnswerAsync(string studentId, int flashcardId, bool isCorrect);

        // Test Mode
        Task<List<MultipleChoiceQuestionViewModel>> GetMultipleChoiceTestAsync(int studySetId, string mode);
        Task<List<MatchGameItemViewModel>> GetMatchGameAsync(int studySetId, int pairCount = 6);

        // Exam Mode
        Task<ExamViewModel> GetExamQuestionsAsync(int studySetId, int questionCount, List<string> questionTypes);
        Task<int> GetFlashcardCountAsync(int studySetId);

        Task ProcessExamResultAsync(string studentId, int studySetId, List<ExamQuestionResult> results);
        Task SaveTestResultAsync(string studentId, int studySetId, int score, int totalQuestions, double timeTaken, List<string> wrongTerms);
        Task RecalculateStudySetProgressAsync(string studentId, int studySetId);
        Task SaveMatchRecordAsync(string studentId, int studySetId, double timeTaken, int difficulty);
        Task<MatchLeaderboardViewModel> GetMatchLeaderboardAsync(string studentId, int studySetId, int difficulty);

        // --- NEW: Analytics ---
        Task<List<TermPerformanceViewModel>> GetTopMissedTermsAsync(string studentId, int studySetId);
    }
}