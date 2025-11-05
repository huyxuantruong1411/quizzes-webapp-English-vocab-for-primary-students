using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VocabCoursework.Models;
using VocabCoursework.Models.ViewModels;
using System.Security.Claims;

namespace VocabCoursework.Services
{
    public class TeacherService : ITeacherService
    {
        private readonly VocabularyDBContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly UserManager<AspNetUser> _userManager;

        public TeacherService(VocabularyDBContext context, IHttpContextAccessor httpContextAccessor, UserManager<AspNetUser> userManager)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _userManager = userManager;
        }

        // SỬA: Thêm ? và kiểm tra HttpContext
        public string? GetCurrentTeacherId()
        {
            return _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        public async Task<bool> VerifyStudySetOwnerAsync(int studySetId, string teacherId)
        {
            var set = await _context.StudySets.FindAsync(studySetId);
            return set != null && set.CreatorId == teacherId;
        }

        // Dashboard & Classes (UC-GV-04)
        public async Task<IEnumerable<Class>> GetMyClassesAsync(string teacherId)
        {
            return await _context.Classes
                .Where(c => c.TeacherId == teacherId)
                .Include(c => c.AspNetUsers) // Include học sinh để đếm
                .ToListAsync();
        }

        public async Task<IEnumerable<StudySet>> GetMyStudySetsAsync(string teacherId)
        {
            return await _context.StudySets
                .Where(s => s.CreatorId == teacherId)
                .Include(s => s.Flashcards) // Include flashcards để đếm
                .ToListAsync();
        }

        // StudySets (UC-GV-02)
        // SỬA: Thêm ?
        public async Task<StudySet?> GetStudySetByIdAsync(int id, string teacherId)
        {
            return await _context.StudySets
                .FirstOrDefaultAsync(s => s.Id == id && s.CreatorId == teacherId);
        }

        public async Task CreateStudySetAsync(StudySet studySet, string teacherId)
        {
            studySet.CreatorId = teacherId;
            _context.StudySets.Add(studySet);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateStudySetAsync(StudySet studySet, string teacherId)
        {
            // Dùng lại hàm đã sửa
            var existingSet = await GetStudySetByIdAsync(studySet.Id, teacherId);
            if (existingSet != null)
            {
                existingSet.Title = studySet.Title;
                _context.StudySets.Update(existingSet);
                await _context.SaveChangesAsync();
            }
        }

        public async Task DeleteStudySetAsync(int id, string teacherId)
        {
            var studySet = await GetStudySetByIdAsync(id, teacherId);
            if (studySet != null)
            {
                _context.StudySets.Remove(studySet);
                await _context.SaveChangesAsync();
            }
        }

        // Flashcards (UC-GV-03)
        public async Task<IEnumerable<Flashcard>> GetFlashcardsForSetAsync(int studySetId, string teacherId)
        {
            if (!await VerifyStudySetOwnerAsync(studySetId, teacherId))
            {
                return new List<Flashcard>();
            }
            return await _context.Flashcards
                .Where(f => f.StudySetId == studySetId)
                .ToListAsync();
        }

        // SỬA: Thêm ?
        public async Task<Flashcard?> GetFlashcardByIdAsync(int id)
        {
            return await _context.Flashcards.FindAsync(id);
        }

        public async Task CreateFlashcardAsync(Flashcard flashcard)
        {
            _context.Flashcards.Add(flashcard);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateFlashcardAsync(Flashcard flashcard)
        {
            _context.Flashcards.Update(flashcard);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteFlashcardAsync(int id)
        {
            var flashcard = await GetFlashcardByIdAsync(id); // Dùng lại hàm đã sửa
            if (flashcard != null)
            {
                _context.Flashcards.Remove(flashcard);
                await _context.SaveChangesAsync();
            }
        }

        // Progress (UC-GV-05)
        // SỬA: Thêm ?
        public async Task<Class?> GetClassDetailsAsync(int classId, string teacherId)
        {
            return await _context.Classes
                .Where(c => c.Id == classId && c.TeacherId == teacherId)
                .Include(c => c.AspNetUsers)
                .ThenInclude(s => s.StudentProgresses)
                .ThenInclude(p => p.StudySet)
                .FirstOrDefaultAsync();
        }

        public async Task<object> GetStudentProgressChartDataAsync(string studentId, int classId)
        {
            var classInfo = await _context.Classes.FindAsync(classId);

            // SỬA: Thêm kiểm tra null
            if (classInfo == null)
            {
                return new { labels = new string[0], data = new int[0] };
            }

            var studySets = await _context.StudySets
                .Where(s => s.CreatorId == classInfo.TeacherId)
                .Select(s => s.Id)
                .ToListAsync();

            var masteryData = await _context.FlashcardMasteries
                .Where(fm => fm.StudentId == studentId && studySets.Contains(fm.Flashcard.StudySetId))
                .GroupBy(fm => fm.MasteryState)
                .Select(g => new { State = g.Key, Count = g.Count() })
                .ToListAsync();

            var unseenCount = await _context.Flashcards
                .Where(f => studySets.Contains(f.StudySetId))
                .CountAsync() - masteryData.Sum(d => d.Count);

            return new
            {
                labels = new[] { "Mastered", "Learning", "Unseen" },
                data = new[] {
                    masteryData.FirstOrDefault(d => d.State == 2)?.Count ?? 0,
                    masteryData.FirstOrDefault(d => d.State == 1)?.Count ?? 0,
                    (masteryData.FirstOrDefault(d => d.State == 0)?.Count ?? 0) + unseenCount
                }
            };
        }
    }
}