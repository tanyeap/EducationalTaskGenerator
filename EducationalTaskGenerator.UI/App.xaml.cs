using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Didactic;
using EducationalTaskGenerator.Export;
using EducationalTaskGenerator.Management;
using System.Windows;

namespace EducationalTaskGenerator.UI
{
    /// <summary>
    /// Логика взаимодействия для App.xaml
    /// </summary>
    public partial class App : Application
    {
        // реализация паттерна Dependency Injection ???
        // => архитектура слабо связана
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // чтобы MainWindow сам не создавал нужные инструменты,
            // сделаем так, чтобы он подтягивал их через свой конструктор
            IDataRepository dataRepository = new DataRepository();
            IPdfExporter pdfExporter = new PdfExporter();
            TaskGenerationService generationService = new TaskGenerationService(dataRepository);

            // внедряем готовые сервисы в главное окно через конструктор
            MainWindow mainWindow = new MainWindow(dataRepository, generationService, pdfExporter);

            mainWindow.Show();
        }
    }
}
