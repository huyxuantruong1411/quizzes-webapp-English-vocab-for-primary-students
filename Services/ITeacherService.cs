using VocabCoursework.Models;
using VocabCoursework.Models.ViewModels;

namespace VocabCoursework.Services
{
    public interface ITeacherService
    {
        string? GetCurrentTeacherId();

        Task<IEnumerable<Class>> GetMyClassesAsync(string teacherId);
        Task<IEnumerable<StudySet>> GetMyStudySetsAsync(string teacherId);

        Task<StudySet?> GetStudySetByIdAsync(int id, string teacherId);
        Task CreateStudySetAsync(StudySet studySet, string teacherId);
        Task UpdateStudySetAsync(StudySet studySet, string teacherId);
        Task DeleteStudySetAsync(int id, string teacherId);

        // Flashcards
        Task<IEnumerable<Flashcard>> GetFlashcardsForSetAsync(int studySetId, string teacherId);
        Task<Flashcard?> GetFlashcardByIdAsync(int id);
        Task CreateFlashcardAsync(Flashcard flashcard);
        Task UpdateFlashcardAsync(Flashcard flashcard);
        Task DeleteFlashcardAsync(int id);
        Task<bool> VerifyStudySetOwnerAsync(int studySetId, string teacherId);

        // Autocomplete
        Task<List<string>> SearchTermsAsync(string query);
        Task<List<string>> GetDefinitionsForTermAsync(string term);

        // Progress & Analytics
        Task<Class?> GetClassDetailsAsync(int classId, string teacherId);
        Task<ClassAnalyticsViewModel> GetClassAnalyticsAsync(int classId, int? studySetId);
        Task<object> GetStudentProgressChartDataAsync(string studentId, int classId);
        Task<object> GetStudentProgressChartDataForSetAsync(string studentId, int studySetId);
        Task<List<int>> GetAssignedClassIdsAsync(int studySetId);
        Task UpdateStudySetAssignmentsAsync(int studySetId, List<int> classIds);
        Task<List<object>> GetMostMissedTermsAsync(int studySetId);
        Task<List<FlashcardImportPreview>> ParseFlashcardsAsync(Stream fileStream, string fileName, int studySetId);
        Task<List<FlashcardImportPreview>> ValidateImportFlashcardsAsync(List<FlashcardImportPreview> flashcards, int studySetId);
    }
}