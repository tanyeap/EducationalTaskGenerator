using EducationalTaskGenerator.Common.Models;
using QuestPDF.Fluent;

namespace EducationalTaskGenerator.Export
{
    internal interface ITaskCardRenderer
    {
        bool CanRender(GeneratedTask task);
        void Render(ColumnDescriptor card, GeneratedTask task);
    }
}