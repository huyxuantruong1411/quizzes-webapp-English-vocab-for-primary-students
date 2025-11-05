namespace VocabCoursework.Areas.Admin.Controllers
{
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;
    using VocabCoursework.Services;
    using System.Threading.Tasks;

    [Area("Admin")]
    [Authorize(Policy = "AdminOnly")]
    public class HomeController : Controller
    {
        private readonly IAdminService _adminService;

        public HomeController(IAdminService adminService)
        {
            _adminService = adminService;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.UserCount = (await _adminService.GetAllUsersAsync()).Count();
            ViewBag.TeacherCount = (await _adminService.GetTeachersAsync()).Count();
            ViewBag.StudentCount = (await _adminService.GetStudentsAsync()).Count();
            ViewBag.ClassCount = (await _adminService.GetAllClassesAsync()).Count();
            return View();
        }
    }
}