using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using EducationalTaskGenerator.Didactic;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace EducationalTaskGenerator.UI
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly TaskGenerationService _generationService;
        private readonly IPdfExporter _pdfExporter;
        private readonly ComboBoxLoader _comboBoxLoader;
        private readonly AppearanceManager _appearanceManager;
        private readonly ExportFileNameBuilder _fileNameBuilder;

        public MainWindow(IDataRepository dataRepository, TaskGenerationService generationService, IPdfExporter pdfExporter)
        {
            InitializeComponent();

            StateChanged += MainWindow_StateChanged;

            _generationService = generationService;
            _pdfExporter = pdfExporter;
            _comboBoxLoader = new ComboBoxLoader(dataRepository);
            _appearanceManager = new AppearanceManager(this, Application.Current.Resources);
            _fileNameBuilder = new ExportFileNameBuilder();

            DataManagementPanel.SetRepository(dataRepository);

            PreviewPanel.BackRequested += (s, e) =>
            {
                ShowScreen(GeneratorPanel);
            };

            GradeComboBox.SelectedIndex = 0;
        }

        private void MainWindow_StateChanged(object sender, EventArgs e)
        {
            if (WindowState == WindowState.Maximized)
            {
                RootBorder.Padding = new Thickness(7);
                RootBorder.CornerRadius = new CornerRadius(0);
            }
            else
            {
                RootBorder.Padding = new Thickness(0);
                RootBorder.CornerRadius = new CornerRadius(12);
            }
        }

        private void GradeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SubjectComboBox == null || TopicComboBox == null || _comboBoxLoader == null)
                return;

            TopicComboBox.Items.Clear();
            _comboBoxLoader.LoadSubjects(GradeComboBox, SubjectComboBox);
        }

        private void SubjectComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SubjectComboBox == null || TopicComboBox == null || GradeComboBox == null || _comboBoxLoader == null)
                return;

            _comboBoxLoader.LoadTopics(GradeComboBox, SubjectComboBox, TopicComboBox);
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

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!CanLeaveDataManagement())
            {
                e.Cancel = true;
                return;
            }

            base.OnClosing(e);
        }

        private void ThemeToggleButton_Click(object sender, RoutedEventArgs e)
        {
            ThemeToggleButton.Content = _appearanceManager.ToggleTheme();
        }

        private void DecreaseFontButton_Click(object sender, RoutedEventArgs e)
        {
            _appearanceManager.DecreaseFont();
        }

        private void NormalFontButton_Click(object sender, RoutedEventArgs e)
        {
            _appearanceManager.ResetFont();
        }

        private void IncreaseFontButton_Click(object sender, RoutedEventArgs e)
        {
            _appearanceManager.IncreaseFont();
        }

        private void GenerateButton_Click(object sender, RoutedEventArgs e)
        {
            GenerateButton.IsEnabled = false;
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
            finally
            {
                GenerateButton.IsEnabled = true;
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

        // метод просит TaskGenerationService создать варианты заданий, размножает их на класс и передаёт байты на предпросмотр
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

            // генерирует PDF в оперативную память без сохранения временного файла
            byte[] pdfBytes = _pdfExporter.ExportToBytes(tasks, includeAnswers);

            string subjectDisplayName = (SubjectComboBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? config.Subject;
            string defaultFileName = _fileNameBuilder.BuildPdfFileName(
                subjectDisplayName,
                config.Grade,
                config.Topic,
                config.TaskType);

            ShowScreen(PreviewPanel);
            PreviewPanel.LoadPdf(pdfBytes, defaultFileName);
        }

        private List<GeneratedTask> ExpandTasksForClass(List<GeneratedTask> baseTasks, int targetCount)
        {
            var expanded = new List<GeneratedTask>(targetCount);
            for (int i = 0; i < targetCount; i++)
                expanded.Add(baseTasks[i % baseTasks.Count]);

            return expanded;
        }

        private void ShowScreen(UIElement screenToShow)
        {
            if (GeneratorPanel == null || DataManagementPanel == null || PreviewPanel == null || AboutPanel == null)
                return;

            if (PreviewPanel.Visibility == Visibility.Visible && screenToShow != PreviewPanel)
                PreviewPanel.ClearPreview();

            GeneratorPanel.Visibility = Visibility.Collapsed;
            DataManagementPanel.Visibility = Visibility.Collapsed;
            PreviewPanel.Visibility = Visibility.Collapsed;
            AboutPanel.Visibility = Visibility.Collapsed;

            screenToShow.Visibility = Visibility.Visible;
        }
        private bool CanLeaveDataManagement()
        {
            if (DataManagementPanel == null || DataManagementPanel.Visibility != Visibility.Visible)
                return true;

            if (!DataManagementPanel.HasPendingWork)
                return true;

            var result = MessageBox.Show(
                "У вас есть несохранённые изменения или незавершённое редактирование.\n\n" +
                "Вы уверены, что хотите покинуть вкладку без сохранения?",
                "Несохранённые данные",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning,
                MessageBoxResult.No);

            if (result != MessageBoxResult.Yes)
            {
                DataNavRadioButton.IsChecked = true;
                return false;
            }

            DataManagementPanel.DiscardPendingWork();
            return true;
        }

        private void NavGenerator_Checked(object sender, RoutedEventArgs e)
        {
            if (!CanLeaveDataManagement())
                return;

            ShowScreen(GeneratorPanel);

            if (SubjectComboBox?.SelectedItem != null)
                _comboBoxLoader.LoadTopics(GradeComboBox, SubjectComboBox, TopicComboBox);
        }

        private void NavData_Checked(object sender, RoutedEventArgs e)
        {
            ShowScreen(DataManagementPanel);
        }

        private void NavAbout_Checked(object sender, RoutedEventArgs e)
        {
            if (!CanLeaveDataManagement())
                return;

            ShowScreen(AboutPanel);
        }
    }
}
