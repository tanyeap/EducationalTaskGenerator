using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EducationalTaskGenerator.Export
{
    public class PdfExporter : IPdfExporter
    {
        public PdfExporter()
        {
            QuestPDF.Settings.License = LicenseType.Community;
            QuestPDF.Settings.UseSystemFonts = true;
        }

        // старый метод использует новый со списком из одного элемента
        public void Export(GeneratedTask task, string filePath)
        {
            if (task == null)
                throw new ArgumentNullException(nameof(task));

            Export(new List<GeneratedTask> { task }, filePath);
        }

        public void Export(List<GeneratedTask> tasks, string filePath)
        {
            if (tasks == null || tasks.Count == 0)
                throw new ArgumentException("Список заданий для экспорта пуст");

            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Не указан путь для сохранения PDF");

            bool isCrossword = tasks[0].Title != null &&
                               tasks[0].Title.Contains("Кроссворд", StringComparison.OrdinalIgnoreCase);

            bool isMatching = tasks[0].Title != null &&
                              tasks[0].Title.Contains("Соответств", StringComparison.OrdinalIgnoreCase);

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Content().Column(column =>
                    {
                        for (int i = 0; i < tasks.Count; i++)
                        {
                            var task = tasks[i];
                            var itemContainer = isCrossword ? column.Item() : column.Item().ShowEntire();

                            itemContainer.Column(card =>
                            {
                                card.Item().Text(task.Title)
                                    .FontSize(14).Bold().FontColor(Colors.Black);

                                card.Item().PaddingTop(2).Text($"Вариант № {task.VariantNumber}")
                                    .FontSize(12).SemiBold().FontColor(Colors.Grey.Darken2);

                                if (!string.IsNullOrWhiteSpace(task.Instructions))
                                {
                                    card.Item().PaddingTop(6).Text($"Задание: {task.Instructions}")
                                        .FontSize(11).Italic();
                                }

                                if (isCrossword && TryParseCrossword(task.Content, out var grid, out var cluesText))
                                {
                                    int rows = grid.Count;
                                    int cols = grid.Max(r => r.Count);
                                    // подбираем размер клетки, чтобы сетка всегда помещалась по ширине листа
                                    float cellSize = Math.Min(22f, 480f / Math.Max(1, cols));

                                    card.Item().PaddingTop(10).AlignCenter().Table(table =>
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
                                                bool hasCell = c < grid[r].Count && grid[r][c];
                                                if (hasCell)
                                                {
                                                    table.Cell()
                                                        .Width(cellSize)
                                                        .Height(cellSize)
                                                        .Border(1)
                                                        .BorderColor(Colors.Black)
                                                        .Background(Colors.White);
                                                }
                                                else
                                                {
                                                    table.Cell()
                                                        .Width(cellSize)
                                                        .Height(cellSize);
                                                }
                                            }
                                        }
                                    });

                                    card.Item().PaddingTop(10).Text(cluesText)
                                        .FontSize(10).LineHeight(1.2f);
                                }
                                else if (isMatching && TryParseMatchingColumns(task.Content, out var leftCol, out var rightCol))
                                {
                                    card.Item().PaddingTop(10).Table(table =>
                                    {
                                        table.ColumnsDefinition(columns =>
                                        {
                                            columns.RelativeColumn(4);
                                            columns.RelativeColumn(2);
                                            columns.RelativeColumn(6);
                                        });

                                        int rowsCount = Math.Max(leftCol.Count, rightCol.Count);
                                        for (int r = 0; r < rowsCount; r++)
                                        {
                                            string termText = r < leftCol.Count ? $"{leftCol[r]}  •" : "";
                                            string defText = r < rightCol.Count ? $"•  {rightCol[r]}" : "";

                                            table.Cell().PaddingVertical(6).AlignMiddle()
                                                .Text(termText).FontSize(11);

                                            table.Cell();

                                            table.Cell().PaddingVertical(6).AlignMiddle()
                                                .Text(defText).FontSize(11).LineHeight(1.25f);
                                        }
                                    });
                                }
                                else
                                {
                                    card.Item().PaddingTop(8).Text(task.Content)
                                        .FontSize(11).LineHeight(1.35f);
                                }
                            });

                            if (isCrossword && i < tasks.Count - 1)
                            {
                                column.Item().PageBreak();
                            }
                            else if (!isCrossword && i < tasks.Count - 1)
                            {
                                column.Item().PaddingVertical(14).Row(row =>
                                {
                                    row.AutoItem().Text("✂ ").FontSize(10).FontColor(Colors.Grey.Medium);
                                    row.RelativeItem().AlignMiddle().LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                                });
                            }
                        }

                        column.Item().PageBreak();

                        column.Item().Text("Ключи")
                            .FontSize(14).Bold().FontColor(Colors.Black);

                        foreach (var task in tasks)
                        {
                            column.Item().PaddingTop(8).Text($"Вариант № {task.VariantNumber} ({task.Title})")
                                .FontSize(11).SemiBold();

                            string cleanAnswers = (task.Answers ?? "Ответы не указаны")
                                .Replace("→", "(по гориз.) —")
                                .Replace("↓", "(по верт.) —");

                            column.Item().PaddingTop(3).Text(cleanAnswers)
                                .FontSize(9.5f).LineHeight(1.15f);
                        }
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.Span("Страница ");
                        x.CurrentPageNumber();
                        x.Span(" из ");
                        x.TotalPages();
                    });
                });
            })
            .GeneratePdf(filePath);
        }

        // для разбития "Соответствия" на левый (термины) и правый (опред) списки
        private bool TryParseMatchingColumns(string content, out List<string> terms, out List<string> definitions)
        {
            terms = new List<string>();
            definitions = new List<string>();

            if (string.IsNullOrWhiteSpace(content))
                return false;

            var lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                               .Select(l => l.Trim())
                               .ToList();

            bool readingDefinitions = false;
            foreach (var line in lines)
            {
                if (line.StartsWith("Термины", StringComparison.OrdinalIgnoreCase))
                {
                    readingDefinitions = false;
                    continue;
                }
                if (line.StartsWith("Определения", StringComparison.OrdinalIgnoreCase))
                {
                    readingDefinitions = true;
                    continue;
                }

                if (line.Length > 2 && char.IsLetter(line[0]) && (line[1] == '.' || line[1] == ')'))
                {
                    readingDefinitions = true;
                }

                if (readingDefinitions) definitions.Add(line);
                else terms.Add(line);
            }

            return terms.Count > 0 && definitions.Count > 0;
        }

        private bool TryParseCrossword(string content, out List<List<bool>> grid, out string cluesText)
        {
            grid = new List<List<bool>>();
            cluesText = string.Empty;

            if (string.IsNullOrWhiteSpace(content))
                return false;

            var allLines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            var clueLines = new List<string>();
            bool inClues = false;

            foreach (var rawLine in allLines)
            {
                if (!inClues && (rawLine.StartsWith("По горизонтали:") || rawLine.StartsWith("По вертикали:")))
                {
                    inClues = true;
                }

                if (inClues)
                {
                    if (!string.IsNullOrWhiteSpace(rawLine))
                        clueLines.Add(rawLine.Trim());
                }
                else if (rawLine.Contains('_'))
                {
                    var rowCells = new List<bool>();
                    for (int c = 0; c < rawLine.Length; c += 2)
                    {
                        rowCells.Add(rawLine[c] == '_');
                    }
                    grid.Add(rowCells);
                }
            }

            cluesText = string.Join(Environment.NewLine, clueLines);
            return grid.Count > 0;
        }
    }
}
