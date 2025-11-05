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

        // UC-HS-02 & UC-HS-05: Hiển thị Study Sets và Tiến độ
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
    }
}