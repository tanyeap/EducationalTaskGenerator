using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EducationalTaskGenerator.Export
{
    public class PdfExporter : IPdfExporter
    {
        private readonly IReadOnlyList<ITaskCardRenderer> _cardRenderers;

        public PdfExporter()
        {
            QuestPDF.Settings.License = LicenseType.Community;
            QuestPDF.Settings.UseSystemFonts = true;

            _cardRenderers = new List<ITaskCardRenderer>
            {
                new CrosswordPdfRenderer(),
                new MatchingPdfRenderer(),
                new TextTaskPdfRenderer()
            };
        }

        public void Export(List<GeneratedTask> tasks, string filePath, bool includeAnswers = true)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Не указан путь для сохранения PDF");

            File.WriteAllBytes(filePath, ExportToBytes(tasks, includeAnswers));
        }

        public byte[] ExportToBytes(List<GeneratedTask> tasks, bool includeAnswers = true)
        {
            return BuildDocument(tasks, includeAnswers).GeneratePdf();
        }

        private IDocument BuildDocument(List<GeneratedTask> tasks, bool includeAnswers)
        {
            if (tasks == null || tasks.Count == 0)
                throw new ArgumentException("Список заданий для экспорта пуст");

            bool isCompact = tasks.All(t => t is not CrosswordTask);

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

        private void ConfigurePage(PageDescriptor page, bool isCompact)
        {
            page.Size(PageSizes.A4);
            page.Margin(isCompact ? 1.0f : 1.4f, Unit.Centimetre);
            page.PageColor(Colors.White);
            page.DefaultTextStyle(x => x.FontSize(14));
        }

        private void RenderFooter(PageDescriptor page)
        {
            page.Footer().AlignCenter().Text(x =>
            {
                x.Span("Страница ");
                x.CurrentPageNumber();
                x.Span(" из ");
                x.TotalPages();
            });
        }

        private void RenderTasksList(ColumnDescriptor column, List<GeneratedTask> tasks)
        {
            for (int i = 0; i < tasks.Count; i++)
            {
                var task = tasks[i];
                var renderer = ResolveRenderer(task);

                if (task is CrosswordTask)
                    column.Item().Column(card => renderer.Render(card, task));
                else
                    column.Item().ShowEntire().Column(card => renderer.Render(card, task));

                if (i < tasks.Count - 1)
                    RenderTaskSeparator(column, task is CrosswordTask);
            }
        }

        private ITaskCardRenderer ResolveRenderer(GeneratedTask task)
        {
            return _cardRenderers.First(r => r.CanRender(task));
        }

        private void RenderTaskSeparator(ColumnDescriptor column, bool isCrossword)
        {
            if (isCrossword)
            {
                column.Item().PageBreak();
                return;
            }

            column.Item().ShowEntire().PaddingVertical(6).Row(row =>
            {
                row.RelativeItem().AlignMiddle().LineHorizontal(0.8f).LineColor(Colors.Grey.Lighten1);
            });
        }

        private void RenderAnswersSection(ColumnDescriptor column, List<GeneratedTask> tasks)
        {
            column.Item().PageBreak();
            column.Item().Text("Ключи для быстрой проверки")
                .FontSize(14).Bold().FontColor(Colors.Black);

            var uniqueVariants = tasks
                .GroupBy(t => t.VariantNumber)
                .Select(g => g.First());

            foreach (var task in uniqueVariants)
            {
                column.Item().ShowEntire().PaddingTop(6).Column(ans =>
                {
                    ans.Item().Text($"Вариант № {task.VariantNumber} ({task.Title})")
                        .FontSize(12.5f).SemiBold();

                    ans.Item().PaddingTop(2).Text(task.Answers ?? "Ответы не указаны")
                        .FontSize(12).LineHeight(1.15f);
                });
            }
        }
    }
}