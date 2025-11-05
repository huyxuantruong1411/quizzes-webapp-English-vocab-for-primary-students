namespace VocabCoursework.Services
{
    using BCrypt.Net;
    using Microsoft.EntityFrameworkCore;
    using VocabCoursework.Models;
    using VocabCoursework.Models.ViewModels;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Microsoft.AspNetCore.Identity;

    public class AdminService : IAdminService
    {
        private readonly VocabularyDBContext _context;
        private readonly UserManager<AspNetUser> _userManager;
        private readonly RoleManager<AspNetRole> _roleManager;

        public AdminService(VocabularyDBContext context, UserManager<AspNetUser> userManager, RoleManager<AspNetRole> roleManager)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task CreateUserAsync(CreateUserViewModel model)
        {
            if (await _userManager.FindByEmailAsync(model.Email) != null)
            {
                throw new Exception("Email already exists.");
            }

            var user = new AspNetUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName,
                ForcePasswordChange = true, // Bắt buộc đổi pass lần đầu
                ClassId = model.Role == "Student" ? model.ClassId : null
            };

            // SỬA: Dùng _userManager.CreateAsync để hash mật khẩu tự động
            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                // Ném lỗi nếu tạo thất bại (ví dụ: pass quá yếu)
                throw new Exception(string.Join(", ", result.Errors.Select(e => e.Description)));
            }

            // Chỉ thêm Role SAU KHI user đã được tạo thành công
            await _userManager.AddToRoleAsync(user, model.Role);
        }

        public async Task UpdateUserAsync(string id, EditUserViewModel model)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) throw new Exception("User not found.");

            // Cập nhật thông tin cơ bản
            user.FullName = model.FullName;
            user.ClassId = model.Role == "Student" ? model.ClassId : null;

            // SỬA: Dùng API của UserManager để cập nhật Email/UserName
            var emailToken = await _userManager.GenerateChangeEmailTokenAsync(user, model.Email);
            await _userManager.ChangeEmailAsync(user, model.Email, emailToken);
            await _userManager.SetUserNameAsync(user, model.Email); // Đảm bảo UserName = Email

            // SỬA: Cập nhật Role (nếu thay đổi)
            var currentRoles = await _userManager.GetRolesAsync(user);
            var currentRole = currentRoles.FirstOrDefault();
            if (currentRole != model.Role)
            {
                if (currentRole != null)
                {
                    await _userManager.RemoveFromRoleAsync(user, currentRole);
                }
                await _userManager.AddToRoleAsync(user, model.Role);
            }

            // SỬA: Cập nhật mật khẩu (chỉ khi được nhập)
            if (!string.IsNullOrEmpty(model.Password))
            {
                // Xóa pass cũ và thêm pass mới để reset
                var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
                var passResult = await _userManager.ResetPasswordAsync(user, resetToken, model.Password);
                if (!passResult.Succeeded)
                {
                    throw new Exception("Failed to update password: " + string.Join(", ", passResult.Errors.Select(e => e.Description)));
                }
            }
        }

        public async Task DeleteUserAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return;
            // Check if Teacher with classes
            if (await _userManager.IsInRoleAsync(user, "Teacher") && _context.Classes.Any(c => c.TeacherId == id))
                throw new Exception("Cannot delete Teacher with assigned classes.");
            await _userManager.DeleteAsync(user);
        }

        public async Task<IEnumerable<AspNetUser>> GetAllUsersAsync()
        {
            return await _context.Users.Include(u => u.Class).ToListAsync();
        }

        public async Task<AspNetUser?> GetUserByIdAsync(string id)
        {
            return await _context.Users.Include(u => u.Class).FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<IEnumerable<AspNetUser>> GetTeachersAsync()
        {
            return await _userManager.GetUsersInRoleAsync("Teacher");
        }

        public async Task<IEnumerable<AspNetUser>> GetStudentsAsync()
        {
            return await _userManager.GetUsersInRoleAsync("Student");
        }

        // Classes methods
        public async Task CreateClassAsync(ClassViewModel model)
        {
            if (_context.Classes.Any(c => c.ClassName == model.ClassName))
                throw new Exception("Class name exists.");
            var classEntity = new Class { ClassName = model.ClassName, Description = model.Description };
            _context.Classes.Add(classEntity);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateClassAsync(int id, ClassViewModel model)
        {
            var classEntity = await _context.Classes.FindAsync(id);
            if (classEntity == null) throw new Exception("Class not found.");
            classEntity.ClassName = model.ClassName;
            classEntity.Description = model.Description;
            await _context.SaveChangesAsync();
        }

        public async Task DeleteClassAsync(int id)
        {
            var classEntity = await _context.Classes.Include(c => c.AspNetUsers).FirstOrDefaultAsync(c => c.Id == id);
            if (classEntity == null) return;
            if (classEntity.AspNetUsers.Any())
                throw new Exception("Cannot delete class with students.");
            _context.Classes.Remove(classEntity);
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<Class>> GetAllClassesAsync()
        {
            // SỬA: Thêm .Include(c => c.AspNetUsers) để đếm số lượng student
            return await _context.Classes
                .Include(c => c.Teacher)
                .Include(c => c.AspNetUsers) // <-- THÊM DÒNG NÀY
                .ToListAsync();
        }

        public async Task<Class> GetClassByIdAsync(int id)
        {
            return await _context.Classes.Include(c => c.Teacher).Include(c => c.AspNetUsers).FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task AssignTeacherToClassAsync(int classId, string teacherId)
        {
            var classEntity = await GetClassByIdAsync(classId);
            if (classEntity == null) throw new Exception("Class not found.");
            var teacher = await _userManager.FindByIdAsync(teacherId);
            if (teacher == null || !await _userManager.IsInRoleAsync(teacher, "Teacher")) throw new Exception("Invalid teacher.");
            classEntity.TeacherId = teacherId;
            await _context.SaveChangesAsync();
        }

        public async Task AddStudentsToClassAsync(int classId, List<string> studentIds)
        {
            var classEntity = await GetClassByIdAsync(classId);
            if (classEntity == null) throw new Exception("Class not found.");
            foreach (var sid in studentIds)
            {
                var student = await _userManager.FindByIdAsync(sid);
                if (student != null && await _userManager.IsInRoleAsync(student, "Student"))
                {
                    student.ClassId = classId;
                    await _userManager.UpdateAsync(student);
                }
            }
        }

        public async Task RemoveStudentsFromClassAsync(int classId, List<string> studentIds)
        {
            foreach (var sid in studentIds)
            {
                var student = await _userManager.FindByIdAsync(sid);
                if (student != null && student.ClassId == classId)
                {
                    student.ClassId = null;
                    await _userManager.UpdateAsync(student);
                }
            }
        }
    }
}