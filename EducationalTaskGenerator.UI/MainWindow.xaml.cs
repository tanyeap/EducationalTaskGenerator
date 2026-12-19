using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EducationalTaskGenerator.UI
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly ITaskGenerationService _generationService;
        private readonly IPdfExporter _pdfExporter;
        private readonly ComboBoxLoader _comboBoxLoader;
        private readonly AppearanceManager _appearanceManager;
        private readonly ExportFileNameBuilder _fileNameBuilder;

        public MainWindow(IDataRepository dataRepository, ITaskGenerationService generationService, IPdfExporter pdfExporter)
        {
            InitializeComponent();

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

        private void GradeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SubjectComboBox == null || TopicComboBox == null || _comboBoxLoader == null)
                return;

            TopicComboBox.Items.Clear();
            _comboBoxLoader.LoadSubjects(GradeComboBox, SubjectComboBox);
            UpdateTopicStatusBadge();
        }

        private void SubjectComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SubjectComboBox == null || TopicComboBox == null || GradeComboBox == null || _comboBoxLoader == null)
                return;

            _comboBoxLoader.LoadTopics(GradeComboBox, SubjectComboBox, TopicComboBox);

            UpdateTopicStatusBadge();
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
            string themeName = _appearanceManager.ToggleTheme();
            ThemeLabelText.Text = themeName;
            ThemeIconText.Text = themeName == "Тёмная" ? "\uE708" : "\uE706";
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
                VariantsTextBox.SelectedItem is not ComboBoxItem variantsItem)
            {
                return false;
            }

            config = new TaskConfiguration
            {
                Grade = int.Parse(gradeItem.Tag!.ToString()!),
                Subject = subjectItem.Tag!.ToString()!,
                Topic = selectedTopic.Name,
                TaskType = GetSelectedTaskType(),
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

        private void TopicComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateTopicStatusBadge();
        }

        private void TaskTypeCard_Checked(object sender, RoutedEventArgs e)
        {
            UpdateTopicStatusBadge();
        }

        private void NavGenerator_Click(object sender, RoutedEventArgs e)
        {
            if (PreviewPanel.Visibility == Visibility.Visible)
                ShowScreen(GeneratorPanel);
        }

        private string GetSelectedTaskType()
        {
            if (CrosswordCardRadio?.IsChecked == true)
                return "Crossword";

            if (OddOneOutCardRadio?.IsChecked == true)
                return "OddOneOut";

            return "Matching";
        }

        private void UpdateTopicStatusBadge()
        {
            if (TopicStatusText == null || TopicStatusDot == null || TopicComboBox == null)
                return;

            if (TopicComboBox.SelectedItem is not ComboBoxItem topicItem ||
                topicItem.Tag is not Topic selectedTopic)
            {
                SetStatusBadge("Тема не выбрана – создайте или выберите тему во вкладке «Управление данными».", "#D9534F");
                return;
            }

            CountTopicTerms(selectedTopic, out int validTerms, out int crosswordWords);
            (string text, string color) = BuildStatusInfo(GetSelectedTaskType(), validTerms, crosswordWords);
            SetStatusBadge(text, color);
        }

        private (string Text, string ColorHex) BuildStatusInfo(string taskType, int validTerms, int crosswordWords)
        {
            if (validTerms == 0)
                return ("В теме нет заполненных терминов – добавьте их во вкладке «Управление данными».", "#D9534F");

            if (taskType == "Crossword")
            {
                return crosswordWords < 3
                    ? ($"Терминов в теме: {validTerms}, но для кроссворда нужно минимум 3 отдельных слова без пробелов (сейчас: {crosswordWords}).", "#D9822B")
                    : ($"Терминов в теме: {validTerms} (подходят для кроссворда: {crosswordWords}) – готово к генерации.", "#2E9B5B");
            }

            if (taskType == "OddOneOut")
            {
                return validTerms < 5
                    ? ($"Терминов в теме: {validTerms} – для «Найди лишнее» нужно минимум 5.", "#D9822B")
                    : ($"Терминов в теме: {validTerms} – подходит для задания «Найди лишнее».", "#2E9B5B");
            }

            return validTerms < 2
                ? ($"Терминов в теме: {validTerms} – для «Соответствия» нужно минимум 2.", "#D9822B")
                : ($"Терминов в теме: {validTerms} – подходит для задания «Соответствие».", "#2E9B5B");
        }

        private void CountTopicTerms(Topic topic, out int validTerms, out int crosswordWords)
        {
            validTerms = 0;
            crosswordWords = 0;

            if (topic.Terms == null)
                return;

            foreach (Term term in topic.Terms)
            {
                if (term == null ||
                    string.IsNullOrWhiteSpace(term.Word) ||
                    string.IsNullOrWhiteSpace(term.Definition))
                    continue;

                validTerms++;
                string trimmedWord = term.Word.Trim();
                if (trimmedWord.Length >= 2 && !trimmedWord.Contains(' '))
                    crosswordWords++;
            }
        }

        private void SetStatusBadge(string text, string dotColorHex)
        {
            TopicStatusText.Text = text;
            TopicStatusDot.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(dotColorHex));
        }

        private void NavGenerator_Checked(object sender, RoutedEventArgs e)
        {
            if (!CanLeaveDataManagement())
                return;

            ShowScreen(GeneratorPanel);

            if (SubjectComboBox?.SelectedItem != null)
                _comboBoxLoader.LoadTopics(GradeComboBox, SubjectComboBox, TopicComboBox);

            UpdateTopicStatusBadge();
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
