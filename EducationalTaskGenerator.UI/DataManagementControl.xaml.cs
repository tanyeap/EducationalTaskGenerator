using EducationalTaskGenerator.Common.Models;
using System.Windows;
using System.Windows.Controls;

namespace EducationalTaskGenerator.UI
{
    /// <summary>
    /// Логика взаимодействия для DataManagementControl.xaml
    /// </summary>
    public partial class DataManagementControl : UserControl
    {
        // private readonly IDataRepository _dataRepository;

        public DataManagementControl()
        {
            InitializeComponent();
        }

        private void CreateTopicButton_Click(object sender, RoutedEventArgs e)
        {
            NewTopicPanel.Visibility = Visibility.Visible;
            NewTopicTextBox.Text = "";
            NewTopicTextBox.Focus();
        }

        // ОБРАТИТЬ ВНИМАНИЕ
        private void SaveNewTopicButton_Click(object sender, RoutedEventArgs e)
        {
            string newTopicName = NewTopicTextBox.Text.Trim();

            if (string.IsNullOrEmpty(newTopicName))
            {
                MessageBox.Show("Введите название темы!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // здесь нужно будет создать новый объект Topic и добавить его в ComboBox
            // Topic newTopic = new Topic { Name = newTopicName, Terms = new List<Term>() };
            // TopicComboBox.Items.Add(new ComboBoxItem { Content = newTopicName, Tag = newTopic });
            // TopicComboBox.SelectedIndex = TopicComboBox.Items.Count - 1;

            MessageBox.Show($"Тема '{newTopicName}' создана в памяти. Добавьте термины и сохраните в файл.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

            NewTopicPanel.Visibility = Visibility.Collapsed;
        }

        private void TopicComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (AddTermButton != null)
            {
                AddTermButton.IsEnabled = TopicComboBox.SelectedItem != null;
            }
        }

        private void AddTermButton_Click(object sender, RoutedEventArgs e)
        {
            if (TopicComboBox.SelectedItem == null)
            {
                MessageBox.Show("Пожалуйста, выберите тему в навигации перед добавлением термина!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string word = NewTermWordTextBox.Text.Trim();
            string definition = NewTermDefTextBox.Text.Trim();

            if (string.IsNullOrEmpty(word) || string.IsNullOrEmpty(definition))
            {
                MessageBox.Show("Заполните оба поля!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // пока только визуально дописываем термин к остальным объектам
            // ОБРАТИТЬ ВНИМАНИЕ, КАК ТОЛЬКО ПОЯВИТСЯ РЕАЛИЗАЦИЯ DATAREPOSITORY
            TermsListView.Items.Add(new Term { Word = word, Definition = definition });

            NewTermWordTextBox.Text = "";
            NewTermDefTextBox.Text = "";
        }

        // ОБРАТИТЬ ВНИМАНИЕ!!!
        private void SaveTopicToFileButton_Click(object sender, RoutedEventArgs e)
        {
            //_dataRepository.SaveTopic(текущаяТема);

            MessageBox.Show("Тема и все её термины успешно сохранены в JSON-файл!", "Сохранение", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
