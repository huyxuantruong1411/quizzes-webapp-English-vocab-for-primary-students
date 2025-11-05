using VocabCoursework.Models;
using VocabCoursework.Models.ViewModels;

namespace VocabCoursework.Services
{
    public interface ITeacherService
    {
        // Lấy ID của Teacher đang đăng nhập
        string? GetCurrentTeacherId(); // SỬA: Thêm ?

        // Dashboard
        Task<IEnumerable<Class>> GetMyClassesAsync(string teacherId);
        Task<IEnumerable<StudySet>> GetMyStudySetsAsync(string teacherId);

        // StudySets (UC-GV-02)
        Task<StudySet?> GetStudySetByIdAsync(int id, string teacherId); // SỬA: Thêm ?
        Task CreateStudySetAsync(StudySet studySet, string teacherId);
        Task UpdateStudySetAsync(StudySet studySet, string teacherId);
        Task DeleteStudySetAsync(int id, string teacherId);

        // Flashcards (UC-GV-03)
        Task<IEnumerable<Flashcard>> GetFlashcardsForSetAsync(int studySetId, string teacherId);
        Task<Flashcard?> GetFlashcardByIdAsync(int id); // SỬA: Thêm ?
        Task CreateFlashcardAsync(Flashcard flashcard);
        Task UpdateFlashcardAsync(Flashcard flashcard);
        Task DeleteFlashcardAsync(int id);
        Task<bool> VerifyStudySetOwnerAsync(int studySetId, string teacherId);

        // Progress (UC-GV-05)
        Task<Class?> GetClassDetailsAsync(int classId, string teacherId); // SỬA: Thêm ?
        Task<object> GetStudentProgressChartDataAsync(string studentId, int classId);
    }
}