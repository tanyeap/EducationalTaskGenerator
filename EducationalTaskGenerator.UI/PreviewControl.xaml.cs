using Microsoft.Win32;
using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace EducationalTaskGenerator.UI
{
    /// <summary>
    /// Логика взаимодействия для PreviewControl.xaml
    /// </summary>
    public partial class PreviewControl : UserControl
    {
        private string _currentPdfPath;
        public event EventHandler BackRequested; // событие, которое сообщит глав окну, что нужно вернуться назад

        public PreviewControl()
        {
            InitializeComponent();
        }

        public async void LoadPdf(string pdfFilePath)
        {
            if (string.IsNullOrWhiteSpace(pdfFilePath) || !File.Exists(pdfFilePath))
            {
                MessageBox.Show("Файл предпросмотра не найден", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                _currentPdfPath = pdfFilePath;

                await PdfViewer.EnsureCoreWebView2Async(null);
                PlaceholderPanel.Visibility = Visibility.Collapsed;
                PdfViewer.Visibility = Visibility.Visible;
                PdfViewer.Source = new Uri(pdfFilePath);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось открыть предпросмотр PDF:\n{ex.Message}", "Ошибка рендеринга", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void ClearPreview()
        {
            string fileToDelete = _currentPdfPath;
            _currentPdfPath = null;

            PdfViewer.Visibility = Visibility.Hidden;
            PlaceholderPanel.Visibility = Visibility.Visible;

            if (!string.IsNullOrEmpty(fileToDelete) && File.Exists(fileToDelete))
            {
                try
                {
                    File.Delete(fileToDelete);
                }
                catch
                {
                    // если WebView2 ещё держит файл, он удалится при следующем запуске через CleanupOldTempFiles()
                }
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            ClearPreview();
            BackRequested?.Invoke(this, EventArgs.Empty);
        }

        private void SavePdfButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_currentPdfPath) || !File.Exists(_currentPdfPath))
            {
                MessageBox.Show("Нет файла для сохранения. Сначала сгенерируйте задание", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "PDF документы (*.pdf)|*.pdf",
                    Title = "Сохранить задание",
                    FileName = "Учебное_задание.pdf"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    File.Copy(_currentPdfPath, saveFileDialog.FileName, true);
                    MessageBox.Show("Задание успешно сохранено!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении файла:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
