namespace VocabCoursework.Data
{
    using Microsoft.AspNetCore.Identity;
    using VocabCoursework.Models;

    public static class DataSeeder
    {
        public static async Task SeedRolesAndAdmin(IServiceProvider serviceProvider)
        {
            var userManager = serviceProvider.GetRequiredService<UserManager<AspNetUser>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<AspNetRole>>();

            // --- 1. SEED ROLES ---
            string[] roleNames = { "Admin", "Teacher", "Student" };
            foreach (var roleName in roleNames)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new AspNetRole
                    {
                        Id = Guid.NewGuid().ToString(), // Tự gán Id
                        Name = roleName,
                        NormalizedName = roleName.ToUpper()
                    });
                }
            }

            // --- 2. SEED ADMIN ---
            var adminEmail = "admin@example.com";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);

            if (adminUser == null)
            {
                adminUser = new AspNetUser
                {
                    Id = Guid.NewGuid().ToString(), // Tự gán Id
                    UserName = adminEmail,
                    Email = adminEmail,
                    NormalizedEmail = adminEmail.ToUpper(),
                    NormalizedUserName = adminEmail.ToUpper(),
                    FullName = "Administrator",
                    ForcePasswordChange = false,
                    EmailConfirmed = true // Đã xác thực
                };
                await userManager.CreateAsync(adminUser, "Admin123!");
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
            else if (string.IsNullOrEmpty(adminUser.PasswordHash))
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(adminUser);
                await userManager.ResetPasswordAsync(adminUser, token, "Admin123!");
            }

            // --- 3. SEED TEACHER (Đã sửa lỗi tiềm năng) ---
            var teacherEmail = "teacher@example.com";
            var teacherUser = await userManager.FindByEmailAsync(teacherEmail);

            if (teacherUser == null)
            {
                teacherUser = new AspNetUser
                {
                    Id = Guid.NewGuid().ToString(), // Tự gán Id
                    UserName = teacherEmail,
                    Email = teacherEmail,
                    NormalizedEmail = teacherEmail.ToUpper(),
                    NormalizedUserName = teacherEmail.ToUpper(),
                    FullName = "Sample Teacher",
                    ForcePasswordChange = false,
                    EmailConfirmed = true
                };
                await userManager.CreateAsync(teacherUser, "Teacher123!");
                await userManager.AddToRoleAsync(teacherUser, "Teacher");
            }
            else if (string.IsNullOrEmpty(teacherUser.PasswordHash))
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(teacherUser);
                await userManager.ResetPasswordAsync(teacherUser, token, "Teacher123!");
            }

            // --- 4. SEED STUDENT 1 (Đã sửa lỗi tiềm năng) ---
            var student1Email = "student1@example.com";
            var student1User = await userManager.FindByEmailAsync(student1Email);

            if (student1User == null)
            {
                student1User = new AspNetUser
                {
                    Id = Guid.NewGuid().ToString(), // Tự gán Id
                    UserName = student1Email,
                    Email = student1Email,
                    NormalizedEmail = student1Email.ToUpper(),
                    NormalizedUserName = student1Email.ToUpper(),
                    FullName = "Sample Student 1",
                    ForcePasswordChange = false,
                    EmailConfirmed = true
                    // Gán ClassId ở đây nếu cần, ví dụ: ClassId = 1
                };
                await userManager.CreateAsync(student1User, "Student123!");
                await userManager.AddToRoleAsync(student1User, "Student");
            }
            else if (string.IsNullOrEmpty(student1User.PasswordHash))
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(student1User);
                await userManager.ResetPasswordAsync(student1User, token, "Student123!");
            }

            // --- 5. SEED STUDENT 2 (Đã sửa lỗi tiềm năng) ---
            var student2Email = "student2@example.com";
            var student2User = await userManager.FindByEmailAsync(student2Email);

            if (student2User == null)
            {
                student2User = new AspNetUser
                {
                    Id = Guid.NewGuid().ToString(), // Tự gán Id
                    UserName = student2Email,
                    Email = student2Email,
                    NormalizedEmail = student2Email.ToUpper(),
                    NormalizedUserName = student2Email.ToUpper(),
                    FullName = "Sample Student 2",
                    ForcePasswordChange = false,
                    EmailConfirmed = true
                    // Gán ClassId ở đây nếu cần, ví dụ: ClassId = 1
                };
                await userManager.CreateAsync(student2User, "Student123!");
                await userManager.AddToRoleAsync(student2User, "Student");
            }
            else if (string.IsNullOrEmpty(student2User.PasswordHash))
            {
                var token = await userManager.GeneratePasswordResetTokenAsync(student2User);
                await userManager.ResetPasswordAsync(student2User, token, "Student123!");
            }
        }
    }
}