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
        // сгенер PDF хранится в виде массива байтов
        // используется и для показа, и для сохранения на диск
        private byte[] _currentPdfBytes;

        private string _defaultFileName = "Учебное_задание.pdf";

        // флаг отмены на случай, если пользователь нажал назад, пока WebView2 ещё инициализировался
        private bool _isCancelled;

        public event EventHandler BackRequested;

        public PreviewControl()
        {
            InitializeComponent();
        }

        public async void LoadPdf(byte[] pdfBytes, string defaultFileName = "Учебное_задание.pdf")
        {
            if (pdfBytes == null || pdfBytes.Length == 0)
            {
                MessageBox.Show("Данные предпросмотра пусты", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                _isCancelled = false;
                _currentPdfBytes = pdfBytes;
                _defaultFileName = string.IsNullOrWhiteSpace(defaultFileName)
                    ? "Учебное_задание.pdf"
                    : defaultFileName;

                await PdfViewer.EnsureCoreWebView2Async(null);
                if (_isCancelled) return;

                PlaceholderPanel.Visibility = Visibility.Collapsed;
                PdfViewer.Visibility = Visibility.Visible;

                // массив байтов PDF кодируется в строку Base64, чтобы передать его в WebView2 прямо в памяти,
                // не создавая временных файлов и не блокируя их на диске
                string base64 = Convert.ToBase64String(pdfBytes);

                // PDF отрисовывается на всю область компонента через HTML-тег
                PdfViewer.NavigateToString(
                    $"<body style='margin:0;overflow:hidden'><embed src='data:application/pdf;base64,{base64}' width='100%' height='100%' type='application/pdf'/></body>");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось открыть предпросмотр PDF:\n{ex.Message}", "Ошибка рендеринга", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void ClearPreview()
        {
            _isCancelled = true;
            _currentPdfBytes = null;

            // очищаем содержимое WebView2, чтобы при следующем открытии на секунду не мелькал старый документ
            if (PdfViewer.CoreWebView2 != null)
                PdfViewer.NavigateToString("");
            _defaultFileName = "Учебное_задание.pdf";

            PdfViewer.Visibility = Visibility.Hidden;
            PlaceholderPanel.Visibility = Visibility.Visible;
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            ClearPreview();
            BackRequested?.Invoke(this, EventArgs.Empty);
        }

        private void SavePdfButton_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPdfBytes == null || _currentPdfBytes.Length == 0)
            {
                MessageBox.Show("Нет данных для сохранения. Сначала сгенерируйте задание", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                SaveFileDialog saveFileDialog = new SaveFileDialog
                {
                    Filter = "PDF документы (*.pdf)|*.pdf",
                    Title = "Сохранить задание",
                    FileName = _defaultFileName
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    File.WriteAllBytes(saveFileDialog.FileName, _currentPdfBytes);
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
