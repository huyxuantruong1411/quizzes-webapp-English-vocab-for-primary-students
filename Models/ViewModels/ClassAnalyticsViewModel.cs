namespace VocabCoursework.Models.ViewModels
{
    public class ClassAnalyticsViewModel
    {
        public double AverageMastery { get; set; }
        public int TotalStudents { get; set; }
        public int ActiveStudents { get; set; } // Học trong 7 ngày qua

        // Dữ liệu cho biểu đồ phân phối (0-49%, 50-79%, 80-100%)
        public int CountLow { get; set; }
        public int CountMedium { get; set; }
        public int CountHigh { get; set; }

        // Top từ sai nhiều nhất của cả lớp
        public List<TermStat> TopWeakTerms { get; set; } = new List<TermStat>();
    }

    public class TermStat
    {
        public string Term { get; set; } = string.Empty;
        public string Definition { get; set; } = string.Empty;
        public int TotalMissed { get; set; }
    }
}