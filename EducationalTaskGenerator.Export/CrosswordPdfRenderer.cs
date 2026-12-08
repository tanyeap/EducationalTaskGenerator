using EducationalTaskGenerator.Common.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace EducationalTaskGenerator.Export
{
    internal sealed class CrosswordPdfRenderer : ITaskCardRenderer
    {
        private const float MaxCellSize = 22f;
        private const float MaxGridWidth = 450f;
        private const float MaxGridHeight = 430f;

        public bool CanRender(GeneratedTask task)
        {
            return task is CrosswordTask;
        }

        public void Render(ColumnDescriptor card, GeneratedTask task)
        {
            var crossword = (CrosswordTask)task;

            card.Item().Text(crossword.Title).FontSize(14).Bold();
            card.Item().PaddingTop(2).Text($"Вариант № {crossword.VariantNumber}")
                .FontSize(12).SemiBold().FontColor(Colors.Grey.Darken2);

            if (!string.IsNullOrWhiteSpace(crossword.Instructions))
                card.Item().PaddingTop(6).Text($"Задание: {crossword.Instructions}").FontSize(11).Italic();

            RenderGrid(card, crossword.CrosswordGrid);
            RenderCluesBlock(card, "По горизонтали:", crossword.HorizontalClues, 8);
            RenderCluesBlock(card, "По вертикали:", crossword.VerticalClues, 6);
        }

        private void RenderGrid(ColumnDescriptor card, string?[,] grid)
        {
            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);
            float cellSize = Math.Min(MaxCellSize, Math.Min(MaxGridWidth / Math.Max(1, cols), MaxGridHeight / Math.Max(1, rows)));
            float numberFontSize = Math.Max(5f, cellSize * 0.32f);

            card.Item().PaddingTop(8).AlignCenter().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    for (int c = 0; c < cols; c++)
                        columns.ConstantColumn(cellSize);
                });

                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                        RenderGridCell(table, grid[r, c], cellSize, numberFontSize);
                }
            });
        }

        private void RenderGridCell(TableDescriptor table, string? cellValue, float cellSize, float fontSize)
        {
            if (cellValue == null)
            {
                table.Cell().Width(cellSize).Height(cellSize);
                return;
            }

            var cell = table.Cell()
                .Width(cellSize).Height(cellSize)
                .Border(0.8f).BorderColor(Colors.Black)
                .Background(Colors.White);

            if (!string.IsNullOrEmpty(cellValue))
                cell.PaddingLeft(1.5f).PaddingTop(0.5f).Text(cellValue).FontSize(fontSize).Bold();
        }

        private void RenderCluesBlock(ColumnDescriptor card, string header, List<string>? clues, float topPadding)
        {
            if (clues == null || clues.Count == 0)
                return;

            card.Item().PaddingTop(topPadding).Text(header).FontSize(10).Bold();
            card.Item().PaddingTop(2).Text(string.Join(Environment.NewLine, clues)).FontSize(9.5f).LineHeight(1.15f);
        }
    }
}