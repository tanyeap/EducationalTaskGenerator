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
        private const int MaxWordLength = 50;
        private const int MaxDefinitionLength = 300;
        private const int MaxTopicNameLength = 80;

        private IDataRepository _dataRepository;
        private bool _hasUnsavedChanges;
        private bool _isRevertingSelection;

        public DataManagementControl()
        {
            InitializeComponent();

            GradeComboBox.SelectionChanged += GradeComboBox_SelectionChanged;
            SubjectComboBox.SelectionChanged += SubjectComboBox_SelectionChanged;
            TopicComboBox.SelectionChanged += TopicComboBox_SelectionChanged;

            TermsListView.PreviewMouseLeftButtonDown += TermsListView_PreviewMouseLeftButtonDown;
            TermsListView.KeyDown += TermsListView_KeyDown;
        }

        // проверка незавершённой работы на вкладке
        public bool HasPendingWork =>
            _hasUnsavedChanges ||
            NewTopicPanel.Visibility == Visibility.Visible ||
            TermsListView.SelectedItem != null ||
            !string.IsNullOrWhiteSpace(NewTermWordTextBox.Text) ||
            !string.IsNullOrWhiteSpace(NewTermDefTextBox.Text);

        // сбрасывает незавершённый ввод, если пользователь решил уйти со вкладки
        public void DiscardPendingWork()
        {
            _hasUnsavedChanges = false;

            NewTopicTextBox.Text = "";
            NewTopicPanel.Visibility = Visibility.Collapsed;
            CreateTopicButton.Visibility = Visibility.Visible;
            DeleteTopicButton.Visibility = Visibility.Visible;

            ResetTermEditor();

            // перезагружаем текущую тему с диска, чтобы откатить несохранённые правки базовой темы
            TopicComboBox_SelectionChanged(TopicComboBox, null);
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

            TopicComboBox.Items.Clear();
            TermsListView?.Items.Clear();
            ComboBoxLoader.LoadSubjects(_dataRepository, GradeComboBox, SubjectComboBox);
        }

        private void SubjectComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SubjectComboBox == null || TopicComboBox == null || GradeComboBox == null || _dataRepository == null)
                return;

            ComboBoxLoader.LoadTopics(_dataRepository, GradeComboBox, SubjectComboBox, TopicComboBox);
        }

        private void TopicComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // если мы сейчас программно возвращаем прошлую тему после нажатия "нет"
            // или пользователь отказался от перехода - выходим и ничего не перезагружаем
            if (_isRevertingSelection || !ConfirmTopicSwitch(e))
                return;

            _hasUnsavedChanges = false;
            TermsListView.Items.Clear();
            ResetTermEditor();

            if (TopicComboBox.SelectedItem is not ComboBoxItem topicItem || topicItem.Tag is not Topic selectedTopic)
                return;

            // подгружаем актуальную версию темы с диска, чтобы откатить несохранённые правки базовой темы,
            // если пользователь ранее менял её в таблице и не сделал сохранения изменений в файл
            Topic freshTopic = _dataRepository?.GetTopic(selectedTopic.Grade, selectedTopic.Subject, selectedTopic.Name) ?? selectedTopic;
            topicItem.Tag = freshTopic;

            if (freshTopic.Terms != null)
            {
                foreach (var term in freshTopic.Terms)
                    TermsListView.Items.Add(term);
            }
        }

        // проверяет, можно ли переключиться на другую тему, если в текущей есть несохранённая работа
        private bool ConfirmTopicSwitch(SelectionChangedEventArgs e)
        {
            // если смена вызвана программно, либо это первичная загрузка списка, либо пользователь ничего никуда не вводил
            // тогда разрешаем переход без вопросов
            if (e == null || e.RemovedItems.Count == 0 || !HasPendingWork)
                return true;

            var result = MessageBox.Show(
                "В текущей теме есть несохранённые изменения.\n\nПереключиться на другую тему без сохранения?",
                "Несохранённые данные", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);

            if (result == MessageBoxResult.Yes)
                return true;

            // если пользователь нажал "нет"
            // тогда возвращаем выбор на прежнюю тему (e.RemovedItems[0])
            _isRevertingSelection = true;
            TopicComboBox.SelectedItem = e.RemovedItems[0];
            _isRevertingSelection = false;
            return false;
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

            if (newTopicName.Length > MaxTopicNameLength)
            {
                MessageBox.Show(
                    $"Название темы слишком длинное!\n\nМаксимальная длина — {MaxTopicNameLength} символов (сейчас: {newTopicName.Length})",
                    "Ограничение длины", MessageBoxButton.OK, MessageBoxImage.Warning);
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

            try
            {
                Topic newTopic = new Topic
                {
                    Grade = grade,
                    Subject = subjectItem.Tag.ToString(),
                    Name = newTopicName,
                    IsBuiltIn = false,
                    Terms = new List<Term>()
                };

                NewTopicPanel.Visibility = Visibility.Collapsed;
                CreateTopicButton.Visibility = Visibility.Visible;
                DeleteTopicButton.Visibility = Visibility.Visible;

                TopicComboBox.Items.Add(new ComboBoxItem { Content = newTopicName, Tag = newTopic });
                TopicComboBox.SelectedIndex = TopicComboBox.Items.Count - 1;

                SaveCurrentTopic(false);
                MessageBox.Show($"Тема «{newTopicName}» создана и сохранена. Добавьте в неё термины.",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось создать тему:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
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

        // снять выделение с термина при клике по пустому месту таблицы или при повторном клике по уже выбранному термину
        private void TermsListView_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            var item = ItemsControl.ContainerFromElement(TermsListView, e.OriginalSource as DependencyObject) as ListViewItem;
            if (item == null || item.IsSelected)
            {
                ResetTermEditor();
                e.Handled = true;
            }
        }

        // снятие выделения по нажатию escape
        private void TermsListView_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Escape)
                ResetTermEditor();
        }

        private void AddTermButton_Click(object sender, RoutedEventArgs e)
        {
            if (TopicComboBox.SelectedItem is not ComboBoxItem topicItem || topicItem.Tag is not Topic currentTopic)
            {
                MessageBox.Show("Пожалуйста, выберите тему в навигации перед добавлением термина!",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string word = NewTermWordTextBox.Text.Trim();
            string definition = NewTermDefTextBox.Text.Trim();
            if (string.IsNullOrEmpty(word) || string.IsNullOrEmpty(definition))
            {
                MessageBox.Show("Заполните оба поля!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (word.Length > MaxWordLength || definition.Length > MaxDefinitionLength)
            {
                MessageBox.Show(
                    $"Слишком длинный текст!\n\nТермин не должен превышать {MaxWordLength} символов (сейчас: {word.Length}), " +
                    $"а определение — {MaxDefinitionLength} символов (сейчас: {definition.Length})",
                    "Ограничение длины", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            foreach (Term item in TermsListView.Items)
            {
                if (item == TermsListView.SelectedItem)
                    continue;

                if (string.Equals(item.Word, word, StringComparison.OrdinalIgnoreCase))
                {
                    MessageBox.Show("Такое слово уже есть в этой теме!", "Дубликат", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            if (TermsListView.SelectedItem is Term selectedTerm)
            {
                selectedTerm.Word = word;
                selectedTerm.Definition = definition;
                TermsListView.Items.Refresh();
                ResetTermEditor();
            }
            else
            {
                TermsListView.Items.Add(new Term { Word = word, Definition = definition });
                NewTermWordTextBox.Text = "";
                NewTermDefTextBox.Text = "";
            }

            SaveOrMarkDirty(currentTopic);
        }

        private void DeleteTermButton_Click(object sender, RoutedEventArgs e)
        {
            if (TermsListView.SelectedItem is not Term selectedTerm ||
                TopicComboBox.SelectedItem is not ComboBoxItem topicItem ||
                topicItem.Tag is not Topic currentTopic)
                return;

            var result = MessageBox.Show($"Удалить термин «{selectedTerm.Word}»?",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                TermsListView.Items.Remove(selectedTerm);
                ResetTermEditor();
                SaveOrMarkDirty(currentTopic);
            }
        }

        // пользовательские темы сохраняем сразу
        // базовые - только помечаем как изменённые до нажатия кнопки "сохранить"
        private void SaveOrMarkDirty(Topic currentTopic)
        {
            if (currentTopic.IsBuiltIn)
                _hasUnsavedChanges = true;
            else
                SaveCurrentTopic(false);
        }

        private void ResetTermEditor()
        {
            TermsListView.SelectedItem = null;
            NewTermWordTextBox.Text = "";
            NewTermDefTextBox.Text = "";
            if (SaveTermButton != null) SaveTermButton.Content = "Добавить";
            if (DeleteTermButton != null) DeleteTermButton.IsEnabled = false;
        }

        private void SaveCurrentTopic(bool showMessage)
        {
            if (TopicComboBox.SelectedItem is not ComboBoxItem topicItem ||
                topicItem.Tag is not Topic currentTopic)
                return;

            if (SubjectComboBox.SelectedItem is ComboBoxItem subjectItem && subjectItem.Tag != null)
                currentTopic.Subject = subjectItem.Tag.ToString()!;

            currentTopic.Terms = new List<Term>();
            for (int i = 0; i < TermsListView.Items.Count; i++)
            {
                Term term = (Term)TermsListView.Items[i];
                currentTopic.Terms.Add(term);
            }

            _dataRepository.SaveTopic(currentTopic);
            _hasUnsavedChanges = false;

            if (showMessage)
                MessageBox.Show("Тема и все её термины успешно сохранены!", "Сохранение",
                    MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void SaveTopicToFileButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                SaveCurrentTopic(true);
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

            if (!ConfirmTopicDeletion(selectedTopic))
                return;

            try
            {
                _dataRepository.DeleteTopic(selectedTopic);
                RemoveTopicFromUi(topicItem, selectedTopic.Name);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось удалить тему:\n{ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static bool ConfirmTopicDeletion(Topic topic)
        {
            string text = topic.IsBuiltIn
                ? $"Внимание! Тема «{topic.Name}» входит в базовый учебный набор программы.\n\n" +
                  "После удаления её нельзя будет восстановить автоматически – только создать заново вручную.\n\n" +
                  "Вы действительно хотите удалить эту стандартную тему?"
                : $"Удалить пользовательскую тему «{topic.Name}» и все её термины?";

            string caption = topic.IsBuiltIn ? "Удаление базовой темы программы" : "Подтверждение удаления";
            MessageBoxImage icon = topic.IsBuiltIn ? MessageBoxImage.Warning : MessageBoxImage.Question;

            return MessageBox.Show(text, caption, MessageBoxButton.YesNo, icon, MessageBoxResult.No) == MessageBoxResult.Yes;
        }

        private void RemoveTopicFromUi(ComboBoxItem topicItem, string topicName)
        {
            _hasUnsavedChanges = false;
            int removedIndex = TopicComboBox.SelectedIndex;

            TopicComboBox.Items.Remove(topicItem);
            TermsListView.Items.Clear();
            ResetTermEditor();

            if (TopicComboBox.Items.Count > 0)
                TopicComboBox.SelectedIndex = Math.Min(removedIndex, TopicComboBox.Items.Count - 1);

            MessageBox.Show($"Тема «{topicName}» удалена", "Удаление завершено",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void TermsListView_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (DefinitionColumn != null && TermsListView.ActualWidth > 210)
            {
                DefinitionColumn.Width = Math.Max(150, TermsListView.ActualWidth - 180 - 25);
            }
        }
    }
}