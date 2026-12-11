namespace EducationalTaskGenerator.Common.Models
{
    public class GeneratedTask
    {
        public string Title { get; set; } = "";
        public string Instructions { get; set; } = "";
        public string Content { get; set; } = "";
        public string Answers { get; set; } = "";
        public int VariantNumber { get; set; } = 1;

        [Obsolete("Используйте MatchingTask вместо базового GeneratedTask")]
        public List<string>? MatchingLeftColumn { get; set; }

        [Obsolete("Используйте MatchingTask вместо базового GeneratedTask")]
        public List<string>? MatchingRightColumn { get; set; }
    }
}