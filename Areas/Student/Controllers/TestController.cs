using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabCoursework.Models;
using VocabCoursework.Models.ViewModels;
using VocabCoursework.Services;

namespace VocabCoursework.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Policy = "StudentOnly")]
    public class TestController : Controller
    {
        private readonly IStudentService _studentService;
        private readonly VocabularyDBContext _context;

        public TestController(IStudentService studentService, VocabularyDBContext context)
        {
            _studentService = studentService;
            _context = context;
        }

        [HttpGet] public IActionResult Index(int studySetId) { ViewBag.StudySetId = studySetId; return View(); }
        [HttpGet] public async Task<IActionResult> MultipleChoice(int studySetId, string mode = "Mixed") { try { var test = await _studentService.GetMultipleChoiceTestAsync(studySetId, mode); return View(test); } catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; return RedirectToAction(nameof(Index), new { studySetId }); } }
        [HttpGet] public async Task<IActionResult> Match(int studySetId, int pairCount = 6) { try { var gameItems = await _studentService.GetMatchGameAsync(studySetId, pairCount); int actualPairCount = gameItems.Count / 2; ViewBag.PairCount = actualPairCount; ViewBag.Columns = actualPairCount <= 6 ? 4 : (actualPairCount <= 8 ? 4 : 5); ViewBag.StudySetId = studySetId; if (actualPairCount == 0) { TempData["Error"] = "This study set has no cards to play."; return RedirectToAction("Index", "Home"); } return View(gameItems); } catch (InvalidOperationException ex) { TempData["Error"] = ex.Message; return RedirectToAction(nameof(Index), new { studySetId }); } }
        [HttpPost] public async Task<IActionResult> RecordMatchGame(int studySetId, double timeTaken, int pairCount) { var studentId = _studentService.GetCurrentStudentId(); if (studentId == null) return Unauthorized(); await _studentService.SaveMatchRecordAsync(studentId, studySetId, timeTaken, pairCount); var leaderboard = await _studentService.GetMatchLeaderboardAsync(studentId, studySetId, pairCount); return Json(new { success = true, leaderboard = leaderboard }); }
        [HttpPost] public async Task<IActionResult> RecordTestAnswer(string studentId, int flashcardId, bool isCorrect) { await _studentService.RecordLearnAnswerAsync(studentId, flashcardId, isCorrect); return Ok(); }
        [HttpGet] public IActionResult ExamReview(int studySetId) { ViewBag.StudySetId = studySetId; return View(); }
        [HttpGet] public async Task<IActionResult> ExamSetup(int studySetId) { var totalCards = await _studentService.GetFlashcardCountAsync(studySetId); ViewBag.StudySetId = studySetId; ViewBag.TotalCards = totalCards; return View(); }

        [HttpGet]
        public async Task<IActionResult> Exam(int studySetId, int questionCount, List<string> examModes)
        {
            if (examModes == null || !examModes.Any()) examModes = new List<string> { "MultipleChoice" };
            if (questionCount < 1) questionCount = 1;

            var exam = await _studentService.GetExamQuestionsAsync(studySetId, questionCount, examModes);

            ViewBag.StudySetId = studySetId;
            ViewBag.TotalQuestions = exam.Questions.Count;

            int totalTimeSeconds = 0;
            foreach (var q in exam.Questions)
            {
                if (q.QuestionType == "Matching" && q.MatchingPairs != null)
                    totalTimeSeconds += q.MatchingPairs.Count * 60;
                else
                    totalTimeSeconds += 60;
            }
            ViewBag.ExamTimeSeconds = totalTimeSeconds;

            return View(exam);
        }

        [HttpPost]
        public async Task<IActionResult> SubmitExam([FromBody] ExamSubmissionRequest request)
        {
            var studentId = _studentService.GetCurrentStudentId();
            if (studentId == null) return Unauthorized();

            int correctCount = 0;
            int totalScorableItems = 0;
            var wrongTerms = new List<string>();
            var results = new List<ExamQuestionResult>();

            foreach (var q in request.Questions)
            {
                var answer = request.Answers.FirstOrDefault(a => a.QuestionId == q.Id);

                if (q.QuestionType == "Matching")
                {
                    if (q.MatchingPairs != null)
                    {
                        foreach (var pair in q.MatchingPairs)
                        {
                            totalScorableItems++;
                            bool isSubCorrect = false;

                            var subAnswer = request.Answers.FirstOrDefault(a => a.QuestionId == q.Id && a.ExtraId == pair.FlashcardId);

                            if (subAnswer != null && subAnswer.SelectedAnswer == pair.Term)
                            {
                                isSubCorrect = true;
                                correctCount++;
                            }
                            else
                            {
                                wrongTerms.Add(pair.Term);
                            }

                            results.Add(new ExamQuestionResult
                            {
                                QuestionId = q.Id,
                                FlashcardId = pair.FlashcardId,
                                IsCorrect = isSubCorrect,
                                CorrectAnswer = pair.Term
                            });
                        }
                    }
                }
                else
                {
                    totalScorableItems++;
                    bool isCorrect = false;

                    if (answer != null)
                    {
                        if (q.QuestionType == "Written")
                            isCorrect = (answer.WrittenAnswer ?? "").Trim().Equals(q.CorrectAnswer.Trim(), StringComparison.OrdinalIgnoreCase);
                        else
                            isCorrect = (answer.SelectedAnswer ?? "").Trim().Equals(q.CorrectAnswer.Trim(), StringComparison.OrdinalIgnoreCase);
                    }

                    if (isCorrect) correctCount++;
                    else wrongTerms.Add(q.QuestionText);

                    results.Add(new ExamQuestionResult
                    {
                        QuestionId = q.Id,
                        FlashcardId = q.FlashcardId,
                        IsCorrect = isCorrect,
                        CorrectAnswer = q.CorrectAnswer
                    });
                }
            }

            await _studentService.ProcessExamResultAsync(studentId, request.StudySetId, results);
            try
            {
                // FIX: Truyền request.TimeTaken vào service
                await _studentService.SaveTestResultAsync(studentId, request.StudySetId, correctCount, totalScorableItems, request.TimeTaken, wrongTerms);
            }
            catch (Exception) { }

            // Trả về TimeTaken để Frontend dùng hiển thị
            return Json(new { success = true, correctCount = correctCount, totalCount = totalScorableItems, results = results, timeTaken = request.TimeTaken });
        }

        [HttpPost]
        public async Task<IActionResult> SaveResult(int studySetId, int score, int total)
        {
            var studentId = _studentService.GetCurrentStudentId();
            if (studentId == null) return Unauthorized();

            // Lưu kết quả bài test vào lịch sử
            // Lưu ý: Mode MultipleChoice thường dùng để luyện tập, nhưng ta vẫn lưu lại progress
            // Truyền timeTaken = 0 (hoặc tính từ client nếu muốn), wrongTerms = rỗng (vì MC luyện tập không strict như Exam)
            try
            {
                // Kiểm tra xem Service của bạn dùng overload nào. 
                // Dựa vào các bước trước, tôi dùng overload đầy đủ nhất.
                await _studentService.SaveTestResultAsync(studentId, studySetId, score, total, 0, new List<string>());
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }

    public class ExamSubmissionRequest
    {
        public int StudySetId { get; set; }
        // FIX: Thêm TimeTaken
        public double TimeTaken { get; set; }
        public List<ExamQuestionViewModel> Questions { get; set; } = new();
        public List<ExamAnswerViewModel> Answers { get; set; } = new();
    }
    public class ExamAnswerViewModel { public int QuestionId { get; set; } public int? ExtraId { get; set; } public string? SelectedAnswer { get; set; } public string? WrittenAnswer { get; set; } }
    public class ExamQuestionResult { public int QuestionId { get; set; } public int FlashcardId { get; set; } public bool IsCorrect { get; set; } public string CorrectAnswer { get; set; } = string.Empty; }
}