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
            GeneratedTask task = null;
            Assert.ThrowsExactly<ArgumentNullException>(() => _exporter.Export(task, filePath));
        }

        [TestMethod]
        public void ExportEmptyListThrowsArgumentException()
        {
            string filePath = GetTempPdfPath();
            Assert.ThrowsExactly<ArgumentException>(() => _exporter.Export(new List<GeneratedTask>(), filePath));
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("   ")]
        public void ExportInvalidFilePathThrowsArgumentException(string badPath)
        {
            var task = new GeneratedTask { Title = "Тест", Content = "Текст", VariantNumber = 1 };
            Assert.ThrowsExactly<ArgumentException>(() => _exporter.Export(task, badPath));
        }
    }
}