using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabCoursework.Models.ViewModels;
using VocabCoursework.Services;
using System.Threading.Tasks;
using System.Linq;
using Newtonsoft.Json;

namespace VocabCoursework.Areas.Admin.Controllers
{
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

            // Lấy toàn bộ học sinh để JS xử lý phân loại
            ViewBag.AllStudents = await _adminService.GetAllStudentsWithClassInfoAsync();

            // MỚI: Lấy danh sách tất cả các lớp để hiển thị trong Filter
            var allClasses = await _adminService.GetAllClassesAsync();
            ViewBag.AllClassNames = allClasses
                .Where(c => c.Id != id) // Trừ lớp hiện tại
                .Select(c => c.ClassName)
                .OrderBy(n => n)
                .ToList();

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ClassViewModel model, string transferReasonsJson)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    // 1. Cập nhật thông tin cơ bản
                    await _adminService.UpdateClassAsync(id, model);
                    if (!string.IsNullOrEmpty(model.TeacherId))
                        await _adminService.AssignTeacherToClassAsync(id, model.TeacherId);

                    // 2. Xử lý danh sách học sinh
                    var currentStudents = (await _adminService.GetClassByIdAsync(id)).AspNetUsers.Select(u => u.Id).ToList();
                    var toAdd = model.SelectedStudentIds.Except(currentStudents).ToList();
                    var toRemove = currentStudents.Except(model.SelectedStudentIds).ToList();

                    await _adminService.AddStudentsToClassAsync(id, toAdd);
                    await _adminService.RemoveStudentsFromClassAsync(id, toRemove);

                    // 3. Xử lý Log lý do chuyển lớp (Nếu có)
                    if (!string.IsNullOrEmpty(transferReasonsJson))
                    {
                        // Ở đây bạn có thể Deserialize và lưu vào database
                        // Ví dụ: Dictionary<string, string> reasons = JsonConvert.DeserializeObject<...>(transferReasonsJson);
                        // _auditLogService.LogTransfers(reasons);

                        // Tạm thời log ra console hoặc bỏ qua nếu chưa có bảng Audit
                        Console.WriteLine("Transfer Reasons: " + transferReasonsJson);
                    }

                    TempData["Success"] = "Class updated successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            // Re-populate data nếu lỗi
            ViewBag.Teachers = await _adminService.GetTeachersAsync();
            ViewBag.AllStudents = await _adminService.GetAllStudentsWithClassInfoAsync();
            var allClasses = await _adminService.GetAllClassesAsync();
            ViewBag.AllClassNames = allClasses.Where(c => c.Id != id).Select(c => c.ClassName).ToList();

            return View(model);
        }

        // ... (Giữ nguyên các action Delete, Ajax khác) ...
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

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> DeleteAjax([FromBody] DeleteClassRequest request)
        {
            try
            {
                await _adminService.DeleteClassAsync(request.id);
                return Json(new { success = true, message = "Class deleted successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> CreateAjax([FromBody] ClassViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                return Json(new { success = false, message = string.Join(", ", errors) });
            }

            try
            {
                await _adminService.CreateClassAsync(model);
                var classes = await _adminService.GetAllClassesAsync();
                var newClass = classes.OrderByDescending(c => c.Id).First();
                return Json(new
                {
                    success = true,
                    message = "Class created successfully.",
                    classData = new
                    {
                        id = newClass.Id,
                        className = newClass.ClassName,
                        description = newClass.Description ?? "",
                        teacherName = newClass.Teacher?.FullName ?? "N/A",
                        studentCount = newClass.AspNetUsers.Count
                    }
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
    public class DeleteClassRequest
    {
        public int id { get; set; }
    }
}
