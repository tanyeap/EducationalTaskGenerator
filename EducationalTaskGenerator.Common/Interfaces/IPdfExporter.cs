using EducationalTaskGenerator.Common.Models;

namespace EducationalTaskGenerator.Common.Interfaces
{
    public interface IPdfExporter
    {
        void Export(List<GeneratedTask> tasks, string filePath, bool includeAnswers = true);
        byte[] ExportToBytes(List<GeneratedTask> tasks, bool includeAnswers = true);
    }
}
