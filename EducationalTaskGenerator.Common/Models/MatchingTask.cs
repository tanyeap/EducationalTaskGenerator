namespace EducationalTaskGenerator.Common.Models
{
    public class MatchingTask : GeneratedTask
    {
        public List<string> MatchingLeftColumn { get; set; } = new();
        public List<string> MatchingRightColumn { get; set; } = new();
    }
}