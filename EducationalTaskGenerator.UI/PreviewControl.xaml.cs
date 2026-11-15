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
            PdfViewer.Source = null;
            PdfViewer.Visibility = Visibility.Hidden;
            PlaceholderPanel.Visibility = Visibility.Visible;
        }
    }
}
