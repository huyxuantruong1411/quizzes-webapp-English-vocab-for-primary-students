using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using VocabCoursework.Areas.Student.Controllers;
using VocabCoursework.Models;
using VocabCoursework.Models.ViewModels;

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
            return await _context.Users
                .Include(u => u.Class)
                .FirstOrDefaultAsync(u => u.Id == studentId);
        }

        public async Task<IEnumerable<StudentProgress>> GetMyProgressAsync(string studentId)
        {
            var student = await GetStudentWithClassAsync(studentId);
            if (student?.ClassId == null) return new List<StudentProgress>();

            // Lấy danh sách StudySet được assign cho lớp của học sinh
            var assignedSetIds = await _context.ClassStudySets
                .Where(cs => cs.ClassId == student.ClassId)
                .Include(cs => cs.StudySet)
                .Where(cs => !cs.StudySet.IsDeleted)
                .Select(cs => cs.StudySetId)
                .ToListAsync();

            // Lấy Progress hiện có
            var existingProgress = await _context.StudentProgresses
                .Where(p => p.StudentId == studentId && assignedSetIds.Contains(p.StudySetId))
                .Include(p => p.StudySet)
                    .ThenInclude(s => s.Flashcards.Where(f => !f.IsDeleted)) // <--- FIX LỖI 0 CARDS TẠI ĐÂY
                .ToListAsync();

            // Tạo Progress cho các set chưa học (nếu có assign mới)
            var missingSetIds = assignedSetIds.Except(existingProgress.Select(p => p.StudySetId)).ToList();
            if (missingSetIds.Any())
            {
                foreach (var setId in missingSetIds)
                {
                    var studySet = await _context.StudySets
                        .Include(s => s.Flashcards.Where(f => !f.IsDeleted)) // Load Flashcards để tránh null khi add vào list trả về
                        .FirstOrDefaultAsync(s => s.Id == setId);

                    if (studySet != null)
                    {
                        var newProgress = new StudentProgress
                        {
                            StudentId = studentId,
                            StudySetId = setId,
                            MasteryPercentage = 0,
                            LastStudied = DateTime.UtcNow,
                            StudySet = studySet
                        };
                        _context.StudentProgresses.Add(newProgress);
                        existingProgress.Add(newProgress);
                    }
                }
                await _context.SaveChangesAsync();
            }

            return existingProgress.OrderByDescending(p => p.LastStudied);
        }

        public async Task<List<Flashcard>> GetLearnSessionAsync(int studySetId, string studentId)
        {
            var allCards = await _context.Flashcards
                .Where(f => f.StudySetId == studySetId && !f.IsDeleted)
                .AsNoTracking()
                .ToListAsync();

            var masteryRecords = await _context.FlashcardMasteries
                .Where(m => m.StudentId == studentId && m.Flashcard.StudySetId == studySetId)
                .ToListAsync();

            // Khởi tạo mastery nếu chưa có
            var newMasteries = new List<FlashcardMastery>();
            foreach (var card in allCards)
            {
                if (!masteryRecords.Any(m => m.FlashcardId == card.Id))
                {
                    newMasteries.Add(new FlashcardMastery
                    {
                        StudentId = studentId,
                        FlashcardId = card.Id,
                        MasteryState = 0,
                        LastReviewed = DateTime.UtcNow
                    });
                }
            }

            if (newMasteries.Any())
            {
                _context.FlashcardMasteries.AddRange(newMasteries);
                await _context.SaveChangesAsync();
                masteryRecords.AddRange(newMasteries);
            }

            // Logic lấy thẻ: Ưu tiên thẻ chưa thuộc (MasteryState < 2)
            var cardsToLearnIds = masteryRecords
                .Where(m => m.MasteryState < 2)
                .Select(m => m.FlashcardId)
                .ToHashSet();

            var sessionCards = allCards
                .Where(c => cardsToLearnIds.Contains(c.Id))
                .OrderBy(x => Guid.NewGuid()) // Shuffle
                .Take(20)
                .ToList();

            return sessionCards;
        }

        public async Task RecordLearnAnswerAsync(string studentId, int flashcardId, bool isCorrect)
        {
            await UpdateMasteryInternalAsync(studentId, flashcardId, isCorrect);
            await _context.SaveChangesAsync();

            var card = await _context.Flashcards.FindAsync(flashcardId);
            if (card != null) await RecalculateStudySetProgressAsync(studentId, card.StudySetId);
        }

        public async Task ProcessExamResultAsync(string studentId, int studySetId, List<ExamQuestionResult> results)
        {
            foreach (var result in results) { await UpdateMasteryInternalAsync(studentId, result.FlashcardId, result.IsCorrect); }
            await _context.SaveChangesAsync();
            await RecalculateStudySetProgressAsync(studentId, studySetId);
        }

        private async Task UpdateMasteryInternalAsync(string studentId, int flashcardId, bool isCorrect)
        {
            var mastery = await _context.FlashcardMasteries.FirstOrDefaultAsync(m => m.StudentId == studentId && m.FlashcardId == flashcardId);
            if (mastery == null) { mastery = new FlashcardMastery { StudentId = studentId, FlashcardId = flashcardId }; _context.FlashcardMasteries.Add(mastery); }

            if (isCorrect)
            {
                mastery.CorrectStreak++;
                if (mastery.MasteryState < 2) mastery.MasteryState++;
            }
            else
            {
                mastery.CorrectStreak = 0;
                if (mastery.MasteryState > 0) mastery.MasteryState--;
                mastery.MissedCount++;
                mastery.WrongCount++;
            }
            mastery.LastReviewed = DateTime.UtcNow;
        }

        public async Task UpdateLastStudiedAsync(string studentId, int studySetId)
        {
            var progress = await _context.StudentProgresses
                .FirstOrDefaultAsync(p => p.StudentId == studentId && p.StudySetId == studySetId);

            if (progress == null)
            {
                progress = new StudentProgress { StudentId = studentId, StudySetId = studySetId, MasteryPercentage = 0 };
                _context.StudentProgresses.Add(progress);
            }

            progress.LastStudied = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        public async Task RecalculateStudySetProgressAsync(string studentId, int studySetId)
        {
            var totalCards = await _context.Flashcards.CountAsync(f => f.StudySetId == studySetId && !f.IsDeleted);
            if (totalCards == 0) return;

            var masteredCount = await _context.FlashcardMasteries
                .CountAsync(m => m.StudentId == studentId && m.Flashcard.StudySetId == studySetId && m.MasteryState == 2);

            var progress = await _context.StudentProgresses
                .FirstOrDefaultAsync(p => p.StudentId == studentId && p.StudySetId == studySetId);

            if (progress == null)
            {
                progress = new StudentProgress { StudentId = studentId, StudySetId = studySetId };
                _context.StudentProgresses.Add(progress);
            }

            progress.MasteryPercentage = Math.Round(((double)masteredCount / totalCards) * 100, 1);
            progress.LastStudied = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        // --- CẬP NHẬT LOGIC CHẾ ĐỘ THI ---
        public async Task<List<MultipleChoiceQuestionViewModel>> GetMultipleChoiceTestAsync(int studySetId, string mode)
        {
            var cards = await _context.Flashcards
                .Where(f => f.StudySetId == studySetId && !f.IsDeleted)
                .AsNoTracking()
                .ToListAsync();

            if (cards.Count < 4) throw new InvalidOperationException("Study set must have at least 4 cards for a test.");

            var questions = new List<MultipleChoiceQuestionViewModel>();
            var random = new Random();

            // mode: "TermToDef", "DefToTerm", "Mixed"

            foreach (var card in cards)
            {
                bool showTermAsQuestion; // True = Câu hỏi là Term (chọn Def), False = Câu hỏi là Def (chọn Term)

                if (mode == "TermToDef") showTermAsQuestion = true;
                else if (mode == "DefToTerm") showTermAsQuestion = false;
                else showTermAsQuestion = random.Next(2) == 0; // Mixed

                var q = new MultipleChoiceQuestionViewModel
                {
                    QuestionFlashcardId = card.Id,
                    // Nếu showTermAsQuestion = true -> Hỏi Term -> Đáp án là Def
                    QuestionText = showTermAsQuestion ? card.Term : card.Definition,
                    CorrectAnswer = showTermAsQuestion ? card.Definition : card.Term
                };

                // Lấy Distractors (đáp án nhiễu) phải cùng loại với CorrectAnswer
                var distractors = cards.Where(c => c.Id != card.Id)
                    .OrderBy(x => random.Next())
                    .Take(3)
                    .Select(c => showTermAsQuestion ? c.Definition : c.Term) // Chọn cùng loại với đáp án
                    .ToList();

                distractors.Add(q.CorrectAnswer);
                q.Options = distractors.OrderBy(x => random.Next()).ToList();
                questions.Add(q);
            }

            return questions.OrderBy(x => random.Next()).ToList();
        }

        public async Task<List<MatchGameItemViewModel>> GetMatchGameAsync(int studySetId, int pairCount = 6)
        {
            // 1. Lấy tất cả thẻ hợp lệ trước
            var allCards = await _context.Flashcards
                .Where(f => f.StudySetId == studySetId && !f.IsDeleted)
                .AsNoTracking()
                .ToListAsync();

            // 2. [FIX] Kiểm tra số lượng thẻ thực tế
            if (allCards.Count < pairCount)
            {
                // Nếu không đủ thẻ, tự động giảm xuống số lượng tối đa có thể
                pairCount = allCards.Count;
            }

            // Nếu study set quá ít thẻ (ví dụ 0 hoặc 1), có thể throw exception hoặc trả về list rỗng tùy business rule
            if (pairCount < 2)
            {
                // Tùy chọn: Throw lỗi để Controller bắt và báo cho user
                // throw new InvalidOperationException("Not enough cards to play Match Game.");
            }

            // 3. Lấy ngẫu nhiên số lượng thẻ đã điều chỉnh
            var selectedCards = allCards
                .OrderBy(x => Guid.NewGuid())
                .Take(pairCount)
                .ToList();

            var items = new List<MatchGameItemViewModel>();
            int matchId = 1;
            foreach (var card in selectedCards)
            {
                items.Add(new MatchGameItemViewModel { MatchId = matchId, Text = card.Term });
                items.Add(new MatchGameItemViewModel { MatchId = matchId, Text = card.Definition });
                matchId++;
            }

            return items.OrderBy(x => Guid.NewGuid()).ToList();
        }

        public async Task<int> GetFlashcardCountAsync(int studySetId)
        {
            return await _context.Flashcards.CountAsync(f => f.StudySetId == studySetId && !f.IsDeleted);
        }

        public async Task<ExamViewModel> GetExamQuestionsAsync(int studySetId, int questionCount, List<string> questionTypes)
        {
            var allCards = await _context.Flashcards
                .Where(f => f.StudySetId == studySetId && !f.IsDeleted)
                .AsNoTracking()
                .ToListAsync();

            if (!allCards.Any()) return new ExamViewModel();

            var exam = new ExamViewModel();
            var random = new Random();
            int questionIndex = 1;

            var usedCombinations = new HashSet<string>();
            int generatedQuestionsCount = 0;

            // FIX 1: Nếu chọn Matching nhưng không đủ thẻ hoặc số câu hỏi < 4 -> Loại bỏ Matching khỏi danh sách
            if (questionTypes.Contains("Matching"))
            {
                if (allCards.Count < 4 || questionCount < 4)
                {
                    questionTypes.Remove("Matching");
                }
            }

            // FIX 2: Nếu sau khi loại bỏ mà danh sách rỗng -> Mặc định về MC
            if (!questionTypes.Any()) questionTypes.Add("MultipleChoice");

            // 2. Ưu tiên xử lý Matching trước
            if (questionTypes.Contains("Matching"))
            {
                var shuffledForMatching = allCards.OrderBy(x => random.Next()).ToList();
                int matchingBatchSize = 4; // Quy định 1 màn Matching = 4 câu

                // Loop chừng nào còn đủ chỗ cho 1 batch matching (4 câu)
                while (generatedQuestionsCount + matchingBatchSize <= questionCount && shuffledForMatching.Count >= matchingBatchSize)
                {
                    var batch = shuffledForMatching.Take(matchingBatchSize).ToList();

                    // Kiểm tra xem batch này có thẻ nào đã bị dùng ở mode Matching chưa
                    bool batchHasUsedCards = batch.Any(c => usedCombinations.Contains($"{c.Id}_Matching"));

                    if (!batchHasUsedCards)
                    {
                        var q = new ExamQuestionViewModel
                        {
                            Id = questionIndex++,
                            QuestionType = "Matching",
                            QuestionText = "Match terms with definitions",
                            MatchingPairs = new List<MatchingSubQuestion>(),
                            Options = new List<string>()
                        };

                        foreach (var c in batch)
                        {
                            q.MatchingPairs.Add(new MatchingSubQuestion { FlashcardId = c.Id, Term = c.Term, Definition = c.Definition });
                            q.Options.Add(c.Term);
                            usedCombinations.Add($"{c.Id}_Matching");
                        }
                        q.Options = q.Options.OrderBy(x => random.Next()).ToList();
                        exam.Questions.Add(q);

                        generatedQuestionsCount += matchingBatchSize; // Tính là 4 câu
                        shuffledForMatching = shuffledForMatching.Skip(matchingBatchSize).ToList();
                    }
                    else
                    {
                        shuffledForMatching.RemoveAt(0);
                    }

                    // Tỉ lệ dừng ngẫu nhiên để nhường chỗ cho các dạng khác (nếu còn dư nhiều slot)
                    if (questionCount - generatedQuestionsCount > 5 && random.NextDouble() > 0.7) break;
                }
            }

            // 3. Fill các câu hỏi còn thiếu bằng các mode đơn lẻ
            var singleModes = questionTypes.Where(t => t != "Matching").ToList();
            if (!singleModes.Any())
            {
                // Nếu chỉ chọn Matching mà không fill hết được -> Fallback sang MC
                singleModes.Add("MultipleChoice");
            }

            if (singleModes.Any())
            {
                // Tạo pool tổ hợp
                var possibleQuestions = new List<(Flashcard Card, string Type)>();
                foreach (var card in allCards)
                {
                    foreach (var mode in singleModes)
                    {
                        if (!usedCombinations.Contains($"{card.Id}_{mode}"))
                        {
                            possibleQuestions.Add((card, mode));
                        }
                    }
                }

                possibleQuestions = possibleQuestions.OrderBy(x => random.Next()).ToList();

                foreach (var item in possibleQuestions)
                {
                    if (generatedQuestionsCount >= questionCount) break;

                    var qSingle = CreateSingleQuestion(item.Card, item.Type, allCards, random);
                    qSingle.Id = questionIndex++;
                    exam.Questions.Add(qSingle);

                    generatedQuestionsCount++;
                    usedCombinations.Add($"{item.Card.Id}_{item.Type}");
                }
            }

            // Re-assign IDs cho liên tục (do Matching có thể chiếm index ngắt quãng logic đếm)
            int finalIndex = 1;
            foreach (var q in exam.Questions)
            {
                q.Id = finalIndex++;
            }

            return exam;
        }

        private ExamQuestionViewModel CreateSingleQuestion(Flashcard card, string type, List<Flashcard> allCards, Random random)
        {
            var q = new ExamQuestionViewModel
            {
                FlashcardId = card.Id,
                QuestionType = type,
                CorrectAnswer = card.Term
            };

            if (type == "MultipleChoice")
            {
                q.QuestionText = card.Definition;
                var distractors = allCards.Where(c => c.Id != card.Id).OrderBy(x => random.Next()).Take(3).Select(c => c.Term).ToList();
                distractors.Add(card.Term);
                q.Options = distractors.OrderBy(x => random.Next()).ToList();
            }
            else if (type == "Written")
            {
                q.QuestionText = card.Definition;
            }
            else if (type == "TrueFalse")
            {
                q.QuestionText = card.Definition;
                bool showCorrect = random.Next(2) == 0;
                if (showCorrect) { q.DisplayedTerm = card.Term; q.CorrectAnswer = "True"; }
                else
                {
                    var wrongCard = allCards.Where(c => c.Id != card.Id).OrderBy(x => random.Next()).FirstOrDefault();
                    if (wrongCard == null) { q.DisplayedTerm = card.Term; q.CorrectAnswer = "True"; }
                    else { q.DisplayedTerm = wrongCard.Term; q.CorrectAnswer = "False"; }
                }
            }
            return q;
        }

        public async Task SaveTestResultAsync(string studentId, int studySetId, int score, int totalQuestions, double timeTaken, List<string> wrongTerms)
        {
            var history = new TestHistory
            {
                StudentId = studentId,
                StudySetId = studySetId,
                Score = score,
                TotalQuestions = totalQuestions,
                TimeTaken = timeTaken, // LƯU THỜI GIAN
                TestDate = DateTime.UtcNow,
                WrongTerms = JsonSerializer.Serialize(wrongTerms)
            };
            _context.TestHistory.Add(history);

            var progress = await _context.StudentProgresses
                .FirstOrDefaultAsync(p => p.StudentId == studentId && p.StudySetId == studySetId);

            if (progress != null)
            {
                progress.LastTestScore = totalQuestions > 0 ? (int)Math.Round((double)score / totalQuestions * 100) : 0;
                progress.LastStudied = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();
        }

        public async Task SaveMatchRecordAsync(string studentId, int studySetId, double timeTaken, int difficulty)
        {
            // Chỉ lưu nếu timeTaken hợp lệ (< 180s theo yêu cầu frontend, nhưng backend cứ lưu thực tế)
            var record = new MatchGameRecord
            {
                StudentId = studentId,
                StudySetId = studySetId,
                TimeTaken = timeTaken,
                DifficultyLevel = difficulty,
                PlayedAt = DateTime.UtcNow
            };
            _context.MatchGameRecords.Add(record);

            // Cập nhật LastStudied chung
            await UpdateLastStudiedAsync(studentId, studySetId);

            await _context.SaveChangesAsync();
        }

        public async Task<MatchLeaderboardViewModel> GetMatchLeaderboardAsync(string studentId, int studySetId, int difficulty)
        {
            var result = new MatchLeaderboardViewModel();

            // 1. Personal Best
            var myRecords = await _context.MatchGameRecords
                .Where(r => r.StudentId == studentId && r.StudySetId == studySetId && r.DifficultyLevel == difficulty)
                .OrderBy(r => r.TimeTaken)
                .FirstOrDefaultAsync();
            result.PersonalBest = myRecords?.TimeTaken;

            // 2. Class Ranking
            var student = await _context.Users.FindAsync(studentId);
            if (student?.ClassId == null) return result; // Không có lớp thì không có ranking lớp

            // Lấy tất cả học sinh trong lớp (bao gồm cả user hiện tại)
            var classmates = await _context.Users
                .Where(u => u.ClassId == student.ClassId && !u.IsDeleted) // Chỉ lấy active users
                .Select(u => new { u.Id, u.FullName })
                .ToListAsync();

            // Lấy best time của từng học sinh cho set này & difficulty này
            var bestTimes = await _context.MatchGameRecords
                .Where(r => r.StudySetId == studySetId && r.DifficultyLevel == difficulty)
                .GroupBy(r => r.StudentId)
                .Select(g => new { StudentId = g.Key, BestTime = g.Min(r => r.TimeTaken) })
                .ToListAsync();

            // Join danh sách lớp với thành tích
            var rankingList = new List<ClassRankItem>();
            foreach (var mate in classmates)
            {
                var record = bestTimes.FirstOrDefault(b => b.StudentId == mate.Id);
                rankingList.Add(new ClassRankItem
                {
                    StudentName = mate.FullName ?? "Unknown",
                    AvatarLetter = (mate.FullName ?? "U").Substring(0, 1).ToUpper(),
                    BestTime = record?.BestTime, // Null nếu chưa chơi
                    IsCurrentUser = mate.Id == studentId
                });
            }

            // Sắp xếp: Có thành tích lên đầu (tăng dần time), chưa có thành tích xuống cuối
            result.ClassRanking = rankingList
                .OrderBy(x => x.BestTime.HasValue ? 0 : 1) // Nhóm có time lên trước (0), null xuống sau (1)
                .ThenBy(x => x.BestTime) // Xếp theo time nhỏ nhất
                .ThenBy(x => x.StudentName)
                .ToList();

            // Gán Rank số
            int rank = 1;
            foreach (var item in result.ClassRanking)
            {
                if (item.BestTime.HasValue) item.Rank = rank++;
                else item.Rank = 0; // Ký hiệu cho "-"
            }

            return result;
        }

        // --- NEW METHOD FOR ANALYTICS ---
        public async Task<List<TermPerformanceViewModel>> GetTopMissedTermsAsync(string studentId, int studySetId)
        {
            var query = _context.FlashcardMasteries
                .Include(m => m.Flashcard)
                .Where(m => m.StudentId == studentId
                         && m.Flashcard.StudySetId == studySetId
                         && !m.Flashcard.IsDeleted
                         && m.MissedCount > 0);

            var topMissed = await query
                .OrderByDescending(m => m.MissedCount)
                .Take(10)
                .Select(m => new TermPerformanceViewModel
                {
                    FlashcardId = m.FlashcardId,
                    Term = m.Flashcard.Term,
                    Definition = m.Flashcard.Definition,
                    MissedCount = m.MissedCount,
                    MasteryState = m.MasteryState
                })
                .ToListAsync();

            return topMissed;
        }
    }
}