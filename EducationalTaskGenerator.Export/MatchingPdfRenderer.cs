using EducationalTaskGenerator.Common.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace EducationalTaskGenerator.Export
{
    internal sealed class MatchingPdfRenderer : ITaskCardRenderer
    {
        public bool CanRender(GeneratedTask task)
        {
            return task is MatchingTask matching &&
                matching.MatchingLeftColumn.Count > 0 &&
                matching.MatchingRightColumn.Count > 0;
        }

        public void Render(ColumnDescriptor card, GeneratedTask task)
        {
            var matching = (MatchingTask)task;
            RenderCompactHeader(card, matching);
            RenderMatchingTable(card, matching.MatchingLeftColumn, matching.MatchingRightColumn);
        }

        private void RenderCompactHeader(ColumnDescriptor card, GeneratedTask task)
        {
            card.Item().Row(header =>
            {
                header.RelativeItem().Text(task.Title).FontSize(13.5f).Bold();
                header.AutoItem().Text($"Вариант № {task.VariantNumber}")
                    .FontSize(12f).SemiBold().FontColor(Colors.Grey.Darken2);
            });

            if (!string.IsNullOrWhiteSpace(task.Instructions))
                card.Item().PaddingTop(3).Text($"Задание: {task.Instructions}").FontSize(12f).Italic();
        }

        private void RenderMatchingTable(ColumnDescriptor card, List<string> leftCol, List<string> rightCol)
        {
            card.Item().PaddingTop(6).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(4);
                    columns.RelativeColumn(1.5f);
                    columns.RelativeColumn(6.5f);
                });

                int rowsCount = Math.Max(leftCol.Count, rightCol.Count);
                for (int r = 0; r < rowsCount; r++)
                {
                    string termText = r < leftCol.Count ? $"{leftCol[r]}  •" : "";
                    string defText = r < rightCol.Count ? $"•  {rightCol[r]}" : "";

                    table.Cell().PaddingVertical(3.5f).AlignMiddle().Text(termText).FontSize(12f);
                    table.Cell();
                    table.Cell().PaddingVertical(3.5f).AlignMiddle().Text(defText).FontSize(12f).LineHeight(1.2f);
                }
            });
        }
    }
}