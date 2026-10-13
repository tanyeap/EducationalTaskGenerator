using EducationalTaskGenerator.Common.Models;

namespace EducationalTaskGenerator.Common.Interfaces
{
    public interface IPdfExporter
    {
        void Export(GeneratedTask task, string filePath);
    }
}
