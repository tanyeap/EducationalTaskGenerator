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
                header.RelativeItem().Text(task.Title).FontSize(11.5f).Bold();
                header.AutoItem().Text($"Вариант № {task.VariantNumber}")
                    .FontSize(10.5f).SemiBold().FontColor(Colors.Grey.Darken2);
            });

            if (!string.IsNullOrWhiteSpace(task.Instructions))
                card.Item().PaddingTop(2).Text($"Задание: {task.Instructions}").FontSize(9.5f).Italic();

            card.Item().PaddingTop(4).Text(task.Content).FontSize(10).LineHeight(1.2f);
        }
    }
}