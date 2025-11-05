using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabCoursework.Services;

namespace VocabCoursework.Areas.Teacher.Controllers
{
    [Area("Teacher")]
    [Authorize(Policy = "TeacherOnly")]
    public class ProgressController : Controller
    {
        private readonly ITeacherService _teacherService;

        public ProgressController(ITeacherService teacherService)
        {
            _teacherService = teacherService;
        }

        // UC-GV-04: Xem danh sách lớp
        // GET: /Teacher/Progress
        public async Task<IActionResult> Index()
        {
            var teacherId = _teacherService.GetCurrentTeacherId();
            var classes = await _teacherService.GetMyClassesAsync(teacherId!);
            return View(classes);
        }

        // UC-GV-05: Xem tiến độ lớp
        // GET: /Teacher/Progress/ClassDetails/1
        public async Task<IActionResult> ClassDetails(int id)
        {
            var teacherId = _teacherService.GetCurrentTeacherId();
            var classDetails = await _teacherService.GetClassDetailsAsync(id, teacherId!);

            if (classDetails == null) return Forbid();

            return View(classDetails);
        }

        // AJAX Endpoint cho Chart.js
        // GET: /Teacher/Progress/GetStudentChartData?studentId=...&classId=...
        public async Task<IActionResult> GetStudentChartData(string studentId, int classId)
        {
            var data = await _teacherService.GetStudentProgressChartDataAsync(studentId, classId);
            return Json(data);
        }
    }
}