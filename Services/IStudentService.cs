using VocabCoursework.Models;
using VocabCoursework.Models.ViewModels;

namespace VocabCoursework.Services
{
    public interface IStudentService
    {
        string? GetCurrentStudentId();
        Task<AspNetUser?> GetStudentWithClassAsync(string studentId);

        // UC-HS-02 & UC-HS-05: Dashboard & Progress
        Task<IEnumerable<StudentProgress>> GetMyProgressAsync(string studentId);

        // UC-HS-03: Learn (Flashcard Mode)
        Task<List<Flashcard>> GetLearnSessionAsync(int studySetId, string studentId);
        Task RecordLearnAnswerAsync(string studentId, int flashcardId, bool isCorrect);

        // UC-HS-04: Test (Multiple Choice)
        Task<List<MultipleChoiceQuestionViewModel>> GetMultipleChoiceTestAsync(int studySetId, string mode);

        // UC-HS-04: Test (Match Game)
        Task<List<MatchGameItemViewModel>> GetMatchGameAsync(int studySetId, int pairCount = 6);

        // Logic nền
        Task RecalculateStudySetProgressAsync(string studentId, int studySetId);
    }
}