using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore; // << THÊM MỚI
using Microsoft.AspNetCore.Identity; // << THÊM MỚI

namespace VocabCoursework.Models;

// SỬA: Kế thừa từ IdentityDbContext với 3 tham số (User, Role, KeyType)
public partial class VocabularyDBContext : IdentityDbContext<AspNetUser, AspNetRole, string>
{
    public VocabularyDBContext()
    {
    }

    public VocabularyDBContext(DbContextOptions<VocabularyDBContext> options)
        : base(options)
    {
    }

    // SỬA: Xóa 2 DbSet này vì IdentityDbContext đã cung cấp
    // public virtual DbSet<AspNetRole> AspNetRoles { get; set; }
    // public virtual DbSet<AspNetUser> AspNetUsers { get; set; }

    // Các DbSet tùy chỉnh (custom) vẫn giữ lại
    public virtual DbSet<Class> Classes { get; set; }
    public virtual DbSet<Flashcard> Flashcards { get; set; }
    public virtual DbSet<FlashcardMastery> FlashcardMasteries { get; set; }
    public virtual DbSet<StudentProgress> StudentProgresses { get; set; }
    public virtual DbSet<StudySet> StudySets { get; set; }

    // SỬA: Xóa bỏ OnConfiguring trống
    /*
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
    }
    */

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // THÊM MỚI: Gọi cấu hình base của Identity LÊN ĐẦU TIÊN
        // Việc này sẽ tự động cấu hình AspNetUsers, AspNetRoles, AspNetUserRoles...
        base.OnModelCreating(modelBuilder);

        // SỬA: Xóa cấu hình AspNetRole vì base.OnModelCreating đã làm
        // (Chúng ta có thể giữ lại ToTable nếu tên bảng khác, nhưng ở đây là tên mặc định)
        modelBuilder.Entity<AspNetRole>(entity =>
        {
            // entity.Property(e => e.Name).HasMaxLength(256); // Đã xóa
            // entity.Property(e => e.NormalizedName).HasMaxLength(256); // Đã xóa
            entity.ToTable("AspNetRoles"); // Chỉ định lại tên bảng cho chắc chắn
        });

        // SỬA: Chỉ cấu hình các thuộc tính CUSTOM của AspNetUser
        modelBuilder.Entity<AspNetUser>(entity =>
        {
            entity.ToTable("AspNetUsers"); // Chỉ định lại tên bảng

            // GIỮ LẠI: Cấu hình cho ClassId (vì đây là cột custom)
            entity.HasIndex(e => e.ClassId, "IX_AspNetUsers_ClassId");

            // XÓA: Các thuộc tính này đã được base.OnModelCreating cấu hình
            // entity.Property(e => e.Email).HasMaxLength(256);
            // entity.Property(e => e.NormalizedEmail).HasMaxLength(256);
            // entity.Property(e => e.NormalizedUserName).HasMaxLength(256);
            // entity.Property(e => e.UserName).HasMaxLength(256);

            // GIỮ LẠI: Cấu hình cho các cột tùy chỉnh (custom)
            entity.Property(e => e.ForcePasswordChange).HasDefaultValue(true);
            entity.Property(e => e.FullName).HasMaxLength(100);

            // GIỮ LẠI: Cấu hình quan hệ với Class (vì đây là quan hệ custom)
            entity.HasOne(d => d.Class).WithMany(p => p.AspNetUsers)
                .HasForeignKey(d => d.ClassId)
                .OnDelete(DeleteBehavior.SetNull);

            // XÓA: Quan hệ Many-to-Many (Roles <-> Users)
            // base.OnModelCreating() đã tự động cấu hình bảng AspNetUserRoles
            /*
            entity.HasMany(d => d.Roles).WithMany(p => p.Users)
                .UsingEntity<Dictionary<string, object>>(
                    "AspNetUserRole",
                    r => r.HasOne<AspNetRole>().WithMany().HasForeignKey("RoleId"),
                    l => l.HasOne<AspNetUser>().WithMany().HasForeignKey("UserId"),
                    j =>
                    {
                        j.HasKey("UserId", "RoleId");
                        j.ToTable("AspNetUserRoles");
                    });
            */
        });

        // GIỮ NGUYÊN cấu hình cho các bảng tùy chỉnh (custom)
        modelBuilder.Entity<Class>(entity =>
        {
            entity.HasIndex(e => e.TeacherId, "IX_Classes_TeacherId");
            entity.Property(e => e.ClassName).HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.HasOne(d => d.Teacher).WithMany(p => p.Classes)
                .HasForeignKey(d => d.TeacherId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Flashcard>(entity =>
        {
            entity.HasIndex(e => e.StudySetId, "IX_Flashcards_StudySetId");
            entity.Property(e => e.Definition).HasMaxLength(500);
            entity.Property(e => e.Term).HasMaxLength(255);
            entity.HasOne(d => d.StudySet).WithMany(p => p.Flashcards).HasForeignKey(d => d.StudySetId);
        });

        modelBuilder.Entity<FlashcardMastery>(entity =>
        {
            entity.ToTable("FlashcardMastery");
            entity.HasIndex(e => e.FlashcardId, "IX_FlashcardMastery_FlashcardId");
            entity.HasIndex(e => e.StudentId, "IX_FlashcardMastery_StudentId");
            entity.HasIndex(e => new { e.StudentId, e.FlashcardId }, "UQ_FlashcardMastery_StudentId_FlashcardId").IsUnique();
            entity.Property(e => e.LastReviewed).HasDefaultValueSql("(getdate())");
            entity.HasOne(d => d.Flashcard).WithMany(p => p.FlashcardMasteries).HasForeignKey(d => d.FlashcardId);
            entity.HasOne(d => d.Student).WithMany(p => p.FlashcardMasteries).HasForeignKey(d => d.StudentId);
        });

        modelBuilder.Entity<StudentProgress>(entity =>
        {
            entity.ToTable("StudentProgress");
            entity.HasIndex(e => e.StudentId, "IX_StudentProgress_StudentId");
            entity.HasIndex(e => e.StudySetId, "IX_StudentProgress_StudySetId");
            entity.HasIndex(e => new { e.StudentId, e.StudySetId }, "UQ_StudentProgress_StudentId_StudySetId").IsUnique();
            entity.Property(e => e.LastStudied).HasDefaultValueSql("(getdate())");
            entity.HasOne(d => d.Student).WithMany(p => p.StudentProgresses).HasForeignKey(d => d.StudentId);
            entity.HasOne(d => d.StudySet).WithMany(p => p.StudentProgresses).HasForeignKey(d => d.StudySetId);
        });

        modelBuilder.Entity<StudySet>(entity =>
        {
            entity.HasIndex(e => e.CreatorId, "IX_StudySets_CreatorId");
            entity.Property(e => e.Title).HasMaxLength(150);
            entity.HasOne(d => d.Creator).WithMany(p => p.StudySets)
                .HasForeignKey(d => d.CreatorId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}