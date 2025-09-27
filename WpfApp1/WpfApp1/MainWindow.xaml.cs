using Microsoft.Win32;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace FileCopyApp
{
    public partial class MainWindow : Window
    {
        private CancellationTokenSource? _cts;
        private ManualResetEventSlim _pauseEvent = new ManualResetEventSlim(true);
        public MainWindow()
        {
            InitializeComponent();
        }
        private void BtnFrom_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog();
            if (dlg.ShowDialog() == true)
            {
                txtFrom.Text = dlg.FileName;
            }
        }
        private void BtnTo_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog();
            if (dlg.ShowDialog() == true)
            {
                txtTo.Text = dlg.FileName;
            }
        }
        private async void BtnCopy_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtFrom.Text) || string.IsNullOrWhiteSpace(txtTo.Text))
            {
                MessageBox.Show("Zəhmət olmasa faylları seç!");
                return;
            }
            _cts?.Cancel();
            _cts = new CancellationTokenSource();

            try
            {
                await CopyFileAsync(txtFrom.Text, txtTo.Text, _cts.Token);
                MessageBox.Show("Kopyalama tamamlandı!");
            }
            catch (OperationCanceledException)
            {
                MessageBox.Show("Kopyalama dayandırıldı!");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Xəta baş verdi: {ex.Message}");
            }
        }

        private void BtnSuspend_Click(object sender, RoutedEventArgs e)
        {
            _pauseEvent.Reset();
        }
        private void BtnResume_Click(object sender, RoutedEventArgs e)
        {
            _pauseEvent.Set();
        }
        private void BtnAbort_Click(object sender, RoutedEventArgs e)
        {
            _cts?.Cancel();
        }
        private async Task CopyFileAsync(string source, string destination, CancellationToken token)
        {
            const int bufferSize = 4096;
            byte[] buffer = new byte[bufferSize];

            using (FileStream sourceStream = new FileStream(source, FileMode.Open, FileAccess.Read))
            using (FileStream destStream = new FileStream(destination, FileMode.Create, FileAccess.Write))
            {
                int bytesRead;
                while ((bytesRead = await sourceStream.ReadAsync(buffer, 0, buffer.Length, token)) > 0)
                {
                    _pauseEvent.Wait(token);
                    await destStream.WriteAsync(buffer, 0, bytesRead, token);
                    Dispatcher.Invoke(() =>
                    {
                        progressBar.Value = (double)sourceStream.Position * 100 / sourceStream.Length;
                    });
                }
            }
        }
    }
}
