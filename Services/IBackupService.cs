using VocabCoursework.Models.ViewModels;

namespace VocabCoursework.Services
{
    public interface IBackupService
    {
        Task BackupDatabaseAsync();
        Task<List<BackupFileViewModel>> ListBackupsAsync();
        Task RestoreDatabaseAsync(string s3Key);
        Task DeleteBackupsAsync(List<string> keys);
    }

    public class BackupFileViewModel
    {
        public string Key { get; set; }
        public string Name { get; set; }
        public string Size { get; set; }
        public DateTime? LastModified { get; set; }  // Thêm ? để nullable
    }
}