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

        // GET: /Teacher/StudySets
        public async Task<IActionResult> Index() // [cite: 417-418]
        {
            var teacherId = _teacherService.GetCurrentTeacherId();
            var studySets = await _teacherService.GetMyStudySetsAsync(teacherId!);
            return View(studySets);
        }

        // GET: /Teacher/StudySets/Create
        public IActionResult Create()
        {
            // SỬA: Dùng ViewModel
            return View(new StudySetViewModel());
        }

        // POST: /Teacher/StudySets/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(StudySetViewModel model) // SỬA: Dùng ViewModel
        {
            if (ModelState.IsValid)
            {
                var teacherId = _teacherService.GetCurrentTeacherId();

                // SỬA: Map ViewModel sang Entity
                StudySet studySet = new StudySet
                {
                    Title = model.Title
                    // CreatorId sẽ được service gán
                };

                await _teacherService.CreateStudySetAsync(studySet, teacherId!);
                TempData["Success"] = "Study Set created successfully.";
                return RedirectToAction(nameof(Index));
            }
            return View(model); // SỬA: Trả về ViewModel 
        }

        // GET: /Teacher/StudySets/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var teacherId = _teacherService.GetCurrentTeacherId();
            var studySet = await _teacherService.GetStudySetByIdAsync(id, teacherId!);
            if (studySet == null) return NotFound();

            // SỬA: Map Entity sang ViewModel
            var model = new StudySetViewModel
            {
                Id = studySet.Id,
                Title = studySet.Title
            };
            return View(model); // SỬA: Trả về ViewModel
        }

        // POST: /Teacher/StudySets/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, StudySetViewModel model) // SỬA: Dùng ViewModel
        {
            if (id != model.Id) return NotFound();

            if (ModelState.IsValid) // Giờ sẽ pass
            {
                try
                {
                    var teacherId = _teacherService.GetCurrentTeacherId();

                    // SỬA: Lấy entity từ DB và cập nhật từ ViewModel
                    var studySetEntity = await _teacherService.GetStudySetByIdAsync(id, teacherId!);
                    if (studySetEntity == null) return NotFound();

                    studySetEntity.Title = model.Title;

                    await _teacherService.UpdateStudySetAsync(studySetEntity, teacherId!);
                    TempData["Success"] = "Study Set updated successfully.";
                }
                catch (Exception)
                {
                    TempData["Error"] = "Failed to update Study Set.";
                }
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        // POST: /Teacher/StudySets/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var teacherId = _teacherService.GetCurrentTeacherId();
                await _teacherService.DeleteStudySetAsync(id, teacherId!);
                TempData["Success"] = "Study Set deleted successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Failed to delete: " + ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }
    }
}