using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VocabCoursework.Models;
using VocabCoursework.Models.ViewModels;
using System.Security.Claims;

namespace VocabCoursework.Services
{
    public class StudentService : IStudentService
    {
        private readonly VocabularyDBContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public StudentService(VocabularyDBContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public string? GetCurrentStudentId()
        {
            return _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        public async Task<AspNetUser?> GetStudentWithClassAsync(string studentId)
        {
            return await _context.Users.Include(u => u.Class).FirstOrDefaultAsync(u => u.Id == studentId);
        }

        // UC-HS-02 & UC-HS-05: Lấy tiến độ các set trong lớp
        public async Task<IEnumerable<StudentProgress>> GetMyProgressAsync(string studentId)
        {
            var student = await GetStudentWithClassAsync(studentId);
            if (student?.ClassId == null)
            {
                return new List<StudentProgress>(); // Học sinh không thuộc lớp nào
            }

            // Lấy TeacherId từ lớp của học sinh
            var teacherId = student.Class?.TeacherId;

            // Lấy tất cả study set mà teacher của lớp đó tạo ra
            var studySetIdsInClass = await _context.StudySets
                .Where(s => s.CreatorId == teacherId)
                .Select(s => s.Id)
                .ToListAsync();

            // Lấy các bản ghi tiến độ (StudentProgress) của học sinh cho các set đó
            var progressRecords = await _context.StudentProgresses
                .Where(p => p.StudentId == studentId && studySetIdsInClass.Contains(p.StudySetId))
                .Include(p => p.StudySet)
                .ToListAsync();

            // Tự động tạo bản ghi progress (với 0%) nếu chưa có
            foreach (var setId in studySetIdsInClass)
            {
                if (!progressRecords.Any(p => p.StudySetId == setId))
                {
                    var newProgress = new StudentProgress
                    {
                        StudentId = studentId,
                        StudySetId = setId,
                        MasteryPercentage = 0,
                        LastStudied = DateTime.UtcNow
                    };
                    _context.StudentProgresses.Add(newProgress);
                    // Lấy luôn StudySet để hiển thị
                    newProgress.StudySet = (await _context.StudySets.FindAsync(setId))!;
                    progressRecords.Add(newProgress);
                }
            }
            await _context.SaveChangesAsync();
            return progressRecords;
        }

        public async Task<List<Flashcard>> GetLearnSessionAsync(int studySetId, string studentId)
        {
            var allCards = await _context.Flashcards
                .Where(f => f.StudySetId == studySetId)
                .ToListAsync();

            var masteryRecords = await _context.FlashcardMasteries
                .Where(m => m.StudentId == studentId && m.Flashcard.StudySetId == studySetId)
                .ToListAsync();

            // Đảm bảo mọi thẻ đều có bản ghi mastery (auto-create)
            foreach (var card in allCards)
            {
                if (!masteryRecords.Any(m => m.FlashcardId == card.Id))
                {
                    var newMastery = new FlashcardMastery
                    {
                        StudentId = studentId,
                        FlashcardId = card.Id,
                        MasteryState = 0, // Unseen
                        CorrectStreak = 0,
                        LastReviewed = DateTime.UtcNow
                    };
                    _context.FlashcardMasteries.Add(newMastery);
                    masteryRecords.Add(newMastery);
                }
            }
            await _context.SaveChangesAsync();

            // --- SỬA ---
            // Yêu cầu của bạn là tải tất cả các thẻ, vì vậy chúng ta sẽ bỏ bộ lọc
            // var learningQueueCardIds = masteryRecords
            //     .Where(m => m.MasteryState == 1 || m.MasteryState == 0)
            //     .Select(m => m.FlashcardId);

            // var sessionCards = allCards
            //     .Where(c => learningQueueCardIds.Contains(c.Id))
            //     .ToList();

            // Lấy TẤT CẢ thẻ
            var sessionCards = allCards.ToList();
            // --- KẾT THÚC SỬA ---

            // Xáo trộn
            var random = new Random();
            return sessionCards.OrderBy(c => random.Next()).ToList();
        }

        public async Task RecordLearnAnswerAsync(string studentId, int flashcardId, bool isCorrect)
        {
            var mastery = await _context.FlashcardMasteries.FirstOrDefaultAsync(
                m => m.StudentId == studentId && m.FlashcardId == flashcardId);

            if (mastery == null) return; // Lỗi, nhưng bỏ qua

            if (isCorrect)
            {
                mastery.CorrectStreak++;
                if (mastery.MasteryState != 2 && mastery.CorrectStreak >= 2)
                {
                    mastery.MasteryState = 2; // 2 = Mastered [cite: 840]
                }
            }
            else
            {
                mastery.CorrectStreak = 0;
                mastery.MasteryState = 1;
            }
            mastery.LastReviewed = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            // Cập nhật lại % tổng của StudySet
            var flashcard = await _context.Flashcards.FindAsync(flashcardId);
            if (flashcard == null) return; // Không thể tính toán nếu thẻ không tồn tại
            var studySetId = flashcard.StudySetId;
            await RecalculateStudySetProgressAsync(studentId, studySetId);
        }

        // UC-HS-04: Lấy câu hỏi trắc nghiệm
        public async Task<List<MultipleChoiceQuestionViewModel>> GetMultipleChoiceTestAsync(int studySetId, string mode)
        {
            var allCards = await _context.Flashcards
                .Where(f => f.StudySetId == studySetId)
                .ToListAsync();

            if (allCards.Count < 4)
            {
                throw new InvalidOperationException("This study set must have at least 4 flashcards to generate a multiple-choice test.");
            }

            var test = new List<MultipleChoiceQuestionViewModel>();
            var random = new Random();

            foreach (var answerCard in allCards)
            {
                // --- SỬA LOGIC RANDOM ---
                bool termAsQuestion;
                switch (mode)
                {
                    case "TermToDef":
                        termAsQuestion = true;
                        break;
                    case "DefToTerm":
                        termAsQuestion = false;
                        break;
                    default: // "Mixed"
                        termAsQuestion = random.Next(0, 2) == 0;
                        break;
                }
                // --- KẾT THÚC SỬA ---

                var question = new MultipleChoiceQuestionViewModel
                {
                    QuestionFlashcardId = answerCard.Id
                };

                List<string> distractors;

                if (termAsQuestion)
                {
                    // Chế độ 1: Hỏi Term (tiếng Anh) -> Trả lời Definition (tiếng Việt)
                    question.QuestionText = answerCard.Term;
                    question.CorrectAnswer = answerCard.Definition;

                    distractors = allCards
                        .Where(c => c.Id != answerCard.Id)
                        .OrderBy(c => random.Next())
                        .Take(3)
                        .Select(c => c.Definition) // Lấy Definition làm mồi nhử
                        .ToList();
                }
                else
                {
                    // Chế độ 2: Hỏi Definition (tiếng Việt) -> Trả lời Term (tiếng Anh)
                    question.QuestionText = answerCard.Definition;
                    question.CorrectAnswer = answerCard.Term;

                    distractors = allCards
                        .Where(c => c.Id != answerCard.Id)
                        .OrderBy(c => random.Next())
                        .Take(3)
                        .Select(c => c.Term) // Lấy Term làm mồi nhử
                        .ToList();
                }

                distractors.Add(question.CorrectAnswer); // Thêm đáp án đúng
                question.Options = distractors.OrderBy(o => random.Next()).ToList(); // Xáo trộn

                test.Add(question);
            }
            return test.OrderBy(q => random.Next()).ToList();
        }

        // UC-HS-04: Lấy dữ liệu game Ghép thẻ
        public async Task<List<MatchGameItemViewModel>> GetMatchGameAsync(int studySetId, int pairCount = 6)
        {
            var allCards = await _context.Flashcards
                .Where(f => f.StudySetId == studySetId)
                .ToListAsync();

            if (allCards.Count < pairCount)
            {
                throw new InvalidOperationException($"This study set must have at least {pairCount} flashcards to play the match game.");
            }

            var random = new Random();
             var gameCards = allCards.OrderBy(c => random.Next()).Take(pairCount).ToList();

            var gameGrid = new List<MatchGameItemViewModel>();
            int matchId = 1;
            foreach (var card in gameCards)
            {
                // Thêm Thuật ngữ
                gameGrid.Add(new MatchGameItemViewModel
                {
                    MatchId = matchId,
                    Text = card.Term
                });
                // Thêm Định nghĩa
                gameGrid.Add(new MatchGameItemViewModel
                {
                    MatchId = matchId,
                    Text = card.Definition
                });
                matchId++;
            }

            return gameGrid.OrderBy(c => random.Next()).ToList(); // Xáo trộn lưới [cite: 826]
        }

        // Logic nền: Tính toán lại % tổng
        public async Task RecalculateStudySetProgressAsync(string studentId, int studySetId)
        {
            var progress = await _context.StudentProgresses.FirstOrDefaultAsync(
                p => p.StudentId == studentId && p.StudySetId == studySetId);

            if (progress == null) return; // Lỗi (đã được auto-create ở GetMyProgressAsync)

            var totalCards = await _context.Flashcards.CountAsync(f => f.StudySetId == studySetId);
            if (totalCards == 0)
            {
                progress.MasteryPercentage = 0;
            }
            else
            {
                var masteredCards = await _context.FlashcardMasteries.CountAsync(
                    m => m.StudentId == studentId &&
                         m.Flashcard.StudySetId == studySetId &&
                         m.MasteryState == 2); // 2 = Mastered

                progress.MasteryPercentage = ((double)masteredCards / totalCards) * 100;
            }

            progress.LastStudied = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }
}