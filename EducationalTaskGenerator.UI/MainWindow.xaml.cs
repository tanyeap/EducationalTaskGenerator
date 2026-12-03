using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using EducationalTaskGenerator.Didactic;
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace EducationalTaskGenerator.UI
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly IDataRepository _dataRepository;
        private readonly TaskGenerationService _generationService;
        private readonly IPdfExporter _pdfExporter;

        private bool _isDarkTheme = false;

        public MainWindow(IDataRepository dataRepository, TaskGenerationService generationService,IPdfExporter pdfExporter)
        {
            CleanupOldTempFiles();

            InitializeComponent();

            _dataRepository = dataRepository;
            _generationService = generationService;
            _pdfExporter = pdfExporter;

            DataManagementPanel.SetRepository(_dataRepository);

            PreviewPanel.BackRequested += (s, e) =>
            {
                ShowScreen(GeneratorPanel);
            };

            GradeComboBox.SelectedIndex = 0;
        }

        // метод для удаления старых файлов от прошлых запусков программы
        private void CleanupOldTempFiles()
        {
            try
            {
                string tempFolder = Path.GetTempPath();
                // по маске названия ищем только наши файлы
                string[] oldFiles = Directory.GetFiles(tempFolder, "CurrentEducationalTask_*.pdf");

                foreach (string file in oldFiles)
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch
                    {
                        // пропускаем ошибки для отдельных файлов (например, если они открыты в другой программе)
                    }
                }
            }
            catch
            {
                // пропускаем ошибки доступа к самой Temp
            }
        }

        private void GradeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SubjectComboBox == null || TopicComboBox == null || _dataRepository == null)
                return;

            SubjectComboBox.Items.Clear();
            TopicComboBox.Items.Clear();

            if (GradeComboBox.SelectedItem is not ComboBoxItem selectedGradeItem || selectedGradeItem.Tag == null)
                return;

            if (!int.TryParse(selectedGradeItem.Tag.ToString(), out int grade))
                return;

            foreach (string folderName in _dataRepository.GetSubjects(grade))
            {
                var topics = _dataRepository.GetTopics(grade, folderName);
                string displayName = topics.Count > 0 && !string.IsNullOrWhiteSpace(topics[0].Subject)
                    ? topics[0].Subject
                    : folderName;

                SubjectComboBox.Items.Add(new ComboBoxItem
                {
                    Content = displayName,
                    Tag = folderName
                });
            }

            if (SubjectComboBox.Items.Count > 0)
                SubjectComboBox.SelectedIndex = 0;
        }

        private void SubjectComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SubjectComboBox == null || TopicComboBox == null || GradeComboBox == null || _dataRepository == null)
                return;

            TopicComboBox.Items.Clear();

            if (GradeComboBox.SelectedItem is not ComboBoxItem gradeItem ||
                gradeItem.Tag == null ||
                !int.TryParse(gradeItem.Tag.ToString(), out int grade))
                return;

            if (SubjectComboBox.SelectedItem is not ComboBoxItem subjectItem || subjectItem.Tag == null)
                return;

            string subjectFolder = subjectItem.Tag.ToString()!;
            List<Topic> topics = _dataRepository.GetTopics(grade, subjectFolder);

            foreach (Topic topic in topics)
            {
                if (topic != null)
                {
                    TopicComboBox.Items.Add(new ComboBoxItem
                    {
                        Content = string.IsNullOrWhiteSpace(topic.Name) ? "Без названия" : topic.Name,
                        Tag = topic
                    });
                }
            }

            if (TopicComboBox.Items.Count > 0)
                TopicComboBox.SelectedIndex = 0;
        }

        private void DragWindow(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                this.DragMove();
            }
        }

        private void MinimizeWindow(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        private void MaximizeWindow(object sender, RoutedEventArgs e)
        {
            if (this.WindowState == WindowState.Maximized)
                this.WindowState = WindowState.Normal;
            else
                this.WindowState = WindowState.Maximized;
        }

        private void CloseWindow(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void ThemeToggleButton_Click(object sender, RoutedEventArgs e)
        {
            _isDarkTheme = !_isDarkTheme;
            var res = Application.Current.Resources;

            if (_isDarkTheme)
            {
                ThemeToggleButton.Content = "Тёмная";

                res["BgColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#181A20"));
                res["CardBgColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#22252E"));
                res["PrimaryColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#6C84E8"));
                res["SidebarBgColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E2028"));
                res["ActiveItemColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2C3142"));
                res["TextColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F2F4F8"));
                res["TextMutedColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#9AA3B8"));
                res["BorderColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#323644"));
            }
            else
            {
                ThemeToggleButton.Content = "Светлая";

                res["BgColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F2F5FA"));
                res["CardBgColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFFFF"));
                res["PrimaryColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#5A72D8"));
                res["SidebarBgColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EDF1F8"));
                res["ActiveItemColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DFE7F8"));
                res["TextColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1C1E23"));
                res["TextMutedColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7A8499"));
                res["BorderColor"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D0D5E0"));
            }
        }

        private void DecreaseFontButton_Click(object sender, RoutedEventArgs e)
        {
            UpdateAppFontSize(Math.Max(12, this.FontSize - 2));
        }

        private void NormalFontButton_Click(object sender, RoutedEventArgs e)
        {
            UpdateAppFontSize(14);
        }

        private void IncreaseFontButton_Click(object sender, RoutedEventArgs e)
        {
            UpdateAppFontSize(Math.Min(20, this.FontSize + 2));
        }

        private void UpdateAppFontSize(double baseSize)
        {
            this.FontSize = baseSize;
            double delta = baseSize - 14;
            var res = Application.Current.Resources;
            res["BaseFontSize"] = 14 + delta;
            res["SubheaderFontSize"] = 15 + delta;
            res["SectionFontSize"] = 18 + delta;
            res["TitleFontSize"] = 28 + delta;
        }

        private void GenerateButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!TryBuildConfiguration(out TaskConfiguration config))
                {
                    MessageBox.Show("Пожалуйста, заполните все параметры генерации",
                        "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var dialog = new StudentsCountDialog { Owner = this };
                if (dialog.ShowDialog() != true)
                    return;

                GenerateAndExportPdf(config, dialog.StudentsCount, dialog.IncludeAnswers);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при генерации задания:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool TryBuildConfiguration(out TaskConfiguration config)
        {
            config = null;
            if (GradeComboBox.SelectedItem is not ComboBoxItem gradeItem ||
                SubjectComboBox.SelectedItem is not ComboBoxItem subjectItem ||
                TopicComboBox.SelectedItem is not ComboBoxItem topicItem ||
                topicItem.Tag is not Topic selectedTopic ||
                TaskTypeComboBox.SelectedItem is not ComboBoxItem taskTypeItem ||
                VariantsTextBox.SelectedItem is not ComboBoxItem variantsItem)
            {
                return false;
            }

            config = new TaskConfiguration
            {
                Grade = int.Parse(gradeItem.Tag!.ToString()!),
                Subject = subjectItem.Tag!.ToString()!,
                Topic = selectedTopic.Name,
                TaskType = taskTypeItem.Tag?.ToString() ?? "Matching",
                VariantsCount = int.Parse(variantsItem.Content!.ToString()!)
            };
            return true;
        }

        // метод просит TaskGenerationService создать варианты заданий, размножает их на класс и передаёт на экспорт
        private void GenerateAndExportPdf(TaskConfiguration config, int studentsCount, bool includeAnswers)
        {
            List<GeneratedTask> tasks = _generationService.GenerateTasks(config);

            if (tasks == null || tasks.Count == 0)
            {
                MessageBox.Show("Не удалось сгенерировать задания. Проверьте количество терминов в теме",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            tasks = ExpandTasksForClass(tasks, studentsCount);
            string tempPdfPath = Path.Combine(Path.GetTempPath(), $"CurrentEducationalTask_{DateTime.Now:HHmmssfff}.pdf");

            _pdfExporter.Export(tasks, tempPdfPath, includeAnswers);

            ShowScreen(PreviewPanel);
            PreviewPanel.LoadPdf(tempPdfPath);
        }

        private static List<GeneratedTask> ExpandTasksForClass(List<GeneratedTask> baseTasks, int targetCount)
        {
            var expanded = new List<GeneratedTask>(targetCount);
            for (int i = 0; i < targetCount; i++)
            {
                expanded.Add(baseTasks[i % baseTasks.Count]);
            }
            return expanded;
        }

        private void ShowScreen(UIElement screenToShow)
        {
            if (GeneratorPanel == null || DataManagementPanel == null || PreviewPanel == null || AboutPanel == null)
                return;

            GeneratorPanel.Visibility = Visibility.Collapsed;
            DataManagementPanel.Visibility = Visibility.Collapsed;
            PreviewPanel.Visibility = Visibility.Collapsed;
            AboutPanel.Visibility = Visibility.Collapsed;

            screenToShow.Visibility = Visibility.Visible;
        }

        private void NavGenerator_Checked(object sender, RoutedEventArgs e)
        {
            ShowScreen(GeneratorPanel);

            if (SubjectComboBox?.SelectedItem != null)
                SubjectComboBox_SelectionChanged(SubjectComboBox, null!);
        }

        private void NavData_Checked(object sender, RoutedEventArgs e)
        {
            ShowScreen(DataManagementPanel);
        }

        private void NavAbout_Checked(object sender, RoutedEventArgs e)
        {
            ShowScreen(AboutPanel);
        }
    }
}
