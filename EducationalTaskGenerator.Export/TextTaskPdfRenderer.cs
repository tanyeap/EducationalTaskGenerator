using EducationalTaskGenerator.Common.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace EducationalTaskGenerator.Export
{
    internal sealed class TextTaskPdfRenderer : ITaskCardRenderer
    {
        public bool CanRender(GeneratedTask task) => true;

        public void Render(ColumnDescriptor card, GeneratedTask task)
        {
            card.Item().Row(header =>
            {
                header.RelativeItem().Text(task.Title).FontSize(13.5f).Bold();
                header.AutoItem().Text($"Вариант № {task.VariantNumber}")
                    .FontSize(12f).SemiBold().FontColor(Colors.Grey.Darken2);
            });

            if (!string.IsNullOrWhiteSpace(task.Instructions))
                card.Item().PaddingTop(3).Text($"Задание: {task.Instructions}").FontSize(12f).Italic();

            card.Item().PaddingTop(6).Text(task.Content).FontSize(12.5f).LineHeight(1.25f);
        }
    }
}