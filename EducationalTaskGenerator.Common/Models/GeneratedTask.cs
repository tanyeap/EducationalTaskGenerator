namespace EducationalTaskGenerator.Common.Models
{
    public class GeneratedTask
    {
        public string Title { get; set; } = "";
        public string Instructions { get; set; } = "";
        public string Content { get; set; } = "";
        public string Answers { get; set; } = "";
        public int VariantNumber { get; set; } = 1;

        // будем использовать доп поля только для кроссворда
        // т.е. для остальных заданий они равны null
        public string?[,]? CrosswordGrid { get; set; }
        public List<string>? HorizontalClues { get; set; }
        public List<string>? VerticalClues { get; set; }

        // и дополнительные поля для соответствий
        public List<string>? MatchingLeftColumn { get; set; }
        public List<string>? MatchingRightColumn { get; set; }
    }
}
