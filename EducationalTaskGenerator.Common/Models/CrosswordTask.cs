namespace EducationalTaskGenerator.Common.Models
{
    public class CrosswordTask : GeneratedTask
    {
        public string?[,] CrosswordGrid { get; set; } = new string?[0, 0];
        public List<string> HorizontalClues { get; set; } = new();
        public List<string> VerticalClues { get; set; } = new();
    }
}