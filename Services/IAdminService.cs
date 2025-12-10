using System.Collections.Generic;
using System.Threading.Tasks;
using VocabCoursework.Models;
using VocabCoursework.Models.ViewModels;

namespace VocabCoursework.Services
{
    public interface IAdminService
    {
        Task CreateUserAsync(CreateUserViewModel model);
        Task UpdateUserAsync(string id, EditUserViewModel model);
        Task DeleteUserAsync(string id);
        Task<IEnumerable<AspNetUser>> GetAllUsersAsync();
        Task<AspNetUser?> GetUserByIdAsync(string id);
        Task<IEnumerable<AspNetUser>> GetTeachersAsync();
        Task<IEnumerable<AspNetUser>> GetStudentsAsync();

        // Classes
        Task CreateClassAsync(ClassViewModel model);
        Task UpdateClassAsync(int id, ClassViewModel model);
        Task DeleteClassAsync(int id);
        Task<IEnumerable<Class>> GetAllClassesAsync();
        Task<Class> GetClassByIdAsync(int id);
        Task AssignTeacherToClassAsync(int classId, string teacherId);
        Task AddStudentsToClassAsync(int classId, List<string> studentIds);
        Task RemoveStudentsFromClassAsync(int classId, List<string> studentIds);

        Task<string> ResetUserPasswordAsync(string userId);
        Task<BulkImportResult> ImportUsersFromCsvAsync(Stream csvStream);

        // NEW METHOD
        Task<IEnumerable<AspNetUser>> GetAllStudentsWithClassInfoAsync();
        Task<List<UserImportPreviewModel>> ParseUsersFromCsvAsync(Stream csvStream);
        Task<BulkImportResult> ImportUsersListAsync(List<UserImportPreviewModel> users);
        Task<List<UserImportPreviewModel>> ValidateImportDataAsync(List<UserImportPreviewModel> users);
        Task<List<string>> GetAllClassNamesAsync();
    }

    public class BulkImportResult
    {
        public int SuccessCount { get; set; }
        public int ErrorCount { get; set; }
        public List<string> Errors { get; set; } = new();
    }

    public class UserImportPreviewModel
    {
        public string TempId { get; set; } = Guid.NewGuid().ToString(); // ID tạm để quản lý trên UI
        public string FullName { get; set; } = "";
        public string Email { get; set; } = "";
        public string Password { get; set; } = ""; // Cho phép nhập pass thô
        public string Role { get; set; } = ""; // "Student" hoặc "Teacher"
        public string ClassName { get; set; } = ""; // Tên lớp (nếu là Student)

        // Các flag lỗi để UI highlight (Server validate sơ bộ)
        public bool IsValid { get; set; } = true;
        public string ErrorMessage { get; set; } = "";
    }
}