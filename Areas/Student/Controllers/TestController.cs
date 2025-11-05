using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabCoursework.Services;

namespace VocabCoursework.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Policy = "StudentOnly")]
    public class TestController : Controller
    {
        private readonly IStudentService _studentService;

        public TestController(IStudentService studentService)
        {
            _studentService = studentService;
        }

        [HttpGet]
        public IActionResult Index(int studySetId)
        {
            ViewBag.StudySetId = studySetId;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> MultipleChoice(int studySetId, string mode = "Mixed")
        {
            try
            {
                // SỬA: Truyền mode vào service
                var test = await _studentService.GetMultipleChoiceTestAsync(studySetId, mode);
                return View(test);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index), new { studySetId });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Match(int studySetId)
        {
            try
            {
                var game = await _studentService.GetMatchGameAsync(studySetId, 6);
                return View(game);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index), new { studySetId });
            }
        }

        // API Endpoint chung cho cả 2 game
        [HttpPost]
        public async Task<IActionResult> RecordTestAnswer(string studentId, int flashcardId, bool isCorrect)
        {
            // Dùng chung logic với Learn Mode
            await _studentService.RecordLearnAnswerAsync(studentId, flashcardId, isCorrect);
            return Ok();
        }
    }
}