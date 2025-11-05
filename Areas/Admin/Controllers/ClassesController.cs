namespace VocabCoursework.Areas.Admin.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using VocabCoursework.Models.ViewModels;
    using VocabCoursework.Services;
    using System.Threading.Tasks;
    using System.Linq;

    [Area("Admin")]
    [Authorize(Policy = "AdminOnly")]
    public class ClassesController : Controller
    {
        private readonly IAdminService _adminService;

        public ClassesController(IAdminService adminService)
        {
            _adminService = adminService;
        }

        public async Task<IActionResult> Index()
        {
            var classes = await _adminService.GetAllClassesAsync();
            var viewModels = classes.Select(c => new ClassViewModel
            {
                Id = c.Id,
                ClassName = c.ClassName,
                Description = c.Description ?? string.Empty,
                TeacherName = c.Teacher?.FullName ?? "N/A",
                StudentCount = c.AspNetUsers.Count
            });
            return View(viewModels);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new ClassViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ClassViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _adminService.CreateClassAsync(model);
                    TempData["Success"] = "Class created successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var classEntity = await _adminService.GetClassByIdAsync(id);
            if (classEntity == null) return NotFound();
            var model = new ClassViewModel
            {
                Id = classEntity.Id,
                ClassName = classEntity.ClassName,
                Description = classEntity.Description ?? string.Empty,
                TeacherId = classEntity.TeacherId!,
                SelectedStudentIds = classEntity.AspNetUsers.Select(u => u.Id).ToList()
            };
            ViewBag.Teachers = await _adminService.GetTeachersAsync();
            ViewBag.AvailableStudents = await _adminService.GetStudentsAsync();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ClassViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _adminService.UpdateClassAsync(id, model);
                    if (!string.IsNullOrEmpty(model.TeacherId))
                        await _adminService.AssignTeacherToClassAsync(id, model.TeacherId);
                    // Handle add/remove students
                    var currentStudents = (await _adminService.GetClassByIdAsync(id)).AspNetUsers.Select(u => u.Id).ToList();
                    var toAdd = model.SelectedStudentIds.Except(currentStudents).ToList();
                    var toRemove = currentStudents.Except(model.SelectedStudentIds).ToList();
                    await _adminService.AddStudentsToClassAsync(id, toAdd);
                    await _adminService.RemoveStudentsFromClassAsync(id, toRemove);
                    TempData["Success"] = "Class updated successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            ViewBag.Teachers = await _adminService.GetTeachersAsync();
            ViewBag.AvailableStudents = await _adminService.GetStudentsAsync();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _adminService.DeleteClassAsync(id);
                TempData["Success"] = "Class deleted successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }
    }
}