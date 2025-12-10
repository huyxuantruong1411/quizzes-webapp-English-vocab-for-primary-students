using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VocabCoursework.Models;
using VocabCoursework.Models.ViewModels;
using System.Security.Claims;
using VocabCoursework.Services;

namespace VocabCoursework.Services
{
    public class TeacherService : ITeacherService
    {
        private readonly VocabularyDBContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public TeacherService(VocabularyDBContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public string? GetCurrentTeacherId() => _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

        public async Task<bool> VerifyStudySetOwnerAsync(int studySetId, string teacherId)
        {
            return await _context.StudySets.AnyAsync(s => s.Id == studySetId && s.CreatorId == teacherId && !s.IsDeleted);
        }

        public async Task<IEnumerable<Class>> GetMyClassesAsync(string teacherId)
        {
            return await _context.Classes
                .Where(c => c.TeacherId == teacherId && !c.IsDeleted)
                .Include(c => c.AspNetUsers.Where(u => !u.IsDeleted))
                .ToListAsync();
        }

        public async Task<IEnumerable<StudySet>> GetMyStudySetsAsync(string teacherId)
        {
            return await _context.StudySets
                .Where(s => s.CreatorId == teacherId && !s.IsDeleted)
                .Include(s => s.Flashcards.Where(f => !f.IsDeleted))
                .Include(s => s.ClassStudySets)
                    .ThenInclude(cs => cs.Class)
                .ToListAsync();
        }

        public async Task<StudySet?> GetStudySetByIdAsync(int id, string teacherId)
        {
            return await _context.StudySets
                .Include(s => s.Flashcards.Where(f => !f.IsDeleted))
                .FirstOrDefaultAsync(s => s.Id == id && s.CreatorId == teacherId && !s.IsDeleted);
        }

        public async Task CreateStudySetAsync(StudySet studySet, string teacherId)
        {
            studySet.CreatorId = teacherId;
            _context.StudySets.Add(studySet);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateStudySetAsync(StudySet studySet, string teacherId)
        {
            var existing = await _context.StudySets.FirstOrDefaultAsync(s => s.Id == studySet.Id && s.CreatorId == teacherId);
            if (existing != null)
            {
                existing.Title = studySet.Title;
                await _context.SaveChangesAsync();
            }
        }

        public async Task DeleteStudySetAsync(int id, string teacherId)
        {
            var set = await _context.StudySets.FirstOrDefaultAsync(s => s.Id == id && s.CreatorId == teacherId);
            if (set != null)
            {
                set.IsDeleted = true;
                set.DeletedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<IEnumerable<Flashcard>> GetFlashcardsForSetAsync(int studySetId, string teacherId) =>
            await _context.Flashcards.Where(f => f.StudySetId == studySetId && !f.IsDeleted).ToListAsync();

        public async Task<Flashcard?> GetFlashcardByIdAsync(int id) => await _context.Flashcards.FindAsync(id);

        public async Task CreateFlashcardAsync(Flashcard flashcard) { _context.Flashcards.Add(flashcard); await _context.SaveChangesAsync(); }

        public async Task UpdateFlashcardAsync(Flashcard flashcard) { _context.Flashcards.Update(flashcard); await _context.SaveChangesAsync(); }

        public async Task DeleteFlashcardAsync(int id)
        {
            var f = await _context.Flashcards.FindAsync(id);
            if (f != null) { f.IsDeleted = true; await _context.SaveChangesAsync(); }
        }

        public async Task<List<int>> GetAssignedClassIdsAsync(int studySetId)
        {
            return await _context.ClassStudySets
                .Where(cs => cs.StudySetId == studySetId)
                .Select(cs => cs.ClassId)
                .ToListAsync();
        }

        public async Task UpdateStudySetAssignmentsAsync(int studySetId, List<int> classIds)
        {
            var oldAssigns = await _context.ClassStudySets.Where(cs => cs.StudySetId == studySetId).ToListAsync();
            _context.ClassStudySets.RemoveRange(oldAssigns);

            foreach (var classId in classIds)
            {
                _context.ClassStudySets.Add(new ClassStudySet { ClassId = classId, StudySetId = studySetId });
            }
            await _context.SaveChangesAsync();
        }

        public async Task<Class?> GetClassDetailsAsync(int classId, string teacherId)
        {
            return await _context.Classes
                .Where(c => c.Id == classId && c.TeacherId == teacherId && !c.IsDeleted)
                .Include(c => c.ClassStudySets)
                    .ThenInclude(cs => cs.StudySet)
                .Include(c => c.AspNetUsers.Where(u => !u.IsDeleted))
                    .ThenInclude(u => u.StudentProgresses)
                    .ThenInclude(p => p.StudySet)
                .FirstOrDefaultAsync();
        }

        public async Task<ClassAnalyticsViewModel> GetClassAnalyticsAsync(int classId, int? studySetId)
        {
            var model = new ClassAnalyticsViewModel();
            var classInfo = await _context.Classes.Include(c => c.AspNetUsers).FirstOrDefaultAsync(c => c.Id == classId);
            if (classInfo == null) return model;

            var studentIds = classInfo.AspNetUsers.Where(u => !u.IsDeleted).Select(u => u.Id).ToList();
            model.TotalStudents = studentIds.Count;

            IQueryable<StudentProgress> progressQuery = _context.StudentProgresses
                .Where(p => studentIds.Contains(p.StudentId));

            if (studySetId.HasValue && studySetId.Value > 0)
            {
                progressQuery = progressQuery.Where(p => p.StudySetId == studySetId.Value);
            }
            else
            {
                var assignedSets = await _context.ClassStudySets.Where(cs => cs.ClassId == classId).Select(cs => cs.StudySetId).ToListAsync();
                progressQuery = progressQuery.Where(p => assignedSets.Contains(p.StudySetId));
            }

            var progressList = await progressQuery.ToListAsync();

            if (progressList.Any())
            {
                var studentStats = progressList.GroupBy(p => p.StudentId)
                    .Select(g => new {
                        StudentId = g.Key,
                        AvgMastery = g.Average(x => x.MasteryPercentage),
                        LastActive = g.Max(x => x.LastStudied)
                    }).ToList();

                // FIX: Sửa lỗi chính tả AverageAverageMastery -> AverageMastery
                model.AverageMastery = Math.Round(studentStats.Average(s => s.AvgMastery), 1);

                var sevenDaysAgo = DateTime.UtcNow.AddDays(-7);
                model.ActiveStudents = studentStats.Count(s => s.LastActive >= sevenDaysAgo);

                model.CountLow = studentStats.Count(s => s.AvgMastery < 50);
                model.CountMedium = studentStats.Count(s => s.AvgMastery >= 50 && s.AvgMastery < 80);
                model.CountHigh = studentStats.Count(s => s.AvgMastery >= 80);
            }

            IQueryable<FlashcardMastery> masteryQuery = _context.FlashcardMasteries
                .Include(m => m.Flashcard)
                .Where(m => studentIds.Contains(m.StudentId) && m.MissedCount > 0);

            if (studySetId.HasValue && studySetId.Value > 0)
            {
                masteryQuery = masteryQuery.Where(m => m.Flashcard.StudySetId == studySetId.Value);
            }
            else
            {
                var assignedSets = await _context.ClassStudySets.Where(cs => cs.ClassId == classId).Select(cs => cs.StudySetId).ToListAsync();
                masteryQuery = masteryQuery.Where(m => assignedSets.Contains(m.Flashcard.StudySetId));
            }

            model.TopWeakTerms = await masteryQuery
                .GroupBy(m => new { m.Flashcard.Term, m.Flashcard.Definition })
                .Select(g => new TermStat
                {
                    Term = g.Key.Term,
                    Definition = g.Key.Definition,
                    TotalMissed = g.Sum(x => x.MissedCount)
                })
                .OrderByDescending(x => x.TotalMissed)
                .Take(10)
                .ToListAsync();

            return model;
        }

        public async Task<object> GetStudentProgressChartDataAsync(string studentId, int classId)
        {
            var studySetIds = await _context.ClassStudySets
                .Where(cs => cs.ClassId == classId).Select(cs => cs.StudySetId).ToListAsync();

            var masteryData = await _context.FlashcardMasteries
                .Where(m => m.StudentId == studentId && studySetIds.Contains(m.Flashcard.StudySetId))
                .GroupBy(m => m.MasteryState)
                .Select(g => new { State = g.Key, Count = g.Count() }).ToListAsync();

            var totalCards = await _context.Flashcards.CountAsync(f => studySetIds.Contains(f.StudySetId) && !f.IsDeleted);
            var mastered = masteryData.FirstOrDefault(x => x.State == 2)?.Count ?? 0;
            var learning = masteryData.FirstOrDefault(x => x.State == 1)?.Count ?? 0;
            var unseen = totalCards - mastered - learning;
            return new { labels = new[] { "Mastered", "Learning", "Not Started" }, data = new[] { mastered, learning, Math.Max(0, unseen) } };
        }

        public async Task<object> GetStudentProgressChartDataForSetAsync(string studentId, int studySetId)
        {
            var masteryData = await _context.FlashcardMasteries
               .Where(m => m.StudentId == studentId && m.Flashcard.StudySetId == studySetId)
               .GroupBy(m => m.MasteryState)
               .Select(g => new { State = g.Key, Count = g.Count() }).ToListAsync();

            var totalCards = await _context.Flashcards.CountAsync(f => f.StudySetId == studySetId && !f.IsDeleted);
            var mastered = masteryData.FirstOrDefault(x => x.State == 2)?.Count ?? 0;
            var learning = masteryData.FirstOrDefault(x => x.State == 1)?.Count ?? 0;
            var unseen = totalCards - mastered - learning;
            return new { labels = new[] { "Mastered", "Learning", "Not Started" }, data = new[] { mastered, learning, Math.Max(0, unseen) } };
        }

        public async Task<List<object>> GetMostMissedTermsAsync(int studySetId)
        {
            var data = await _context.FlashcardMasteries
                .Where(m => m.Flashcard.StudySetId == studySetId && m.MissedCount > 0)
                .GroupBy(m => m.Flashcard.Term)
                .Select(g => new { Term = g.Key, MissCount = g.Sum(x => x.MissedCount) })
                .OrderByDescending(x => x.MissCount)
                .Take(10)
                .ToListAsync();
            return data.Cast<object>().ToList();
        }

        public async Task<List<string>> SearchTermsAsync(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return new List<string>();

            // Tìm kiếm không phân biệt hoa thường, lấy 5 kết quả duy nhất
            return await _context.Flashcards
                .AsNoTracking()
                .Where(f => !f.IsDeleted && f.Term.Contains(query))
                .Select(f => f.Term)
                .Distinct()
                .Take(5)
                .ToListAsync();
        }

        public async Task<List<string>> GetDefinitionsForTermAsync(string term)
        {
            if (string.IsNullOrWhiteSpace(term)) return new List<string>();

            return await _context.Flashcards
                .AsNoTracking()
                .Where(f => !f.IsDeleted && f.Term == term)
                .Select(f => f.Definition)
                .Distinct()
                .Take(5)
                .ToListAsync();
        }

        public async Task<List<FlashcardImportPreview>> ParseFlashcardsAsync(Stream fileStream, string fileName, int studySetId)
        {
            var list = new List<FlashcardImportPreview>();
            using var reader = new StreamReader(fileStream);

            if (fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                // CSV Parsing
                var header = await reader.ReadLineAsync();
                // Validate Schema: Expected "Term,Definition"
                if (string.IsNullOrWhiteSpace(header) || !header.Replace(" ", "").Equals("Term,Definition", StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception("Invalid CSV Schema. Header must be 'Term,Definition'.");
                }

                while (!reader.EndOfStream)
                {
                    var line = await reader.ReadLineAsync();
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    // Simple CSV Split (Advanced CSV requires a library for quotes, but simple split fits requirements)
                    // Hỗ trợ dấu phẩy trong nội dung nếu được bao bởi quote? Ở mức này dùng Split cơ bản trước.
                    var parts = line.Split(',');
                    if (parts.Length >= 2)
                    {
                        // Gộp các phần sau lại nếu definition có dấu phẩy
                        var term = parts[0].Trim();
                        var def = string.Join(",", parts.Skip(1)).Trim();
                        list.Add(new FlashcardImportPreview { Term = term, Definition = def });
                    }
                }
            }
            else if (fileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            {
                // TXT Parsing (Logic xen kẽ, separated by single chars/special chars)
                var content = await reader.ReadToEndAsync();

                // Giải thuật:
                // 1. Tách chuỗi dựa trên regex separator
                // Separator definition: Khoảng trắng, ký tự đặc biệt, HOẶC ký tự chữ/số nhưng độ dài sau trim là 1.
                // Regex pattern: [\n\r\t]+ (xuống dòng/tab) HOẶC [^\w\s\p{L}] (ký tự đặc biệt) HOẶC single chars

                // Tuy nhiên, yêu cầu là "bắt được một danh sách các chuỗi xen kẽ nhau lần lượt term rồi def".
                // Cách tiếp cận an toàn hơn: Split theo dòng trước.
                // Nếu dòng chứa delimiter (tab, -) thì split dòng đó.
                // Nếu không, coi các dòng là xen kẽ (Dòng 1 Term, Dòng 2 Def).

                var lines = content.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

                for (int i = 0; i < lines.Length; i++)
                {
                    var line = lines[i].Trim();
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    // Thử split bằng Tab hoặc " - "
                    var parts = line.Split(new[] { '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length < 2) parts = System.Text.RegularExpressions.Regex.Split(line, @"\s+-\s+"); // " - " separator

                    if (parts.Length >= 2)
                    {
                        // Dạng 1 dòng chứa cả 2
                        list.Add(new FlashcardImportPreview { Term = parts[0].Trim(), Definition = parts[1].Trim() });
                    }
                    else
                    {
                        // Dạng xen kẽ dòng: Dòng hiện tại là Term, dòng tiếp theo (nếu có) là Def
                        if (i + 1 < lines.Length)
                        {
                            var nextLine = lines[i + 1].Trim();
                            list.Add(new FlashcardImportPreview { Term = line, Definition = nextLine });
                            i++; // Skip next line
                        }
                    }
                }
            }
            else
            {
                throw new Exception("Unsupported file format.");
            }

            return list;
        }

        public async Task<List<FlashcardImportPreview>> ValidateImportFlashcardsAsync(List<FlashcardImportPreview> flashcards, int studySetId)
        {
            // Lấy danh sách Term hiện có trong DB của Set này (check duplicate DB)
            var existingTerms = await _context.Flashcards
                .Where(f => f.StudySetId == studySetId && !f.IsDeleted)
                .Select(f => f.Term.ToLower())
                .ToListAsync();

            var existingSet = new HashSet<string>(existingTerms);

            // Check Duplicate trong chính danh sách import
            var importTermsSet = new HashSet<string>();

            foreach (var card in flashcards)
            {
                card.IsValid = true;
                card.ErrorMessage = "";
                card.IsDuplicateInDb = false;

                if (string.IsNullOrWhiteSpace(card.Term))
                {
                    card.IsValid = false;
                    card.ErrorMessage += "Term is required. ";
                }
                if (string.IsNullOrWhiteSpace(card.Definition))
                {
                    card.IsValid = false;
                    card.ErrorMessage += "Definition is required. ";
                }

                var termLower = card.Term.Trim().ToLower();

                // Check DB Duplicate
                if (existingSet.Contains(termLower))
                {
                    card.IsDuplicateInDb = true;
                    card.IsValid = false;
                    card.ErrorMessage += "Term already exists in this set (DB). ";
                }

                // Check Self Duplicate
                if (importTermsSet.Contains(termLower))
                {
                    card.IsValid = false;
                    card.ErrorMessage += "Duplicate term inside this import file. ";
                }
                else
                {
                    if (!string.IsNullOrEmpty(termLower)) importTermsSet.Add(termLower);
                }
            }

            return flashcards;
        }
    }
}