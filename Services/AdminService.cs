using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using VocabCoursework.Models;
using VocabCoursework.Models.ViewModels;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using static VocabCoursework.Models.SoftDeleteQueryExtensions;

namespace VocabCoursework.Services
{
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
                throw new Exception("Email already exists.");

            var user = new AspNetUser
            {
                Id = Guid.NewGuid().ToString(),
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName,
                ForcePasswordChange = true,
                ClassId = model.Role == "Student" ? model.ClassId : null
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
                throw new Exception(string.Join(", ", result.Errors.Select(e => e.Description)));

            await _userManager.AddToRoleAsync(user, model.Role);
        }

        public async Task UpdateUserAsync(string id, EditUserViewModel model)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) throw new Exception("User not found.");

            user.FullName = model.FullName;
            user.ClassId = model.Role == "Student" ? model.ClassId : null;

            if (user.Email != model.Email)
            {
                var emailToken = await _userManager.GenerateChangeEmailTokenAsync(user, model.Email);
                await _userManager.ChangeEmailAsync(user, model.Email, emailToken);
                await _userManager.SetUserNameAsync(user, model.Email);
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            var currentRole = currentRoles.FirstOrDefault();
            if (currentRole != model.Role)
            {
                if (currentRole != null) await _userManager.RemoveFromRoleAsync(user, currentRole);
                await _userManager.AddToRoleAsync(user, model.Role);
            }

            if (!string.IsNullOrEmpty(model.Password))
            {
                var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
                var passResult = await _userManager.ResetPasswordAsync(user, resetToken, model.Password);
                if (!passResult.Succeeded)
                    throw new Exception("Failed to update password: " + string.Join(", ", passResult.Errors.Select(e => e.Description)));
            }
        }

        public async Task DeleteUserAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null || user.IsDeleted) return;
            if (await _userManager.IsInRoleAsync(user, "Teacher") && _context.Classes.WhereNotDeleted().Any(c => c.TeacherId == id))
                throw new Exception("Cannot delete Teacher with assigned classes.");

            user.SoftDelete();
            await _userManager.UpdateAsync(user);
        }

        public async Task<IEnumerable<AspNetUser>> GetAllUsersAsync()
        {
            return await _context.Users
                .WhereNotDeleted()
                .Include(u => u.Class)      // Class của học sinh
                .Include(u => u.Classes)    // Class của giáo viên (SỬA LỖI QUAN TRỌNG)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<AspNetUser?> GetUserByIdAsync(string id)
        {
            return await _context.Users
                .WhereNotDeleted()
                .Include(u => u.Class)
                .FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<IEnumerable<AspNetUser>> GetTeachersAsync()
        {
            var teacherRole = await _roleManager.FindByNameAsync("Teacher");
            if (teacherRole == null) return Enumerable.Empty<AspNetUser>();

            return await _context.Users
                .WhereNotDeleted()
                .Include(u => u.Class)
                .Where(u => _context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == teacherRole.Id))
                .ToListAsync();
        }

        public async Task<IEnumerable<AspNetUser>> GetStudentsAsync()
        {
            var studentRole = await _roleManager.FindByNameAsync("Student");
            if (studentRole == null) return Enumerable.Empty<AspNetUser>();

            return await _context.Users
                .WhereNotDeleted()
                .Include(u => u.Class)
                .Where(u => _context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == studentRole.Id))
                .ToListAsync();
        }

        // --- NEW METHOD FOR EDIT CLASS ---
        public async Task<IEnumerable<AspNetUser>> GetAllStudentsWithClassInfoAsync()
        {
            var studentRole = await _roleManager.FindByNameAsync("Student");
            if (studentRole == null) return Enumerable.Empty<AspNetUser>();

            return await _context.Users
                .WhereNotDeleted()
                .Include(u => u.Class)
                .Where(u => _context.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == studentRole.Id))
                .OrderBy(u => u.FullName)
                .ToListAsync();
        }

        // Classes methods
        public async Task CreateClassAsync(ClassViewModel model)
        {
            if (_context.Classes.Any(c => c.ClassName == model.ClassName && !c.IsDeleted))
                throw new Exception("Class name exists.");
            var classEntity = new Class { ClassName = model.ClassName, Description = model.Description };
            _context.Classes.Add(classEntity);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateClassAsync(int id, ClassViewModel model)
        {
            var classEntity = await _context.Classes.WhereNotDeleted().FirstOrDefaultAsync(c => c.Id == id);
            if (classEntity == null) throw new Exception("Class not found.");
            classEntity.ClassName = model.ClassName;
            classEntity.Description = model.Description;
            await _context.SaveChangesAsync();
        }

        public async Task DeleteClassAsync(int id)
        {
            var classEntity = await _context.Classes
                .WhereNotDeleted()
                .Include(c => c.AspNetUsers.Where(u => !u.IsDeleted))
                .FirstOrDefaultAsync(c => c.Id == id);
            if (classEntity == null || classEntity.IsDeleted) return;
            if (classEntity.AspNetUsers.Any())
                throw new Exception("Cannot delete class with students.");

            classEntity.SoftDelete();
            _context.Classes.Update(classEntity);
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<Class>> GetAllClassesAsync()
        {
            return await _context.Classes
                .WhereNotDeleted()
                .Include(c => c.Teacher)
                .Include(c => c.AspNetUsers.Where(u => !u.IsDeleted))
                .ToListAsync();
        }

        public async Task<Class> GetClassByIdAsync(int id)
        {
            return await _context.Classes
                .WhereNotDeleted()
                .Include(c => c.Teacher)
                .Include(c => c.AspNetUsers.Where(u => !u.IsDeleted))
                .FirstOrDefaultAsync(c => c.Id == id)
                ?? throw new Exception("Class not found.");
        }

        public async Task AssignTeacherToClassAsync(int classId, string teacherId)
        {
            var classEntity = await GetClassByIdAsync(classId);
            var teacher = await _userManager.FindByIdAsync(teacherId);
            if (teacher == null || teacher.IsDeleted || !await _userManager.IsInRoleAsync(teacher, "Teacher"))
                throw new Exception("Invalid teacher.");
            classEntity.TeacherId = teacherId;
            await _context.SaveChangesAsync();
        }

        public async Task AddStudentsToClassAsync(int classId, List<string> studentIds)
        {
            foreach (var sid in studentIds)
            {
                var student = await _userManager.FindByIdAsync(sid);
                // Kiểm tra kỹ điều kiện
                if (student != null && !student.IsDeleted && await _userManager.IsInRoleAsync(student, "Student"))
                {
                    student.ClassId = classId;
                    // THÊM: Kiểm tra kết quả update
                    var result = await _userManager.UpdateAsync(student);
                    if (!result.Succeeded)
                    {
                        var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                        throw new Exception($"Failed to add student {student.FullName}: {errors}");
                    }
                }
            }
        }

        public async Task RemoveStudentsFromClassAsync(int classId, List<string> studentIds)
        {
            foreach (var sid in studentIds)
            {
                var student = await _userManager.FindByIdAsync(sid);
                if (student != null && !student.IsDeleted && student.ClassId == classId)
                {
                    student.ClassId = null;
                    // THÊM: Kiểm tra kết quả update
                    var result = await _userManager.UpdateAsync(student);
                    if (!result.Succeeded)
                    {
                        var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                        throw new Exception($"Failed to remove student {student.FullName}: {errors}");
                    }
                }
            }
        }

        public async Task<string> ResetUserPasswordAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null || user.IsDeleted) throw new Exception("User not found.");
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            const string tempPassword = "Password123!";
            var result = await _userManager.ResetPasswordAsync(user, token, tempPassword);
            if (!result.Succeeded) throw new Exception("Failed to reset password.");
            user.ForcePasswordChange = true;
            await _userManager.UpdateAsync(user);
            return tempPassword;
        }

        public async Task<BulkImportResult> ImportUsersFromCsvAsync(Stream csvStream)
        {
            var result = new BulkImportResult();
            using var reader = new StreamReader(csvStream);
            var lineNumber = 0;
            await reader.ReadLineAsync(); // Skip header
            lineNumber++;

            while (!reader.EndOfStream)
            {
                lineNumber++;
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line)) continue;

                var parts = line.Split(',');
                if (parts.Length < 3)
                {
                    result.Errors.Add($"Line {lineNumber}: Invalid format.");
                    result.ErrorCount++;
                    continue;
                }

                try
                {
                    var email = parts[0].Trim();
                    var fullName = parts[1].Trim();
                    var role = parts[2].Trim();
                    var className = parts.Length > 3 ? parts[3].Trim() : null;

                    if (await _userManager.FindByEmailAsync(email) != null)
                    {
                        result.Errors.Add($"Line {lineNumber}: Email exists.");
                        result.ErrorCount++;
                        continue;
                    }

                    int? classId = null;
                    if (role == "Student" && !string.IsNullOrEmpty(className))
                    {
                        var classEntity = await _context.Classes.WhereNotDeleted().FirstOrDefaultAsync(c => c.ClassName == className);
                        if (classEntity != null) classId = classEntity.Id;
                    }

                    var model = new CreateUserViewModel { Email = email, FullName = fullName, Role = role, ClassId = classId, Password = "Password123!" };
                    await CreateUserAsync(model);
                    result.SuccessCount++;
                }
                catch (Exception ex)
                {
                    result.Errors.Add($"Line {lineNumber}: {ex.Message}");
                    result.ErrorCount++;
                }
            }
            return result;
        }

        public async Task<List<UserImportPreviewModel>> ParseUsersFromCsvAsync(Stream csvStream)
        {
            var list = new List<UserImportPreviewModel>();
            using var reader = new StreamReader(csvStream);
            var headerLine = await reader.ReadLineAsync();

            while (!reader.EndOfStream)
            {
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line)) continue;

                var parts = line.Split(',');
                var model = new UserImportPreviewModel();
                if (parts.Length >= 2)
                {
                    model.FullName = parts[0].Trim();
                    model.Email = parts[1].Trim();
                    model.Password = parts.Length > 2 ? parts[2].Trim() : "Password123!";
                    model.Role = parts.Length > 3 ? parts[3].Trim() : "Student";
                    model.ClassName = parts.Length > 4 ? parts[4].Trim() : "";
                }
                else
                {
                    model.IsValid = false;
                    model.ErrorMessage = "Missing required information";
                }
                // Check sơ bộ (nhưng validate kỹ hơn ở bước sau)
                if (await _userManager.FindByEmailAsync(model.Email) != null)
                {
                    model.IsValid = false;
                    model.ErrorMessage += " Email already exists (Global Check).";
                }
                list.Add(model);
            }
            return list;
        }

        public async Task<BulkImportResult> ImportUsersListAsync(List<UserImportPreviewModel> users)
        {
            var result = new BulkImportResult();
            foreach (var u in users)
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(u.Email) || string.IsNullOrWhiteSpace(u.FullName)) continue;
                    int? classId = null;
                    if (u.Role.Equals("Student", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(u.ClassName))
                    {
                        var cls = await _context.Classes.WhereNotDeleted().FirstOrDefaultAsync(c => c.ClassName == u.ClassName);
                        if (cls != null) classId = cls.Id;
                        else throw new Exception($"Class '{u.ClassName}' does not exist.");
                    }

                    var createModel = new CreateUserViewModel
                    {
                        Email = u.Email,
                        FullName = u.FullName,
                        Password = string.IsNullOrWhiteSpace(u.Password) ? "Password123!" : u.Password,
                        Role = u.Role,
                        ClassId = classId
                    };
                    await CreateUserAsync(createModel);
                    result.SuccessCount++;
                }
                catch (Exception ex)
                {
                    result.ErrorCount++;
                    result.Errors.Add($"User {u.Email}: {ex.Message}");
                }
            }
            return result;
        }

        public async Task<List<string>> GetAllClassNamesAsync() => await _context.Classes.WhereNotDeleted().Select(c => c.ClassName).ToListAsync();

        public async Task<List<UserImportPreviewModel>> ValidateImportDataAsync(List<UserImportPreviewModel> users)
        {
            // Fetch all existing emails once to avoid N+1 queries
            // LƯU Ý: Lấy TẤT CẢ email trong hệ thống, không phân biệt Role
            var existingEmails = await _context.Users
                .WhereNotDeleted()
                .Select(u => u.Email)
                .ToListAsync();

            var existingEmailsSet = new HashSet<string>(existingEmails!, StringComparer.OrdinalIgnoreCase);
            var existingClasses = await _context.Classes.WhereNotDeleted().Select(c => c.ClassName).ToListAsync();
            var existingClassesSet = new HashSet<string>(existingClasses, StringComparer.OrdinalIgnoreCase);
            var importEmailSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var u in users)
            {
                u.IsValid = true;
                u.ErrorMessage = "";

                if (string.IsNullOrWhiteSpace(u.Email) || !u.Email.Contains("@"))
                {
                    u.IsValid = false;
                    u.ErrorMessage = "Invalid Email format.";
                    continue;
                }

                // CHECK STRICT UNIQUENESS IN DB
                if (existingEmailsSet.Contains(u.Email))
                {
                    u.IsValid = false;
                    u.ErrorMessage = "Email already exists in system (Duplicate).";
                }

                // CHECK DUPLICATE WITHIN FILE
                if (importEmailSet.Contains(u.Email))
                {
                    u.IsValid = false;
                    u.ErrorMessage += " Duplicate email inside this file.";
                }
                else
                {
                    importEmailSet.Add(u.Email);
                }

                if (u.Role.Equals("Student", StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.IsNullOrWhiteSpace(u.ClassName))
                    {
                        if (!existingClassesSet.Contains(u.ClassName.Trim()))
                        {
                            u.IsValid = false;
                            u.ErrorMessage = string.IsNullOrEmpty(u.ErrorMessage)
                                ? $"Class '{u.ClassName}' does not exist in DB."
                                : u.ErrorMessage + $" Class '{u.ClassName}' does not exist.";
                        }
                    }
                }
            }
            return users;
        }
    }
}