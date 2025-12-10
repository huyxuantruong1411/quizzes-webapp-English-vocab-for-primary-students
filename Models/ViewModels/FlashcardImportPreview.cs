namespace VocabCoursework.Models.ViewModels
{
    public class FlashcardImportPreview
    {
        public string TempId { get; set; } = Guid.NewGuid().ToString();
        public string Term { get; set; } = string.Empty;
        public string Definition { get; set; } = string.Empty;

        // Validation Flags
        public bool IsValid { get; set; } = true;
        public string ErrorMessage { get; set; } = string.Empty;
        public bool IsDuplicateInDb { get; set; } = false;
    }
}