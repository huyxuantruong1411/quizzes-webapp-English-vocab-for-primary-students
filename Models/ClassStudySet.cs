using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace VocabCoursework.Models
{
    public class ClassStudySet
    {
        public int ClassId { get; set; }
        public Class Class { get; set; } = null!;

        public int StudySetId { get; set; }
        public StudySet StudySet { get; set; } = null!;
    }
}