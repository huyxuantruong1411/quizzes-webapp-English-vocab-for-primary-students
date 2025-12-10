namespace VocabCoursework.Models.ViewModels
{
    using System.Collections.Generic;

    public class AssignStudySetViewModel
    {
        public int StudySetId { get; set; }
        public string StudySetTitle { get; set; } = string.Empty;

        // Danh sách các lớp của giáo viên
        public List<ClassCheckboxItem> Classes { get; set; } = new List<ClassCheckboxItem>();
    }

    public class ClassCheckboxItem
    {
        public int ClassId { get; set; }
        public string ClassName { get; set; } = string.Empty;
        public bool IsAssigned { get; set; }
    }
}