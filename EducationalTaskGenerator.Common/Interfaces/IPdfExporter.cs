using EducationalTaskGenerator.Common.Models;

namespace EducationalTaskGenerator.Common.Interfaces
{
    public interface IPdfExporter
    {
        void Export(GeneratedTask task, string filePath);
        void Export(List<GeneratedTask> tasks, string filePath, bool includeAnswers = true);
    }
}
