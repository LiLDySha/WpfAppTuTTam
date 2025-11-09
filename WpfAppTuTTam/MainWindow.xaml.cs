using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace WpfAppTuTTam
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {

        private ObservableCollection<string> Logs = new ObservableCollection<string>();

        private SemaphoreSlim fileSemaphore = new SemaphoreSlim(3);
        private ReaderWriterLockSlim fileLock = new ReaderWriterLockSlim();

        private SemaphoreSlim dbSemaphore = new SemaphoreSlim(4);
        private ReaderWriterLockSlim configLock = new ReaderWriterLockSlim();

        private static Mutex appMutex = new Mutex(false, "Global\\AccessControlAppMutex");

        public MainWindow()
        {
            InitializeComponent();
            LogsListBox.ItemsSource = Logs;

            if (!appMutex.WaitOne(0))
            {
                MessageBox.Show("Приложение уже запущено.");
                Application.Current.Shutdown();
            }
        }

        private void Log(string message)
        {
            Dispatcher.Invoke(() =>
            {
                Logs.Add($"{DateTime.Now:HH:mm:ss}: {message}");
            });
        }

        private async void ButtonFileOperation_Click(object sender, RoutedEventArgs e)
        {
            await fileSemaphore.WaitAsync();
            Log("Начало операции с файлом");
            await Task.Run(async () =>
            {
                fileLock.EnterWriteLock();
                try
                {
                    File.AppendAllText("test.txt", $"Запись в файл в {DateTime.Now}\n");
                    await Task.Delay(500);
                }
                finally
                {
                    fileLock.ExitWriteLock();
                }
            });
            Log("Завершение операции с файлом");
            fileSemaphore.Release();
        }

        private void ButtonClearFile_Click(object sender, RoutedEventArgs e)
        {
            fileLock.EnterWriteLock();
            try
            {
                File.WriteAllText("test.txt", string.Empty);
                Log("Файл очищен");
            }
            finally
            {
                fileLock.ExitWriteLock();
            }
        }

        private async void ButtonDbOperation_Click(object sender, RoutedEventArgs e)
        {
            await dbSemaphore.WaitAsync();
            Log("Начало операции с базой данных");
            await Task.Run(() =>
            {
                configLock.EnterReadLock();
                try
                {
                    string config = File.Exists("config.txt") ? File.ReadAllText("config.txt") : "default";
                    Log($"Чтение конфигурации: {config}");
                }
                finally
                {
                    configLock.ExitReadLock();
                }

                configLock.EnterWriteLock();
                try
                {
                    File.WriteAllText("config.txt", $"Обновлено в {DateTime.Now}");
                    Log("Конфигурация обновлена");
                }
                finally
                {
                    configLock.ExitWriteLock();
                }

                Task.Delay(1000).Wait();
            });
            Log("Завершение операции с базой данных");
            dbSemaphore.Release();
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            appMutex.ReleaseMutex();
        }

    }
}