using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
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
        private readonly string _dataRootPath;
        private bool _isDarkTheme = false;

        public MainWindow()
        {
            _dataRootPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
            InitializeComponent();

            _dataRepository = new EducationalTaskGenerator.Management.DataRepository(_dataRootPath);

            PreviewPanel.BackRequested += (s, e) =>
            {
                ShowScreen(GeneratorPanel);
            };

            GradeComboBox.SelectedIndex = 2;
        }

        // НА ВРЕМЯ читать напрямую из джсонов
        private List<Topic> ReadTopicsDirectly(int grade, string subjectFolder)
        {
            var topics = new List<Topic>();
            string folderPath = Path.Combine(_dataRootPath, $"{grade}_class", subjectFolder);

            if (!Directory.Exists(folderPath))
                return topics;

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            foreach (string file in Directory.GetFiles(folderPath, "*.json"))
            {
                try
                {
                    string json = File.ReadAllText(file);
                    Topic topic = JsonSerializer.Deserialize<Topic>(json, options);

                    if (topic != null)
                    {
                        if (string.IsNullOrWhiteSpace(topic.Name))
                            topic.Name = Path.GetFileNameWithoutExtension(file);

                        topics.Add(topic);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка чтения файла {Path.GetFileName(file)}:\n{ex.Message}");
                }
            }

            return topics;
        }

        private void GradeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SubjectComboBox == null || TopicComboBox == null || string.IsNullOrEmpty(_dataRootPath))
                return;

            SubjectComboBox.Items.Clear();
            TopicComboBox.Items.Clear();

            ComboBoxItem selectedGradeItem = GradeComboBox.SelectedItem as ComboBoxItem;
            if (selectedGradeItem == null || selectedGradeItem.Tag == null)
                return;

            if (!int.TryParse(selectedGradeItem.Tag.ToString(), out int grade))
                return;

            string gradeFolder = Path.Combine(_dataRootPath, $"{grade}_class");
            if (!Directory.Exists(gradeFolder))
                return;

            foreach (string subjectDir in Directory.GetDirectories(gradeFolder))
            {
                string folderName = Path.GetFileName(subjectDir);
                string displayName = folderName;

                List<Topic> topics = ReadTopicsDirectly(grade, folderName);
                if (topics.Count > 0 && !string.IsNullOrWhiteSpace(topics[0].Subject))
                {
                    displayName = topics[0].Subject;
                }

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
            if (SubjectComboBox == null || TopicComboBox == null || GradeComboBox == null || string.IsNullOrEmpty(_dataRootPath))
                return;

            TopicComboBox.Items.Clear();

            ComboBoxItem gradeItem = GradeComboBox.SelectedItem as ComboBoxItem;
            if (gradeItem == null || gradeItem.Tag == null || !int.TryParse(gradeItem.Tag.ToString(), out int grade))
                return;

            ComboBoxItem subjectItem = SubjectComboBox.SelectedItem as ComboBoxItem;
            if (subjectItem == null || subjectItem.Tag == null)
                return;

            string subjectFolder = subjectItem.Tag.ToString();

            List<Topic> topics = ReadTopicsDirectly(grade, subjectFolder);

            if (topics != null)
            {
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
            this.FontSize = Math.Max(12, this.FontSize - 2);
        }

        private void NormalFontButton_Click(object sender, RoutedEventArgs e)
        {
            this.FontSize = 14;
        }

        private void IncreaseFontButton_Click(object sender, RoutedEventArgs e)
        {
            this.FontSize = Math.Min(20, this.FontSize + 2);
        }

        private void GenerateButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (GradeComboBox.SelectedItem is not ComboBoxItem gradeItem ||
                    SubjectComboBox.SelectedItem is not ComboBoxItem subjectItem ||
                    TopicComboBox.SelectedItem is not ComboBoxItem topicItem ||
                    topicItem.Tag is not Topic selectedTopic ||
                    TaskTypeComboBox.SelectedItem is not ComboBoxItem taskTypeItem ||
                    VariantsTextBox.SelectedItem is not ComboBoxItem variantsItem)
                {
                    MessageBox.Show("Пожалуйста, заполните все параметры генерации", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // настройки
                var config = new TaskConfiguration
                {
                    Grade = int.Parse(gradeItem.Tag.ToString()),
                    Subject = subjectItem.Tag.ToString(),
                    Topic = selectedTopic.Name,
                    TaskType = taskTypeItem.Tag?.ToString() ?? "Matching", 
                    VariantsCount = int.Parse(variantsItem.Content.ToString())
                };

                var generationService = new EducationalTaskGenerator.Didactic.TaskGenerationService(_dataRepository);
                List<GeneratedTask> tasks = generationService.GenerateTasks(config);

                if (tasks == null || tasks.Count == 0)
                {
                    MessageBox.Show("Не удалось сгенерировать задания. Проверьте количество терминов в теме", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string tempPdfPath = Path.Combine(Path.GetTempPath(), $"CurrentEducationalTask_{DateTime.Now:HHmmssfff}.pdf");
                IPdfExporter exporter = new EducationalTaskGenerator.Export.PdfExporter();

                exporter.Export(tasks, tempPdfPath);

                if (GeneratorPanel != null && PreviewPanel != null)
                {
                    GeneratorPanel.Visibility = Visibility.Collapsed;
                    PreviewPanel.Visibility = Visibility.Visible;
                    PreviewPanel.LoadPdf(tempPdfPath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при генерации задания:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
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
