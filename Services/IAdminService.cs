namespace VocabCoursework.Services
{
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using VocabCoursework.Models;
    using VocabCoursework.Models.ViewModels;

    public interface IAdminService
    {
        Task CreateUserAsync(CreateUserViewModel model);
        Task UpdateUserAsync(string id, EditUserViewModel model);
        Task DeleteUserAsync(string id);
        Task<IEnumerable<AspNetUser>> GetAllUsersAsync();
        Task<AspNetUser?> GetUserByIdAsync(string id);
        Task<IEnumerable<AspNetUser>> GetTeachersAsync();
        Task<IEnumerable<AspNetUser>> GetStudentsAsync();
        // For classes
        Task CreateClassAsync(ClassViewModel model);
        Task UpdateClassAsync(int id, ClassViewModel model);
        Task DeleteClassAsync(int id);
        Task<IEnumerable<Class>> GetAllClassesAsync();
        Task<Class> GetClassByIdAsync(int id);
        Task AssignTeacherToClassAsync(int classId, string teacherId);
        Task AddStudentsToClassAsync(int classId, List<string> studentIds);
        Task RemoveStudentsFromClassAsync(int classId, List<string> studentIds);
    }
}