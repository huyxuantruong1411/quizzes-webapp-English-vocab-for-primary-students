using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using VocabCoursework.Models;

namespace VocabCoursework.Models
{
    public class VocabularyDBContext : IdentityDbContext<AspNetUser, AspNetRole, string>
    {
        public VocabularyDBContext(DbContextOptions<VocabularyDBContext> options) : base(options) { }

        public DbSet<Class> Classes { get; set; } = null!;
        public DbSet<StudySet> StudySets { get; set; } = null!;
        public DbSet<Flashcard> Flashcards { get; set; } = null!;
        public DbSet<StudentProgress> StudentProgresses { get; set; } = null!;
        public DbSet<FlashcardMastery> FlashcardMasteries { get; set; } = null!;
        public DbSet<TestHistory> TestHistory { get; set; } = null!;
        public DbSet<ClassStudySet> ClassStudySets { get; set; } = null!;
        public DbSet<MatchGameRecord> MatchGameRecords { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<StudentProgress>().ToTable("StudentProgress");
            builder.Entity<FlashcardMastery>().ToTable("FlashcardMastery");
            builder.Entity<TestHistory>().ToTable("TestHistory");

            // Soft delete filters
            builder.Entity<AspNetUser>().HasQueryFilter(u => !u.IsDeleted);
            builder.Entity<Class>().HasQueryFilter(c => !c.IsDeleted);
            builder.Entity<StudySet>().HasQueryFilter(s => !s.IsDeleted);
            builder.Entity<Flashcard>().HasQueryFilter(f => !f.IsDeleted);

            // Relationships
            builder.Entity<Class>()
                .HasOne(c => c.Teacher)
                .WithMany(u => u.Classes)
                .HasForeignKey(c => c.TeacherId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<AspNetUser>()
                .HasOne(u => u.Class)
                .WithMany(c => c.AspNetUsers)
                .HasForeignKey(u => u.ClassId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<StudySet>()
                .HasOne(s => s.Creator)
                .WithMany(u => u.StudySets)
                .HasForeignKey(s => s.CreatorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Flashcard>()
                .HasOne(f => f.StudySet)
                .WithMany(s => s.Flashcards)
                .HasForeignKey(f => f.StudySetId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<StudentProgress>()
                .HasOne(p => p.Student)
                .WithMany(u => u.StudentProgresses)
                .HasForeignKey(p => p.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<StudentProgress>()
                .HasOne(p => p.StudySet)
                .WithMany(s => s.StudentProgresses)
                .HasForeignKey(p => p.StudySetId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<FlashcardMastery>()
                .HasOne(fm => fm.Student)
                .WithMany(u => u.FlashcardMasteries)
                .HasForeignKey(fm => fm.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<FlashcardMastery>()
                .HasOne(fm => fm.Flashcard)
                .WithMany(f => f.FlashcardMasteries)
                .HasForeignKey(fm => fm.FlashcardId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<TestHistory>()
                .HasOne(th => th.Student)
                .WithMany()
                .HasForeignKey(th => th.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<TestHistory>()
                .HasOne(th => th.StudySet)
                .WithMany()
                .HasForeignKey(th => th.StudySetId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ClassStudySet>()
                .HasKey(cs => new { cs.ClassId, cs.StudySetId });

            builder.Entity<ClassStudySet>()
                .HasOne(cs => cs.Class)
                .WithMany(c => c.ClassStudySets)
                .HasForeignKey(cs => cs.ClassId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ClassStudySet>()
                .HasOne(cs => cs.StudySet)
                .WithMany(s => s.ClassStudySets)
                .HasForeignKey(cs => cs.StudySetId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<MatchGameRecord>().ToTable("MatchGameRecords");
        }
    }
}