namespace VocabCoursework.Controllers
{
    using System.Diagnostics;
    using Microsoft.AspNetCore.Mvc;
    using VocabCoursework.Models;
    using Microsoft.AspNetCore.Authorization; // << THÊM MỚI

    [Authorize] // << THÊM MỚI: Yêu cầu đăng nhập cho TOÀN BỘ controller này
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index()
        {
            // Kiểm tra xem user đã đăng nhập chưa và có vai trò gì
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole("Admin"))
                {
                    return RedirectToAction("Index", "Home", new { area = "Admin" });
                }

                if (User.IsInRole("Teacher"))
                {
                    return RedirectToAction("Index", "Home", new { area = "Teacher" });
                }

                if (User.IsInRole("Student"))
                {
                    return RedirectToAction("Index", "Home", new { area = "Student" });
                }
            }

            // Nếu user chưa đăng nhập, hoặc đăng nhập nhưng không có role (ví dụ)
            // thì trả về trang "Welcome" bình thường.
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        [AllowAnonymous] // << Cho phép trang Error
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}