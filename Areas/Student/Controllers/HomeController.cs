using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabCoursework.Services;

namespace VocabCoursework.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Policy = "StudentOnly")]
    public class HomeController : Controller
    {
        private readonly IStudentService _studentService;

        public HomeController(IStudentService studentService)
        {
            _studentService = studentService;
        }

        public async Task<IActionResult> Index()
        {
            var studentId = _studentService.GetCurrentStudentId();
            if (studentId == null) return Challenge();

            var student = await _studentService.GetStudentWithClassAsync(studentId);
            if (student?.ClassId == null)
            {
                ViewBag.ErrorMessage = "You are not assigned to any class. Please contact your administrator.";
                return View(new List<VocabCoursework.Models.StudentProgress>());
            }

            ViewBag.ClassName = student.Class?.ClassName;
            var progress = await _studentService.GetMyProgressAsync(studentId);

            return View(progress);
        }

        [HttpGet]
        public async Task<IActionResult> GetWeakTerms(int studySetId)
        {
            var studentId = _studentService.GetCurrentStudentId();
            if (studentId == null) return Unauthorized();

            var data = await _studentService.GetTopMissedTermsAsync(studentId, studySetId);
            return Json(new { success = true, data = data });
        }
    }
}