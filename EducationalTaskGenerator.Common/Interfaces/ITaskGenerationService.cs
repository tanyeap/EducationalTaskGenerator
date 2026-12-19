using EducationalTaskGenerator.Common.Models;

namespace EducationalTaskGenerator.Common.Interfaces
{
    public interface ITaskGenerationService
    {
        List<GeneratedTask> GenerateTasks(TaskConfiguration config);
    }
}
