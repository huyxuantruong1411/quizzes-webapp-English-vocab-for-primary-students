using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabCoursework.Models;
using VocabCoursework.Models.ViewModels; // <-- THÊM USING NÀY
using VocabCoursework.Services;

namespace VocabCoursework.Areas.Teacher.Controllers
{
    [Area("Teacher")]
    [Authorize(Policy = "TeacherOnly")]
    public class FlashcardsController : Controller
    {
        private readonly ITeacherService _teacherService;

        public FlashcardsController(ITeacherService teacherService)
        {
            _teacherService = teacherService;
        }

        // GET: /Teacher/Flashcards?studySetId=5
        public async Task<IActionResult> Index(int studySetId)
        {
            var teacherId = _teacherService.GetCurrentTeacherId();
            if (!await _teacherService.VerifyStudySetOwnerAsync(studySetId, teacherId!))
            {
                return Forbid();
            }

            var flashcards = await _teacherService.GetFlashcardsForSetAsync(studySetId, teacherId!);
            var studySet = await _teacherService.GetStudySetByIdAsync(studySetId, teacherId!);

            ViewBag.StudySetId = studySetId;
            ViewBag.StudySetTitle = studySet?.Title;
            return View(flashcards);
        }

        // POST: /Teacher/Flashcards/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(FlashcardViewModel model)
        {
            if (ModelState.IsValid)
            {
                var teacherId = _teacherService.GetCurrentTeacherId();
                if (!await _teacherService.VerifyStudySetOwnerAsync(model.StudySetId, teacherId!))
                {
                    return Forbid();
                }

                // SỬA: Map ViewModel sang Entity
                Flashcard flashcard = new Flashcard
                {
                    StudySetId = model.StudySetId,
                    Term = model.Term,
                    Definition = model.Definition
                };

                await _teacherService.CreateFlashcardAsync(flashcard);
                TempData["Success"] = "Flashcard created.";
                return RedirectToAction(nameof(Index), new { studySetId = model.StudySetId });
            }
            TempData["Error"] = "Failed to create flashcard. Check term and definition.";
            return RedirectToAction(nameof(Index), new { studySetId = model.StudySetId });
        }

        // GET: /Teacher/Flashcards/GetFlashcardJson/123
        public async Task<IActionResult> GetFlashcardJson(int id)
        {
            var card = await _teacherService.GetFlashcardByIdAsync(id);
            var teacherId = _teacherService.GetCurrentTeacherId();
            if (card == null || !await _teacherService.VerifyStudySetOwnerAsync(card.StudySetId, teacherId!))
            {
                return NotFound();
            }
            return Json(card);
        }

        // POST: /Teacher/Flashcards/Edit/123
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(FlashcardViewModel model) // SỬA: Dùng ViewModel
        {
            if (ModelState.IsValid)
            {
                var teacherId = _teacherService.GetCurrentTeacherId();
                if (!await _teacherService.VerifyStudySetOwnerAsync(model.StudySetId, teacherId!))
                {
                    return Forbid();
                }

                // SỬA: Lấy Entity và Map từ ViewModel
                var flashcard = await _teacherService.GetFlashcardByIdAsync(model.Id);
                if (flashcard == null) return NotFound();

                flashcard.Term = model.Term;
                flashcard.Definition = model.Definition;

                await _teacherService.UpdateFlashcardAsync(flashcard);
                TempData["Success"] = "Flashcard updated.";
                return RedirectToAction(nameof(Index), new { studySetId = model.StudySetId });
            }
            TempData["Error"] = "Failed to update flashcard.";
            return RedirectToAction(nameof(Index), new { studySetId = model.StudySetId });
        }

        // POST: /Teacher/Flashcards/Delete/123
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var card = await _teacherService.GetFlashcardByIdAsync(id);
            if (card == null) return NotFound();

            var teacherId = _teacherService.GetCurrentTeacherId();
            if (!await _teacherService.VerifyStudySetOwnerAsync(card.StudySetId, teacherId!))
            {
                return Forbid();
            }

            await _teacherService.DeleteFlashcardAsync(id);
            TempData["Success"] = "Flashcard deleted.";
            return RedirectToAction(nameof(Index), new { studySetId = card.StudySetId });
        }
    }
}