using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using VocabCoursework.Models;
using VocabCoursework.Models.ViewModels;
using VocabCoursework.Services;
using System.Linq;
using System.Collections.Generic;

namespace VocabCoursework.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = "AdminOnly")]
    public class UsersController : Controller
    {
        private readonly IAdminService _adminService;
        private readonly UserManager<AspNetUser> _userManager;
        private readonly VocabularyDBContext _context;

        public UsersController(IAdminService adminService, UserManager<AspNetUser> userManager, VocabularyDBContext context)
        {
            _adminService = adminService;
            _userManager = userManager;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var users = await _adminService.GetAllUsersAsync();
            var viewModels = new List<UserListViewModel>();

            foreach (var u in users.Where(u => u.Email != "admin@example.com"))
            {
                var role = (await _userManager.GetRolesAsync(u)).FirstOrDefault() ?? "";
                string displayClassInfo = "";
                if (role == "Teacher")
                {
                    var classCount = u.Classes.Count;
                    if (classCount > 0)
                        displayClassInfo = classCount == 1 ? u.Classes.First().ClassName : $"{classCount} Classes Assigned";
                    else
                        displayClassInfo = "No Classes Assigned";
                }
                else
                {
                    displayClassInfo = u.Class?.ClassName ?? "";
                }

                viewModels.Add(new UserListViewModel
                {
                    Id = u.Id,
                    FullName = u.FullName!,
                    Email = u.Email!,
                    Role = role,
                    ClassName = displayClassInfo
                });
            }

            var allClasses = await _adminService.GetAllClassesAsync();
            ViewBag.ClassNames = allClasses.Select(c => c.ClassName).OrderBy(n => n).ToList();

            return View(viewModels);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Classes = await _adminService.GetAllClassesAsync();
            return View(new CreateUserViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateUserViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _adminService.CreateUserAsync(model);
                    TempData["Success"] = "User created successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            ViewBag.Classes = await _adminService.GetAllClassesAsync();
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var user = await _adminService.GetUserByIdAsync(id);
            if (user == null) return NotFound();
            var model = new EditUserViewModel
            {
                Id = user.Id,
                FullName = user.FullName!,
                Email = user.Email!,
                Role = (await _userManager.GetRolesAsync(user)).FirstOrDefault()!,
                ClassId = user.ClassId
            };
            ViewBag.Classes = await _adminService.GetAllClassesAsync();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, EditUserViewModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _adminService.UpdateUserAsync(id, model);
                    TempData["Success"] = "User updated successfully.";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            ViewBag.Classes = await _adminService.GetAllClassesAsync();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            try
            {
                await _adminService.DeleteUserAsync(id);
                TempData["Success"] = "User deleted successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> DeleteAjax([FromBody] DeleteRequest request)
        {
            try
            {
                await _adminService.DeleteUserAsync(request.id);
                return Json(new { success = true, message = "User deleted successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> ResetPasswordAjax([FromBody] DeleteRequest request)
        {
            try
            {
                var tempPassword = await _adminService.ResetUserPasswordAsync(request.id);
                return Json(new { success = true, message = $"Password reset successfully.", tempPassword = tempPassword });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> CreateAjax([FromBody] CreateUserViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                return Json(new { success = false, message = string.Join(", ", errors) });
            }

            try
            {
                await _adminService.CreateUserAsync(model);
                var user = await _adminService.GetUserByIdAsync((await _adminService.GetAllUsersAsync()).Last().Id);
                var role = (await _userManager.GetRolesAsync(user!)).FirstOrDefault() ?? "";
                return Json(new
                {
                    success = true,
                    message = "User created successfully.",
                    user = new
                    {
                        id = user!.Id,
                        fullName = user.FullName,
                        email = user.Email,
                        role = role,
                        className = user.Class?.ClassName ?? ""
                    }
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> EditAjax([FromBody] EditUserViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                return Json(new { success = false, message = string.Join(", ", errors) });
            }

            try
            {
                await _adminService.UpdateUserAsync(model.Id, model);
                var user = await _adminService.GetUserByIdAsync(model.Id);
                var role = (await _userManager.GetRolesAsync(user!)).FirstOrDefault() ?? "";
                return Json(new
                {
                    success = true,
                    message = "User updated successfully.",
                    user = new
                    {
                        id = user!.Id,
                        fullName = user.FullName,
                        email = user.Email,
                        role = role,
                        className = user.Class?.ClassName ?? ""
                    }
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> ImportUsers(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return Json(new { success = false, message = "No file uploaded." });

            if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                return Json(new { success = false, message = "Only CSV files are supported." });

            try
            {
                using var stream = file.OpenReadStream();
                var result = await _adminService.ImportUsersFromCsvAsync(stream);

                var message = $"Import completed: {result.SuccessCount} users created successfully.";
                if (result.ErrorCount > 0)
                    message += $" {result.ErrorCount} errors occurred.";

                return Json(new
                {
                    success = result.SuccessCount > 0,
                    message = message,
                    successCount = result.SuccessCount,
                    errorCount = result.ErrorCount,
                    errors = result.Errors.Take(10).ToList()
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Import failed: {ex.Message}" });
            }
        }

        [HttpGet]
        public async Task<IActionResult> DetailsAjax(string id)
        {
            var user = await _adminService.GetUserByIdAsync(id);
            if (user == null) return NotFound();

            var role = (await _userManager.GetRolesAsync(user)).FirstOrDefault();
            ViewBag.Role = role;

            if (role == "Teacher")
            {
                ViewBag.AssignedClasses = await _context.Classes.Where(c => c.TeacherId == id).ToListAsync();
                ViewBag.CreatedSets = await _context.StudySets.Where(s => s.CreatorId == id).CountAsync();
            }
            else if (role == "Student")
            {
                var progress = await _context.StudentProgresses
                    .Where(p => p.StudentId == id)
                    .Include(p => p.StudySet)
                    .ToListAsync();
                ViewBag.StudentProgress = progress;
            }

            return PartialView("_UserDetailsPartial", user);
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> UploadCsvForPreview(IFormFile file)
        {
            // Check File Extension (Server side backup)
            if (file == null || file.Length == 0)
                return Json(new { success = false, message = "Please select a file." });

            if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                return Json(new { success = false, message = "Invalid file format. Only .csv files are supported." });

            try
            {
                using var stream = file.OpenReadStream();
                using var reader = new StreamReader(stream);

                // CHECK SCHEMA HEADER
                var headerLine = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(headerLine))
                    return Json(new { success = false, message = "File is empty." });

                // Chuẩn hóa header để so sánh (xóa khoảng trắng, không phân biệt hoa thường)
                var expectedHeader = "FullName,Email,Password,Role,ClassName";
                var normalizedHeader = headerLine.Replace(" ", "").Replace("\"", "").Trim();
                var normalizedExpected = expectedHeader.Replace(" ", "").Replace("\"", "").Trim();

                if (!string.Equals(normalizedHeader, normalizedExpected, StringComparison.OrdinalIgnoreCase))
                {
                    return Json(new { success = false, message = $"Invalid CSV Schema.\nExpected: {expectedHeader}\nFound: {headerLine}" });
                }

                // Reset stream về đầu để Parser đọc lại từ đầu
                // Lưu ý: Request.Body stream không seek được, nên ta copy sang MemoryStream
                using var memoryStream = new MemoryStream();
                await file.CopyToAsync(memoryStream);
                memoryStream.Position = 0;

                var data = await _adminService.ParseUsersFromCsvAsync(memoryStream);

                if (data == null || !data.Any())
                    return Json(new { success = false, message = "No valid data found in CSV." });

                return Json(new { success = true, data = data });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error processing file: " + ex.Message });
            }
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> SaveImportedUsers([FromBody] List<UserImportPreviewModel> users)
        {
            if (users == null || !users.Any()) return Json(new { success = false, message = "List is empty." });

            try
            {
                var result = await _adminService.ImportUsersListAsync(users);
                return Json(new
                {
                    success = true,
                    // SỬA TẠI ĐÂY: Tiếng Anh
                    message = $"Successfully imported {result.SuccessCount} users. Failed: {result.ErrorCount}",
                    errors = result.Errors
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "System Error: " + ex.Message });
            }
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> ValidateImport([FromBody] List<UserImportPreviewModel> users)
        {
            if (users == null || !users.Any()) return Json(new { success = false, message = "List is empty." });

            try
            {
                // Gọi Service kiểm tra DB
                var validatedList = await _adminService.ValidateImportDataAsync(users);

                // Đếm số lỗi
                var errorCount = validatedList.Count(u => !u.IsValid);

                return Json(new
                {
                    success = true,
                    data = validatedList,
                    message = errorCount > 0 ? $"Found {errorCount} conflicts/errors." : "All data looks good!",
                    hasErrors = errorCount > 0
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }

    public class DeleteRequest
    {
        public string id { get; set; } = string.Empty;
    }
}