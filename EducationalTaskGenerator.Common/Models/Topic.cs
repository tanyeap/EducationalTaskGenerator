namespace EducationalTaskGenerator.Common.Models
{
    public class Topic
    {
        public int Grade { get; set; }
        public string Subject { get; set; } = "";
        public string Name { get; set; } = "";
        public bool IsBuiltIn { get; set; } = true;

        public List<Term> Terms { get; set; } = new List<Term>();
    }
}