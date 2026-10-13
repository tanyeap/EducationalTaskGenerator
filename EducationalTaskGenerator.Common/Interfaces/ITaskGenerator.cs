using EducationalTaskGenerator.Common.Models;

namespace EducationalTaskGenerator.Common.Interfaces
{
    public interface ITaskGenerator
    {
        GeneratedTask Generate(Topic topic);
    }
}
