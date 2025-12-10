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

        public async Task<IActionResult> Index()
        {
            var teacherId = _teacherService.GetCurrentTeacherId();
            var classes = await _teacherService.GetMyClassesAsync(teacherId!);
            return View(classes);
        }

        public async Task<IActionResult> ClassDetails(int id)
        {
            var teacherId = _teacherService.GetCurrentTeacherId();
            var classDetails = await _teacherService.GetClassDetailsAsync(id, teacherId!);
            if (classDetails == null) return Forbid();
            return View(classDetails);
        }

        // --- NEW API ENDPOINT FOR DASHBOARD ---
        [HttpGet]
        public async Task<IActionResult> GetClassAnalyticsData(int classId, int? studySetId)
        {
            try
            {
                var data = await _teacherService.GetClassAnalyticsAsync(classId, studySetId);
                return Json(new { success = true, data = data });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
        // --------------------------------------

        [HttpGet]
        public async Task<IActionResult> GetStudentChartData(string studentId, int classId, int? studySetId = null)
        {
            object data;
            if (studySetId.HasValue && studySetId.Value > 0)
            {
                data = await _teacherService.GetStudentProgressChartDataForSetAsync(studentId, studySetId.Value);
            }
            else
            {
                data = await _teacherService.GetStudentProgressChartDataAsync(studentId, classId);
            }
            return Json(data);
        }

        [HttpGet]
        public async Task<IActionResult> Analytics(int studySetId)
        {
            var teacherId = _teacherService.GetCurrentTeacherId();
            var studySet = await _teacherService.GetStudySetByIdAsync(studySetId, teacherId!);
            if (studySet == null) return NotFound();
            var missedTerms = await _teacherService.GetMostMissedTermsAsync(studySetId);
            ViewBag.StudySetTitle = studySet.Title;
            ViewBag.MissedTerms = missedTerms;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> ExportClassReport(int classId)
        {
            var teacherId = _teacherService.GetCurrentTeacherId();
            var classInfo = await _teacherService.GetClassDetailsAsync(classId, teacherId!);
            if (classInfo == null) return NotFound();

            var csv = new System.Text.StringBuilder();
            csv.AppendLine("Student Name,Email,Study Set,Mastery (%)");

            foreach (var student in classInfo.AspNetUsers)
            {
                foreach (var progress in student.StudentProgresses)
                {
                    if (progress.StudySet != null)
                    {
                        csv.AppendLine($"\"{student.FullName}\",\"{student.Email}\",\"{progress.StudySet.Title}\",{progress.MasteryPercentage}");
                    }
                }
            }

            return File(System.Text.Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"Report_{classInfo.ClassName}.csv");
        }
    }
}