using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabCoursework.Services;

namespace VocabCoursework.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Policy = "StudentOnly")]
    public class LearnController : Controller
    {
        private readonly IStudentService _studentService;

        public LearnController(IStudentService studentService)
        {
            _studentService = studentService;
        }

        // UC-HS-03: Bắt đầu phiên "Learn"
        [HttpGet]
        public async Task<IActionResult> Index(int studySetId)
        {
            var studentId = _studentService.GetCurrentStudentId();
            if (studentId == null) return Challenge();

            var sessionCards = await _studentService.GetLearnSessionAsync(studySetId, studentId);

            if (!sessionCards.Any())
            {
                TempData["Success"] = "Congratulations! You have mastered all cards in this set.";
                return RedirectToAction("Index", "Home", new { area = "Student" });
            }

            ViewBag.StudySetId = studySetId;
            return View(sessionCards);
        }

        // API Endpoint cho JS
        [HttpPost]
        public async Task<IActionResult> RecordAnswer(string studentId, int flashcardId, bool isCorrect)
        {
            await _studentService.RecordLearnAnswerAsync(studentId, flashcardId, isCorrect);
            return Ok();
        }
    }
}