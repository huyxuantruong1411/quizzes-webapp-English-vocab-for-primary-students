using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabCoursework.Services;

namespace VocabCoursework.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = "AdminOnly")]
    public class BackupController : Controller
    {
        private readonly IBackupService _backupService;
        private readonly IServiceScopeFactory _scopeFactory;

        public BackupController(IBackupService backupService, IServiceScopeFactory scopeFactory)
        {
            _backupService = backupService;
            _scopeFactory = scopeFactory;
        }

        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> Restore()
        {
            try
            {
                var files = await _backupService.ListBackupsAsync();
                return View(files);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Không thể kết nối AWS S3: " + ex.Message;
                return View(new List<BackupFileViewModel>());
            }
        }

        [HttpPost]
        public IActionResult StartBackup()
        {
            // Chạy background task trong scope riêng
            _ = Task.Run(async () =>
            {
                using (var scope = _scopeFactory.CreateScope())
                {
                    var scopedService = scope.ServiceProvider.GetRequiredService<IBackupService>();
                    await scopedService.BackupDatabaseAsync();
                }
            });
            return Ok();
        }

        [HttpPost]
        public IActionResult StartRestore([FromBody] RestoreRequest request)
        {
            _ = Task.Run(async () =>
            {
                using (var scope = _scopeFactory.CreateScope())
                {
                    var scopedService = scope.ServiceProvider.GetRequiredService<IBackupService>();
                    await scopedService.RestoreDatabaseAsync(request.Key);
                }
            });
            return Ok();
        }

        [HttpPost]
        public async Task<IActionResult> DeleteBackups([FromBody] DeleteBackupRequest request)
        {
            await _backupService.DeleteBackupsAsync(request.Keys);
            return Json(new { success = true, message = "Đã xóa file thành công." });
        }
    }

    public class RestoreRequest { public string Key { get; set; } = ""; }
    public class DeleteBackupRequest { public List<string> Keys { get; set; } = new(); }
}