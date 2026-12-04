using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EducationalTaskGenerator.Export
{
    public class PdfExporter : IPdfExporter
    {
        private const float MaxCellSize = 22f;
        private const float MaxGridWidth = 450f;
        private const float MaxGridHeight = 430f;

        // конструктор, в котором настраивается лицензия + разрешение на использование системных шрифтов
        public PdfExporter()
        {
            QuestPDF.Settings.License = LicenseType.Community;
            QuestPDF.Settings.UseSystemFonts = true;
        }

        public void Export(List<GeneratedTask> tasks, string filePath, bool includeAnswers = true)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Не указан путь для сохранения PDF");

            File.WriteAllBytes(filePath, ExportToBytes(tasks, includeAnswers));
        }

        // формирует PDF в массив байтов без создания файла на диске - для предпросмотра
        public byte[] ExportToBytes(List<GeneratedTask> tasks, bool includeAnswers = true)
        {
            return BuildDocument(tasks, includeAnswers).GeneratePdf();
        }

        private static IDocument BuildDocument(List<GeneratedTask> tasks, bool includeAnswers)
        {
            if (tasks == null || tasks.Count == 0)
                throw new ArgumentException("Список заданий для экспорта пуст");

            bool isCompact = tasks.All(t => t.CrosswordGrid == null);

            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    ConfigurePage(page, isCompact);

                    page.Content().Column(column =>
                    {
                        RenderTasksList(column, tasks);
                        if (includeAnswers)
                            RenderAnswersSection(column, tasks);
                    });

                    RenderFooter(page);
                });
            });
        }

        // базовые настройки страницы
        private static void ConfigurePage(PageDescriptor page, bool isCompact)
        {
            page.Size(PageSizes.A4);
            page.Margin(isCompact ? 1.0f : 1.4f, Unit.Centimetre);
            page.PageColor(Colors.White);
            page.DefaultTextStyle(x => x.FontSize(isCompact ? 10 : 11));
        }
        private static void RenderFooter(PageDescriptor page)
        {
            page.Footer().AlignCenter().Text(x =>
            {
                x.Span("Страница ");
                x.CurrentPageNumber();
                x.Span(" из ");
                x.TotalPages();
            });
        }

        // цикл по всем карточкам заданий
        // в зависимости от типа задания либо вызывает метод отрисовки для кроссворда,
        // либо делает компактную упаковку карточек
        private static void RenderTasksList(ColumnDescriptor column, List<GeneratedTask> tasks)
        {
            for (int i = 0; i < tasks.Count; i++)
            {
                var task = tasks[i];
                bool isCrossword = task.CrosswordGrid != null;

                column.Item().ShowEntire().Column(card =>
                {
                    if (isCrossword)
                        RenderCrosswordCard(card, task);
                    else
                        RenderCompactCard(card, task);
                });

                if (i < tasks.Count - 1)
                {
                    if (isCrossword)
                        column.Item().PageBreak();
                    else
                        RenderCutLine(column);
                }
            }
        }

        private static void RenderCutLine(ColumnDescriptor column)
        {
            column.Item().ShowEntire().PaddingVertical(6).Row(row =>
            {
                row.RelativeItem().AlignMiddle().LineHorizontal(0.8f).LineColor(Colors.Grey.Lighten1);
            });
        }

        private static void RenderAnswersSection(ColumnDescriptor column, List<GeneratedTask> tasks)
        {
            column.Item().PageBreak();
            column.Item().Text("Ключи для быстрой проверки")
                .FontSize(13).Bold().FontColor(Colors.Black);

            var uniqueVariants = tasks
                .GroupBy(t => t.VariantNumber)
                .Select(g => g.First());

            foreach (var task in uniqueVariants)
            {
                column.Item().ShowEntire().PaddingTop(6).Column(ans =>
                {
                    ans.Item().Text($"Вариант № {task.VariantNumber} ({task.Title})")
                        .FontSize(10.5f).SemiBold();

                    ans.Item().PaddingTop(2).Text(task.Answers ?? "Ответы не указаны")
                        .FontSize(9.5f).LineHeight(1.15f);
                });
            }
        }

        private static void RenderCompactCard(ColumnDescriptor card, GeneratedTask task)
        {
            card.Item().Row(header =>
            {
                header.RelativeItem().Text(task.Title).FontSize(11.5f).Bold();
                header.AutoItem().Text($"Вариант № {task.VariantNumber}")
                    .FontSize(10.5f).SemiBold().FontColor(Colors.Grey.Darken2);
            });

            if (!string.IsNullOrWhiteSpace(task.Instructions))
                card.Item().PaddingTop(2).Text($"Задание: {task.Instructions}").FontSize(9.5f).Italic();

            bool hasMatching = task.MatchingLeftColumn?.Count > 0 && task.MatchingRightColumn?.Count > 0;
            if (hasMatching)
                RenderMatchingTable(card, task.MatchingLeftColumn!, task.MatchingRightColumn!);
            else
                card.Item().PaddingTop(4).Text(task.Content).FontSize(10).LineHeight(1.2f);
        }

        private static void RenderMatchingTable(ColumnDescriptor card, List<string> leftCol, List<string> rightCol)
        {
            card.Item().PaddingTop(5).Table(table =>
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

                    table.Cell().PaddingVertical(2.5f).AlignMiddle().Text(termText).FontSize(9.5f);
                    table.Cell();
                    table.Cell().PaddingVertical(2.5f).AlignMiddle().Text(defText).FontSize(9.5f).LineHeight(1.15f);
                }
            });
        }

        private static void RenderCrosswordCard(ColumnDescriptor card, GeneratedTask task)
        {
            card.Item().Text(task.Title).FontSize(14).Bold();
            card.Item().PaddingTop(2).Text($"Вариант № {task.VariantNumber}")
                .FontSize(12).SemiBold().FontColor(Colors.Grey.Darken2);

            if (!string.IsNullOrWhiteSpace(task.Instructions))
                card.Item().PaddingTop(6).Text($"Задание: {task.Instructions}").FontSize(11).Italic();

            RenderCrosswordGrid(card, task.CrosswordGrid!);
            RenderCluesBlock(card, "По горизонтали:", task.HorizontalClues, 8);
            RenderCluesBlock(card, "По вертикали:", task.VerticalClues, 6);
        }

        private static void RenderCrosswordGrid(ColumnDescriptor card, string?[,] grid)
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
                    {
                        RenderGridCell(table, grid[r, c], cellSize, numberFontSize);
                    }
                }
            });
        }

        private static void RenderGridCell(TableDescriptor table, string? cellValue, float cellSize, float fontSize)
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

        private static void RenderCluesBlock(ColumnDescriptor card, string header, List<string>? clues, float topPadding)
        {
            if (clues == null || clues.Count == 0)
                return;

            card.Item().PaddingTop(topPadding).Text(header).FontSize(10).Bold();
            card.Item().PaddingTop(2).Text(string.Join(Environment.NewLine, clues)).FontSize(9.5f).LineHeight(1.15f);
        }
    }
}