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
        private readonly UserManager<AspNetUser> _userManager; // THÊM

        public UsersController(IAdminService adminService, UserManager<AspNetUser> userManager) // SỬA
        {
            _adminService = adminService;
            _userManager = userManager; // THÊM
        }

        public async Task<IActionResult> Index()
        {
            var users = await _adminService.GetAllUsersAsync();
            var viewModels = new List<UserListViewModel>(); // Khởi tạo list

            // Sửa lại để dùng async/await
            foreach (var u in users.Where(u => u.Email != "admin@example.com"))
            {
                viewModels.Add(new UserListViewModel
                {
                    Id = u.Id,
                    FullName = u.FullName!,
                    Email = u.Email!,
                    Role = (await _userManager.GetRolesAsync(u)).FirstOrDefault() ?? "",
                    ClassName = u.Class?.ClassName ?? ""
                });
            }
            return View(viewModels);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Classes = await _adminService.GetAllClassesAsync(); // SỬA: Dùng _adminService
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
            ViewBag.Classes = await _adminService.GetAllClassesAsync(); // SỬA: Dùng _adminService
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
                Role = (await _userManager.GetRolesAsync(user)).FirstOrDefault()!, // Sửa .Result
                ClassId = user.ClassId
            };
            ViewBag.Classes = await _adminService.GetAllClassesAsync(); // SỬA: Dùng _adminService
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
            ViewBag.Classes = await _adminService.GetAllClassesAsync(); // SỬA: Dùng _adminService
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
    }
}