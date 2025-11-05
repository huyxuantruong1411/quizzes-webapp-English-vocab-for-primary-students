using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabCoursework.Services;

namespace VocabCoursework.Areas.Teacher.Controllers
{
    [Area("Teacher")]
    [Authorize(Policy = "TeacherOnly")]
    public class HomeController : Controller
    {
        private readonly ITeacherService _teacherService;

        public HomeController(ITeacherService teacherService)
        {
            _teacherService = teacherService;
        }

        // UC-GV-01 (Đăng nhập) dẫn đến đây
        public async Task<IActionResult> Index()
        {
            var teacherId = _teacherService.GetCurrentTeacherId();
            ViewBag.StudySetCount = (await _teacherService.GetMyStudySetsAsync(teacherId!)).Count();
            if (teacherId == null) return Challenge();
            var myClasses = await _teacherService.GetMyClassesAsync(teacherId);
            ViewBag.ClassCount = myClasses.Count();
            ViewBag.StudentCount = myClasses.Sum(c => c.AspNetUsers.Count);

            return View();
        }
    }
}