using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace EducationalTaskGenerator.UI
{
    /// <summary>
    /// Логика взаимодействия для DataManagementControl.xaml
    /// </summary>
    public partial class DataManagementControl : UserControl
    {
        private IDataRepository _dataRepository;

        public DataManagementControl()
        {
            InitializeComponent();

            GradeComboBox.SelectionChanged += GradeComboBox_SelectionChanged;
            SubjectComboBox.SelectionChanged += SubjectComboBox_SelectionChanged;
            TopicComboBox.SelectionChanged += TopicComboBox_SelectionChanged;
        }

        public void SetRepository(IDataRepository repository)
        {
            _dataRepository = repository;
            GradeComboBox.SelectedIndex = 0; // запустит загрузку списков только когда реп готов
        }

        private void GradeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SubjectComboBox == null || TopicComboBox == null || _dataRepository == null)
                return;

            SubjectComboBox.Items.Clear();
            TopicComboBox.Items.Clear();
            if (TermsListView != null)
                TermsListView.Items.Clear();

            ComboBoxItem selectedGradeItem = GradeComboBox.SelectedItem as ComboBoxItem;
            if (selectedGradeItem == null || selectedGradeItem.Tag == null)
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

            ComboBoxItem gradeItem = GradeComboBox.SelectedItem as ComboBoxItem;
            if (gradeItem == null || gradeItem.Tag == null || !int.TryParse(gradeItem.Tag.ToString(), out int grade))
                return;

            ComboBoxItem subjectItem = SubjectComboBox.SelectedItem as ComboBoxItem;
            if (subjectItem == null || subjectItem.Tag == null)
                return;

            string subjectFolder = subjectItem.Tag.ToString();
            var topics = _dataRepository.GetTopics(grade, subjectFolder);
            foreach (var topic in topics)
            {
                TopicComboBox.Items.Add(new ComboBoxItem
                {
                    Content = string.IsNullOrWhiteSpace(topic.Name) ? "Без названия" : topic.Name,
                    Tag = topic
                });
            }

            if (TopicComboBox.Items.Count > 0)
                TopicComboBox.SelectedIndex = 0;
        }

        private void TopicComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            TermsListView.Items.Clear();
            ResetTermEditor();

            ComboBoxItem topicItem = TopicComboBox.SelectedItem as ComboBoxItem;
            if (topicItem == null || topicItem.Tag is not Topic selectedTopic)
            {
                return;
            }

            if (selectedTopic.Terms != null)
            {
                foreach (var term in selectedTopic.Terms)
                {
                    TermsListView.Items.Add(term);
                }
            }
        }

        private void CreateTopicButton_Click(object sender, RoutedEventArgs e)
        {
            CreateTopicButton.Visibility = Visibility.Collapsed;
            DeleteTopicButton.Visibility = Visibility.Collapsed;
            NewTopicPanel.Visibility = Visibility.Visible;
            NewTopicTextBox.Text = "";
            NewTopicTextBox.Focus();
        }

        private void CancelNewTopicButton_Click(object sender, RoutedEventArgs e)
        {
            NewTopicTextBox.Text = "";
            NewTopicPanel.Visibility = Visibility.Collapsed;
            CreateTopicButton.Visibility = Visibility.Visible;
            DeleteTopicButton.Visibility = Visibility.Visible;
        }

        private void SaveNewTopicButton_Click(object sender, RoutedEventArgs e)
        {
            string newTopicName = NewTopicTextBox.Text.Trim();
            if (string.IsNullOrEmpty(newTopicName))
            {
                MessageBox.Show("Введите название темы!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (GradeComboBox.SelectedItem is not ComboBoxItem gradeItem ||
                !int.TryParse(gradeItem.Tag?.ToString(), out int grade) ||
                SubjectComboBox.SelectedItem is not ComboBoxItem subjectItem ||
                subjectItem.Tag == null)
            {
                MessageBox.Show("Сначала выберите класс и предмет!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Topic newTopic = new Topic
            {
                Grade = grade,
                Subject = subjectItem.Tag.ToString(),
                Name = newTopicName,
                IsBuiltIn = false,
                Terms = new List<Term>()
            };

            TopicComboBox.Items.Add(new ComboBoxItem { Content = newTopicName, Tag = newTopic });
            TopicComboBox.SelectedIndex = TopicComboBox.Items.Count - 1;

            MessageBox.Show($"Тема '{newTopicName}' создана в памяти. Добавьте термины и сохраните изменения",
                "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            NewTopicPanel.Visibility = Visibility.Collapsed;
            CreateTopicButton.Visibility = Visibility.Visible;
            DeleteTopicButton.Visibility = Visibility.Visible;
        }

        private void TermsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TermsListView.SelectedItem is Term selectedTerm)
            {
                NewTermWordTextBox.Text = selectedTerm.Word;
                NewTermDefTextBox.Text = selectedTerm.Definition;
                SaveTermButton.Content = "Изменить";
                DeleteTermButton.IsEnabled = true;
            }
            else
            {
                ResetTermEditor();
            }
        }

        private void AddTermButton_Click(object sender, RoutedEventArgs e)
        {
            if (TopicComboBox.SelectedItem == null)
            {
                MessageBox.Show("Пожалуйста, выберите тему в навигации перед добавлением термина!",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string word = NewTermWordTextBox.Text.Trim();
            string definition = NewTermDefTextBox.Text.Trim();
            if (string.IsNullOrEmpty(word) || string.IsNullOrEmpty(definition))
            {
                MessageBox.Show("Заполните оба поля!", "Ошибка", MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            // если в таблице выбрана строка — обновляем её
            if (TermsListView.SelectedItem is Term selectedTerm)
            {
                selectedTerm.Word = word;
                selectedTerm.Definition = definition;
                TermsListView.Items.Refresh();
                ResetTermEditor();
            }
            else
            {
                // иначе добав новый термин
                TermsListView.Items.Add(new Term { Word = word, Definition = definition });
                NewTermWordTextBox.Text = "";
                NewTermDefTextBox.Text = "";
            }
        }

        private void DeleteTermButton_Click(object sender, RoutedEventArgs e)
        {
            if (TermsListView.SelectedItem is not Term selectedTerm)
                return;

            var result = MessageBox.Show($"Удалить термин «{selectedTerm.Word}»?",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                TermsListView.Items.Remove(selectedTerm);
                ResetTermEditor();
            }
        }

        private void ResetTermEditor()
        {
            TermsListView.SelectedItem = null;
            NewTermWordTextBox.Text = "";
            NewTermDefTextBox.Text = "";
            if (SaveTermButton != null) SaveTermButton.Content = "Добавить";
            if (DeleteTermButton != null) DeleteTermButton.IsEnabled = false;
        }

        private void SaveTopicToFileButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (TopicComboBox.SelectedItem is not ComboBoxItem topicItem ||
                    topicItem.Tag is not Topic currentTopic)
                {
                    MessageBox.Show("Выберите тему для сохранения!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (GradeComboBox.SelectedItem is ComboBoxItem gradeItem &&
                    int.TryParse(gradeItem.Tag?.ToString(), out int grade))
                {
                    currentTopic.Grade = grade;
                }

                if (SubjectComboBox.SelectedItem is ComboBoxItem subjectItem && subjectItem.Tag != null)
                {
                    currentTopic.Subject = subjectItem.Tag.ToString();
                }

                if (currentTopic.Terms == null)
                    currentTopic.Terms = new List<Term>();

                currentTopic.Terms.Clear();
                foreach (var item in TermsListView.Items)
                {
                    if (item is Term term)
                    {
                        currentTopic.Terms.Add(term);
                    }
                }

                _dataRepository.SaveTopic(currentTopic);

                MessageBox.Show("Тема и все её термины успешно сохранены!", "Сохранение",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeleteTopicButton_Click(object sender, RoutedEventArgs e)
        {
            if (TopicComboBox.SelectedItem is not ComboBoxItem topicItem ||
                topicItem.Tag is not Topic selectedTopic)
            {
                MessageBox.Show("Выберите тему для удаления!", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBoxResult result;

            if (selectedTopic.IsBuiltIn)
            {
                // ОСОБОЕ предупреждение для исходной темы из базового набора программы
                result = MessageBox.Show(
                    $"Внимание! Тема «{selectedTopic.Name}» входит в базовый учебный набор программы.\n\n" +
                    "После удаления её нельзя будет восстановить автоматически – только создать заново вручную.\n\n" +
                    "Вы действительно хотите удалить эту стандартную тему?",
                    "Удаление базовой темы программы",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Warning,
                    MessageBoxResult.No);
            }
            else
            {
                result = MessageBox.Show(
                    $"Удалить пользовательскую тему «{selectedTopic.Name}» и все её термины?",
                    "Подтверждение удаления",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question,
                    MessageBoxResult.No);
            }

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                _dataRepository.DeleteTopic(selectedTopic);

                int removedIndex = TopicComboBox.SelectedIndex;
                TopicComboBox.Items.Remove(topicItem);
                TermsListView.Items.Clear();
                ResetTermEditor();

                if (TopicComboBox.Items.Count > 0)
                    TopicComboBox.SelectedIndex = Math.Min(removedIndex, TopicComboBox.Items.Count - 1);

                MessageBox.Show($"Тема «{selectedTopic.Name}» удалена", "Удаление завершено",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось удалить тему:\n{ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void TermsListView_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (DefinitionColumn != null && TermsListView.ActualWidth > 210)
            {
                DefinitionColumn.Width = TermsListView.ActualWidth - 180 - 25;
            }
        }
    }
}