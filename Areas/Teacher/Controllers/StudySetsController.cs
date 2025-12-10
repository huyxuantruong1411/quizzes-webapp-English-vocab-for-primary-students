using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabCoursework.Models;
using VocabCoursework.Models.ViewModels;
using VocabCoursework.Services;

namespace VocabCoursework.Areas.Teacher.Controllers
{
    [Area("Teacher")]
    [Authorize(Policy = "TeacherOnly")]
    public class StudySetsController : Controller
    {
        private readonly ITeacherService _teacherService;

        public StudySetsController(ITeacherService teacherService)
        {
            _teacherService = teacherService;
        }

        public async Task<IActionResult> Index()
        {
            var teacherId = _teacherService.GetCurrentTeacherId();
            var studySets = await _teacherService.GetMyStudySetsAsync(teacherId!);
            return View(studySets);
        }

        public IActionResult Create()
        {
            return View(new StudySetViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(StudySetViewModel model)
        {
            if (ModelState.IsValid)
            {
                var teacherId = _teacherService.GetCurrentTeacherId();
                StudySet studySet = new StudySet { Title = model.Title };
                await _teacherService.CreateStudySetAsync(studySet, teacherId!);
                TempData["Success"] = "Study Set created successfully.";
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        public async Task<IActionResult> Edit(int id)
        {
            var teacherId = _teacherService.GetCurrentTeacherId();
            var studySet = await _teacherService.GetStudySetByIdAsync(id, teacherId!);
            if (studySet == null) return NotFound();

            var model = new StudySetViewModel { Id = studySet.Id, Title = studySet.Title };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, StudySetViewModel model)
        {
            if (id != model.Id) return NotFound();
            if (ModelState.IsValid)
            {
                var teacherId = _teacherService.GetCurrentTeacherId();
                var studySetEntity = await _teacherService.GetStudySetByIdAsync(id, teacherId!);
                if (studySetEntity == null) return NotFound();

                studySetEntity.Title = model.Title;
                await _teacherService.UpdateStudySetAsync(studySetEntity, teacherId!);
                TempData["Success"] = "Updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var teacherId = _teacherService.GetCurrentTeacherId();
            await _teacherService.DeleteStudySetAsync(id, teacherId!);
            TempData["Success"] = "Deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Assign(int id)
        {
            var teacherId = _teacherService.GetCurrentTeacherId();
            var studySet = await _teacherService.GetStudySetByIdAsync(id, teacherId!);
            if (studySet == null) return NotFound();

            var myClasses = await _teacherService.GetMyClassesAsync(teacherId!);
            var assignedClassIds = await _teacherService.GetAssignedClassIdsAsync(id);

            var model = new AssignStudySetViewModel
            {
                StudySetId = id,
                StudySetTitle = studySet.Title,
                Classes = myClasses.Select(c => new ClassCheckboxItem
                {
                    ClassId = c.Id,
                    ClassName = c.ClassName,
                    IsAssigned = assignedClassIds.Contains(c.Id)
                }).ToList()
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(AssignStudySetViewModel model)
        {
            // Lấy các ID của class được check
            var selectedClassIds = model.Classes.Where(c => c.IsAssigned).Select(c => c.ClassId).ToList();

            await _teacherService.UpdateStudySetAssignmentsAsync(model.StudySetId, selectedClassIds);
            TempData["Success"] = "Assignments updated successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}