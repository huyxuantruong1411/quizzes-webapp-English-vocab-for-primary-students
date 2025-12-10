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

        // POST: /Teacher/Flashcards/SaveBulk
        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> SaveBulk([FromBody] BulkFlashcardRequest request)
        {
            try
            {
                var teacherId = _teacherService.GetCurrentTeacherId();
                if (!await _teacherService.VerifyStudySetOwnerAsync(request.StudySetId, teacherId!))
                {
                    return Json(new { success = false, message = "Unauthorized." });
                }

                var savedFlashcards = new List<object>();

                // Delete flashcards
                foreach (var id in request.DeletedIds ?? new List<int>())
                {
                    await _teacherService.DeleteFlashcardAsync(id);
                }

                // Create/Update flashcards
                foreach (var card in request.Flashcards ?? new List<BulkFlashcardItem>())
                {
                    if (string.IsNullOrWhiteSpace(card.Term) || string.IsNullOrWhiteSpace(card.Definition))
                        continue;

                    if (card.Id > 0)
                    {
                        // Update existing
                        var existing = await _teacherService.GetFlashcardByIdAsync(card.Id);
                        if (existing != null)
                        {
                            existing.Term = card.Term.Trim();
                            existing.Definition = card.Definition.Trim();
                            await _teacherService.UpdateFlashcardAsync(existing);
                            savedFlashcards.Add(new { id = existing.Id, term = existing.Term, definition = existing.Definition });
                        }
                    }
                    else
                    {
                        // Create new
                        var newCard = new Flashcard
                        {
                            StudySetId = request.StudySetId,
                            Term = card.Term.Trim(),
                            Definition = card.Definition.Trim()
                        };
                        await _teacherService.CreateFlashcardAsync(newCard);
                        savedFlashcards.Add(new { id = newCard.Id, term = newCard.Term, definition = newCard.Definition });
                    }
                }

                return Json(new { 
                    success = true, 
                    message = $"Saved {savedFlashcards.Count} flashcards successfully.",
                    flashcards = savedFlashcards
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ImportQuick(int studySetId, string importData)
        {
            if (string.IsNullOrWhiteSpace(importData)) return Json(new { success = false, message = "No data provided" });

            var lines = importData.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            int count = 0;
            foreach (var line in lines)
            {
                var parts = line.Split(new[] { '\t', ',' }, 2); // Split by Tab or Comma
                if (parts.Length == 2)
                {
                    var term = parts[0].Trim();
                    var def = parts[1].Trim();
                    if (!string.IsNullOrEmpty(term) && !string.IsNullOrEmpty(def))
                    {
                        await _teacherService.CreateFlashcardAsync(new Flashcard
                        {
                            StudySetId = studySetId,
                            Term = term,
                            Definition = def
                        });
                        count++;
                    }
                }
            }
            return Json(new { success = true, message = $"Imported {count} cards successfully." });
        }

        [HttpGet]
        public async Task<IActionResult> SuggestTerms(string query)
        {
            var terms = await _teacherService.SearchTermsAsync(query);
            return Json(terms);
        }

        [HttpGet]
        public async Task<IActionResult> SuggestDefs(string term)
        {
            var defs = await _teacherService.GetDefinitionsForTermAsync(term);
            return Json(defs);
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> UploadForPreview(IFormFile file, int studySetId)
        {
            if (file == null || file.Length == 0) return Json(new { success = false, message = "Please select a file." });

            var ext = Path.GetExtension(file.FileName).ToLower();
            if (ext != ".csv" && ext != ".txt") return Json(new { success = false, message = "Invalid file format. Only .csv and .txt are supported." });

            try
            {
                using var stream = file.OpenReadStream();
                var parsedData = await _teacherService.ParseFlashcardsAsync(stream, file.FileName, studySetId);

                if (parsedData == null || !parsedData.Any()) return Json(new { success = false, message = "No valid data found in file." });

                // Validate ban đầu
                var validatedData = await _teacherService.ValidateImportFlashcardsAsync(parsedData, studySetId);

                return Json(new { success = true, data = validatedData });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error processing file: " + ex.Message });
            }
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> ValidatePreview([FromBody] ImportValidationRequest request)
        {
            if (request.Flashcards == null) return Json(new { success = false, message = "No data." });

            try
            {
                var validated = await _teacherService.ValidateImportFlashcardsAsync(request.Flashcards, request.StudySetId);
                var errorCount = validated.Count(x => !x.IsValid);
                return Json(new { success = true, data = validated, hasErrors = errorCount > 0, message = errorCount > 0 ? $"Found {errorCount} issues." : "All good!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }

    public class BulkFlashcardRequest
    {
        public int StudySetId { get; set; }
        public List<BulkFlashcardItem> Flashcards { get; set; } = new();
        public List<int> DeletedIds { get; set; } = new();
    }

    public class BulkFlashcardItem
    {
        public int Id { get; set; }
        public string Term { get; set; } = string.Empty;
        public string Definition { get; set; } = string.Empty;
    }

    public class ImportValidationRequest
    {
        public int StudySetId { get; set; }
        public List<FlashcardImportPreview> Flashcards { get; set; } = new();
    }
}