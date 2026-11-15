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
        }

        public void Export(GeneratedTask task, string filePath)
        {
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(12).FontFamily(QuestPDF.Helpers.Fonts.Lato));

                    page.Header()
                        .Text(task.Title)
                        .SemiBold().FontSize(20);

                    page.Content()
                        .PaddingVertical(1, Unit.Centimetre)
                        .Column(column =>
                        {
                            column.Spacing(10);

                            column.Item()
                                .Text($"Вариант {task.VariantNumber}")
                                .FontSize(14).Bold();

                            column.Item()
                                .Text(task.Instructions)
                                .Italic();

                            column.Item()
                                .PaddingTop(10)
                                .Text(task.Content)
                                .FontSize(12);

                            if (!string.IsNullOrWhiteSpace(task.Answers))
                            {
                                column.Item().PaddingTop(20).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);

                                column.Item()
                                    .PaddingTop(10)
                                    .Text("Ответы для проверки:")
                                    .Bold();

                                column.Item()
                                    .Text(task.Answers)
                                    .FontSize(11);
                            }
                        });
                });
            })
            .GeneratePdf(filePath);
        }
    }
}
