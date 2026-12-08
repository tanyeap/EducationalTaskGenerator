using System.Windows;
using System.Windows.Input;

namespace EducationalTaskGenerator.UI
{
    /// <summary>
    /// Логика взаимодействия для StudentsCountDialog.xaml
    /// </summary>
    public partial class StudentsCountDialog : Window
    {
        public int StudentsCount { get; private set; }
        public bool IncludeAnswers { get; private set; } = true;

        public StudentsCountDialog()
        {
            InitializeComponent();
            Loaded += Window_Loaded;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            CountTextBox.Focus();
            CountTextBox.SelectAll();
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(CountTextBox.Text.Trim(), out int count) || count < 1 || count > 100)
            {
                MessageBox.Show(
                    "Введите целое число от 1 до 100.",
                    "Некорректное количество учеников",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                CountTextBox.Focus();
                CountTextBox.SelectAll();
                return;
            }

            StudentsCount = count;

            IncludeAnswers = IncludeAnswersCheckBox.IsChecked == true;

            DialogResult = true;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        private void CountTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                OkButton_Click(sender, e);
            else if (e.Key == Key.Escape)
                CancelButton_Click(sender, e);
        }
    }
}
