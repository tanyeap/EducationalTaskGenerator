using EducationalTaskGenerator.Common.Models;
using EducationalTaskGenerator.Export;

namespace EducationalTaskGenerator.Tests
{
    [TestClass]
    public class PdfExporterTests
    {
        private readonly PdfExporter _exporter = new PdfExporter();
        private readonly List<string> _createdFiles = new List<string>();

        private string GetTempPdfPath(string prefix = "test")
        {
            string path = Path.Combine(Path.GetTempPath(), $"{prefix}_{Guid.NewGuid()}.pdf");
            _createdFiles.Add(path);
            return path;
        }

        [TestCleanup]
        public void Cleanup()
        {
            foreach (string file in _createdFiles)
            {
                if (File.Exists(file))
                    File.Delete(file);
            }
            _createdFiles.Clear();
        }

        [TestMethod]
        public void ExportNullTaskThrowsArgumentNullException()
        {
            string filePath = GetTempPdfPath();
            List<GeneratedTask> tasks = null;
            Assert.ThrowsExactly<ArgumentException>(() => _exporter.Export(tasks, filePath));
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("   ")]
        public void ExportInvalidFilePathThrowsArgumentException(string badPath)
        {
            var task = new GeneratedTask { Title = "Тест", Content = "Текст", VariantNumber = 1 };
            Assert.ThrowsExactly<ArgumentException>(() => _exporter.Export(new List<GeneratedTask> { task }, badPath));
        }

        [TestMethod]
        public void ExportMatchingTaskCreatesNonEmptyPdfFile()
        {
            string filePath = GetTempPdfPath();
            var task = new GeneratedTask
            {
                Title = "Соответствие: Глагол",
                VariantNumber = 1,
                Instructions = "Соедините понятия",
                MatchingLeftColumn = new List<string> { "Глагол", "Существительное" },
                MatchingRightColumn = new List<string> { "Обозначает предмет", "Обозначает действие" },
                Answers = "1 - Б, 2 - А"
            };

            _exporter.Export(new List<GeneratedTask> { task }, filePath);

            Assert.IsTrue(File.Exists(filePath));
            Assert.IsTrue(new FileInfo(filePath).Length > 0);
        }

        [TestMethod]
        public void ExportCrosswordTaskCreatesPdfFile()
        {
            string filePath = GetTempPdfPath();
            var grid = new string[3, 3]
            {
                { "1", "", "" },
                { null, "2", null },
                { null, "", null }
            };

            var task = new GeneratedTask
            {
                Title = "Кроссворд",
                VariantNumber = 1,
                CrosswordGrid = grid,
                HorizontalClues = new List<string> { "1. Вопрос по горизонтали" },
                VerticalClues = new List<string> { "2. Вопрос по вертикали" }
            };

            _exporter.Export(new List<GeneratedTask> { task }, filePath, includeAnswers: true);

            Assert.IsTrue(File.Exists(filePath));
        }

        [TestMethod]
        public void ExportWithoutAnswersCreatesSmallerPdfThanWithAnswers()
        {
            string withAnswersPath = GetTempPdfPath("with");
            string withoutAnswersPath = GetTempPdfPath("without");

            var task = new GeneratedTask
            {
                Title = "Найди лишнее",
                VariantNumber = 1,
                Content = "1. Берёза, дуб, ромашка, сосна",
                Answers = "1. Ромашка (травянистое растение)"
            };

            _exporter.Export(new List<GeneratedTask> { task }, withAnswersPath, includeAnswers: true);
            _exporter.Export(new List<GeneratedTask> { task }, withoutAnswersPath, includeAnswers: false);

            Assert.IsTrue(File.Exists(withoutAnswersPath));
            Assert.IsTrue(new FileInfo(withoutAnswersPath).Length < new FileInfo(withAnswersPath).Length);
        }

        [TestMethod]
        public void ExportNullListThrowsArgumentException()
        {
            string filePath = GetTempPdfPath();
            List<GeneratedTask> tasks = null;
            Assert.ThrowsExactly<ArgumentException>(() => _exporter.Export(tasks, filePath));
        }

        [TestMethod]
        public void ExportClassBatchWithDuplicateVariantsCreatesPdfFile()
        {
            string filePath = GetTempPdfPath("class_batch");
            var variant1 = new GeneratedTask { Title = "Найди лишнее", VariantNumber = 1, Content = "1. Дуб, клён, ромашка", Answers = "Ромашка" };
            var variant2 = new GeneratedTask { Title = "Найди лишнее", VariantNumber = 2, Content = "1. Волк, лиса, воробей", Answers = "Воробей" };

            var tasksForClass = new List<GeneratedTask>();
            for (int i = 0; i < 25; i++)
            {
                tasksForClass.Add(i % 2 == 0 ? variant1 : variant2);
            }

            _exporter.Export(tasksForClass, filePath, includeAnswers: true);

            Assert.IsTrue(File.Exists(filePath));
            Assert.IsTrue(new FileInfo(filePath).Length > 0);
        }

        [TestMethod]
        public void ExportMismatchedMatchingColumnsAndSpecialCharsDoesNotThrow()
        {
            string filePath = GetTempPdfPath("mismatched");
            var task = new GeneratedTask
            {
                Title = "Тема: «Числа» — 2 класс",
                VariantNumber = 1,
                MatchingLeftColumn = new List<string> { "5 + 5", "10 − 3", "2 × 4" },
                MatchingRightColumn = new List<string> { "10" },
                Answers = "1 - А"
            };

            _exporter.Export(new List<GeneratedTask> { task }, filePath);

            Assert.IsTrue(File.Exists(filePath));
        }

        [TestMethod]
        public void ExportToBytesReturnsValidPdfBytes()
        {
            var task = new GeneratedTask
            {
                Title = "Тест в памяти",
                VariantNumber = 1,
                Content = "1. Слово 1, слово 2, слово 3, слово 4",
                Answers = "1. Слово 4"
            };

            byte[] pdfBytes = _exporter.ExportToBytes(new List<GeneratedTask> { task }, includeAnswers: true);

            Assert.IsNotNull(pdfBytes);
            Assert.IsTrue(pdfBytes.Length > 0);

            Assert.AreEqual((byte)'%', pdfBytes[0]);
            Assert.AreEqual((byte)'P', pdfBytes[1]);
            Assert.AreEqual((byte)'D', pdfBytes[2]);
            Assert.AreEqual((byte)'F', pdfBytes[3]);
        }
    }
}