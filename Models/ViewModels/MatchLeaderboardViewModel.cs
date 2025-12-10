namespace VocabCoursework.Models.ViewModels
{
    public class MatchLeaderboardViewModel
    {
        public double? PersonalBest { get; set; }
        public List<ClassRankItem> ClassRanking { get; set; } = new List<ClassRankItem>();
    }

    public class ClassRankItem
    {
        public int Rank { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string AvatarLetter { get; set; } = string.Empty;
        public double? BestTime { get; set; }
        public bool IsCurrentUser { get; set; }
    }
}