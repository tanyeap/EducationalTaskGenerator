using EducationalTaskGenerator.Common.Interfaces;
using EducationalTaskGenerator.Common.Models;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace EducationalTaskGenerator.UI
{
    /// <summary>
    /// Логика взаимодействия для DataManagementControl.xaml
    /// </summary>
    public partial class DataManagementControl : UserControl
    {
        private readonly TopicInputValidator _validator = new TopicInputValidator();
        private IDataRepository _dataRepository;
        private ComboBoxLoader _comboBoxLoader;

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
            ResetPendingUiState();
            TopicComboBox_SelectionChanged(TopicComboBox, null);
        }

        public void SetRepository(IDataRepository repository)
        {
            _dataRepository = repository;
            _comboBoxLoader = new ComboBoxLoader(repository);
            GradeComboBox.SelectedIndex = 0; // запустит загрузку списков только когда реп готов
        }

        private void GradeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isRevertingSelection || SubjectComboBox == null || TopicComboBox == null || _dataRepository == null)
                return;

            if (!ConfirmSelectionSwitch(GradeComboBox, e, "Переключиться на другой класс без сохранения?"))
                return;

            ResetPendingUiState();
            TopicComboBox.Items.Clear();
            TermsListView?.Items.Clear();
            _comboBoxLoader.LoadSubjects(GradeComboBox, SubjectComboBox);

            UpdateEditorAvailability();
        }

        private void SubjectComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isRevertingSelection || SubjectComboBox == null || TopicComboBox == null || GradeComboBox == null || _dataRepository == null)
                return;

            if (!ConfirmSelectionSwitch(SubjectComboBox, e, "Переключиться на другой предмет без сохранения?"))
                return;

            ResetPendingUiState();
            _comboBoxLoader.LoadTopics(GradeComboBox, SubjectComboBox, TopicComboBox);

            UpdateEditorAvailability();
        }

        private void TopicComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // если мы сейчас программно возвращаем прошлую тему после нажатия "нет"
            // или пользователь отказался от перехода - выходим и ничего не перезагружаем
            if (_isRevertingSelection || !ConfirmSelectionSwitch(TopicComboBox, e, "Переключиться на другую тему без сохранения?"))
                return;

            ResetPendingUiState();
            TermsListView.Items.Clear();
            UpdateEditorAvailability();

            if (TopicComboBox.SelectedItem is not ComboBoxItem topicItem || topicItem.Tag is not Topic selectedTopic)
                return;

            // подгружаем актуальную версию темы с диска, чтобы откатить несохранённые правки базовой темы,
            // если пользователь ранее менял её в таблице и не сделал сохранения изменений в файл
            string subjectFolder = (SubjectComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? selectedTopic.Subject;
            Topic freshTopic = _dataRepository?.GetTopic(selectedTopic.Grade, subjectFolder, selectedTopic.Name) ?? selectedTopic;
            topicItem.Tag = freshTopic;

            if (freshTopic.Terms != null)
            {
                foreach (var term in freshTopic.Terms)
                    TermsListView.Items.Add(term);
            }
        }

        // проверяет, можно ли сменить класс, предмет или тему, когда есть несохранённая работа
        private bool ConfirmSelectionSwitch(ComboBox comboBox, SelectionChangedEventArgs e, string question)
        {
            if (e == null || e.RemovedItems.Count == 0 || !HasPendingWork)
                return true;

            var result = MessageBox.Show(
                $"В текущей теме есть несохранённые изменения или незавершённый ввод.\n\n{question}",
                "Несохранённые данные", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);

            if (result == MessageBoxResult.Yes)
                return true;

            _isRevertingSelection = true;
            comboBox.SelectedItem = e.RemovedItems[0];
            _isRevertingSelection = false;
            return false;
        }

        // сбрасывает флаг несохранённых правок, открытую панель создания темы и поля редактора терминов
        private void ResetPendingUiState()
        {
            _hasUnsavedChanges = false;
            SetNewTopicPanelVisible(false);
            ResetTermEditor();
        }

        private void UpdateEditorAvailability()
        {
            bool hasSubject = SubjectComboBox.SelectedItem != null;
            bool hasTopic = TopicComboBox.SelectedItem is ComboBoxItem item && item.Tag is Topic;

            CreateTopicButton.IsEnabled = hasSubject;
            DeleteTopicButton.IsEnabled = hasTopic;

            NewTermWordTextBox.IsEnabled = hasTopic;
            NewTermDefTextBox.IsEnabled = hasTopic;
            SaveTermButton.IsEnabled = hasTopic;
            SaveTopicButton.IsEnabled = hasTopic;

            if (!hasTopic)
                DeleteTermButton.IsEnabled = false;
        }

        private void SetNewTopicPanelVisible(bool isVisible)
        {
            NewTopicTextBox.Text = "";
            NewTopicPanel.Visibility = isVisible ? Visibility.Visible : Visibility.Collapsed;
            CreateTopicButton.Visibility = isVisible ? Visibility.Collapsed : Visibility.Visible;
            DeleteTopicButton.Visibility = isVisible ? Visibility.Collapsed : Visibility.Visible;

            if (isVisible)
                NewTopicTextBox.Focus();
        }

        private void CreateTopicButton_Click(object sender, RoutedEventArgs e)
        {
            SetNewTopicPanelVisible(true);
        }

        private void CancelNewTopicButton_Click(object sender, RoutedEventArgs e)
        {
            SetNewTopicPanelVisible(false);
        }

        private void SaveNewTopicButton_Click(object sender, RoutedEventArgs e)
        {
            if (!TryReadNewTopicInput(out int grade, out string subjectFolder, out string newTopicName))
                return;

            if (!ConfirmDiscardUnsavedChanges())
                return;

            try
            {
                Topic newTopic = new Topic
                {
                    Grade = grade,
                    Subject = subjectFolder,
                    Name = newTopicName,
                    IsBuiltIn = false,
                    Terms = new List<Term>()
                };

                _dataRepository.SaveTopic(newTopic);
                ResetPendingUiState();

                TopicComboBox.Items.Add(new ComboBoxItem { Content = newTopicName, Tag = newTopic });
                TopicComboBox.SelectedIndex = TopicComboBox.Items.Count - 1;

                MessageBox.Show($"Тема «{newTopicName}» создана и сохранена. Добавьте в неё термины.",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось создать тему:\n{ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ConfirmDiscardUnsavedChanges()
        {
            if (!_hasUnsavedChanges)
                return true;

            var answer = MessageBox.Show(
                "В текущей теме есть несохранённые изменения.\n\nСоздать новую тему и отменить несохранённые правки в текущей?",
                "Несохранённые данные", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);

            return answer == MessageBoxResult.Yes;
        }

        private bool TryReadNewTopicInput(out int grade, out string subjectFolder, out string newTopicName)
        {
            grade = 0;
            subjectFolder = "";
            newTopicName = NewTopicTextBox.Text.Trim();

            if (GradeComboBox.SelectedItem is not ComboBoxItem gradeItem ||
                !int.TryParse(gradeItem.Tag?.ToString(), out grade) ||
                SubjectComboBox.SelectedItem is not ComboBoxItem subjectItem ||
                subjectItem.Tag == null)
            {
                MessageBox.Show("Сначала выберите класс и предмет!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            string error = _validator.ValidateNewTopicName(newTopicName, GetExistingTopicNames(), out string errorTitle);
            if (error != null)
            {
                MessageBox.Show(error, errorTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
                NewTopicTextBox.Focus();
                NewTopicTextBox.SelectAll();
                return false;
            }

            subjectFolder = subjectItem.Tag.ToString()!;
            return true;
        }

        private List<string> GetExistingTopicNames()
        {
            var names = new List<string>();
            foreach (ComboBoxItem item in TopicComboBox.Items)
            {
                string name = item.Tag is Topic existingTopic
                    ? existingTopic.Name
                    : item.Content?.ToString() ?? "";
                names.Add(name);
            }
            return names;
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
        private void TermsListView_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (IsInsideScrollBarOrHeader(e.OriginalSource as DependencyObject))
                return;

            var item = ItemsControl.ContainerFromElement(TermsListView, e.OriginalSource as DependencyObject) as ListViewItem;
            if (item == null)
            {
                ResetTermEditor();
            }
            else if (item.IsSelected)
            {
                ResetTermEditor();
                e.Handled = true;
            }
        }

        private bool IsInsideScrollBarOrHeader(DependencyObject source)
        {
            DependencyObject current = source;
            while (current != null && current != TermsListView)
            {
                if (current is ScrollBar || current is GridViewColumnHeader)
                    return true;

                if (current is not Visual)
                    return false;

                current = VisualTreeHelper.GetParent(current);
            }
            return false;
        }

        // снятие выделения по нажатию escape
        private void TermsListView_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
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

            if (!TryReadTermInput(out string word, out string definition))
                return;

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

        private bool TryReadTermInput(out string word, out string definition)
        {
            word = NewTermWordTextBox.Text.Trim();
            definition = NewTermDefTextBox.Text.Trim();

            var existingTerms = new List<Term>();
            foreach (Term item in TermsListView.Items)
                existingTerms.Add(item);

            Term editedTerm = TermsListView.SelectedItem as Term;
            string error = _validator.ValidateTerm(word, definition, existingTerms, editedTerm, out string errorTitle);
            if (error != null)
            {
                MessageBox.Show(error, errorTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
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

            if (GradeComboBox.SelectedItem is ComboBoxItem gradeItem &&
                int.TryParse(gradeItem.Tag?.ToString(), out int grade))
                currentTopic.Grade = grade;

            if (SubjectComboBox.SelectedItem is ComboBoxItem subjectItem && subjectItem.Tag != null)
                currentTopic.Subject = subjectItem.Tag.ToString()!;

            currentTopic.Terms = new List<Term>();
            for (int i = 0; i < TermsListView.Items.Count; i++)
                currentTopic.Terms.Add((Term)TermsListView.Items[i]);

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
                if (GradeComboBox.SelectedItem is ComboBoxItem gradeItem &&
                    int.TryParse(gradeItem.Tag?.ToString(), out int grade))
                    selectedTopic.Grade = grade;

                if (SubjectComboBox.SelectedItem is ComboBoxItem subjectItem &&
                    subjectItem.Tag != null)
                    selectedTopic.Subject = subjectItem.Tag.ToString()!;

                _dataRepository.DeleteTopic(selectedTopic);
                RemoveTopicFromUi(topicItem, selectedTopic.Name);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось удалить тему:\n{ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ConfirmTopicDeletion(Topic topic)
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
            int removedIndex = TopicComboBox.SelectedIndex;

            ResetPendingUiState();
            TopicComboBox.Items.Remove(topicItem);
            TermsListView.Items.Clear();

            if (TopicComboBox.Items.Count > 0)
                TopicComboBox.SelectedIndex = Math.Min(removedIndex, TopicComboBox.Items.Count - 1);

            MessageBox.Show($"Тема «{topicName}» удалена", "Удаление завершено",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void TermsListView_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (DefinitionColumn != null && TermsListView.ActualWidth > 210)
                DefinitionColumn.Width = Math.Max(150, TermsListView.ActualWidth - 180 - 25);
        }
    }
}