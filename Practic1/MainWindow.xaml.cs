using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace Practic1
{
    public partial class MainWindow : Window
    {
        private CancellationTokenSource _loadCts;

        private int _lockCounter = 0;
        private readonly object _lockObj = new object();

        private readonly List<int> _itemsToProcess = new List<int>();
        private SemaphoreSlim _semaphore;

        public MainWindow()
        {
            InitializeComponent();

            for (int i = 1; i <= 20; i++) _itemsToProcess.Add(i);
        }

        private void BtnStartNotepad_Click(object sender, RoutedEventArgs e)
        {
            var process = new Process
            {
                StartInfo = new ProcessStartInfo("notepad.exe"),
                EnableRaisingEvents = true
            };
            process.Exited += (s, args) =>
            {
                Dispatcher.Invoke(() =>
                {
                    TxtNotepadStatus.Text = "Статус: Notepad завершён";
                });
            };

            try
            {
                process.Start();
                TxtNotepadStatus.Text = "Статус: Notepad запущен";
            }
            catch (Exception ex)
            {
                TxtNotepadStatus.Text = $"Ошибка запуска: {ex.Message}";
            }
        }

        private async void BtnStartLoad_Click(object sender, RoutedEventArgs e)
        {
            BtnStartLoad.IsEnabled = false;
            BtnStopLoad.IsEnabled = true;
            LoadProgressBar.Value = 0;
            TxtLoadStatus.Text = "Статус: Загрузка началась";

            _loadCts = new CancellationTokenSource();
            var token = _loadCts.Token;

            try
            {
                await Task.Run(() =>
                {
                    const int total = 100;
                    for (int i = 1; i <= total; i++)
                    {
                        if (token.IsCancellationRequested)
                            break;

                        Thread.Sleep(50); 

                        Dispatcher.Invoke(() =>
                        {
                            LoadProgressBar.Value = i;
                            TxtLoadStatus.Text = $"Статус: Загрузка {i}%";
                        });
                    }
                }, token);

                if (!token.IsCancellationRequested)
                    TxtLoadStatus.Text = "Статус: Загрузка завершена";
                else
                    TxtLoadStatus.Text = "Статус: Загрузка остановлена";
            }
            catch (OperationCanceledException)
            {
                TxtLoadStatus.Text = "Статус: Загрузка отменена";
            }
            finally
            {
                BtnStartLoad.IsEnabled = true;
                BtnStopLoad.IsEnabled = false;
            }
        }

        private void BtnStopLoad_Click(object sender, RoutedEventArgs e)
        {
            _loadCts?.Cancel();
        }

        private void BtnStartLockThreads_Click(object sender, RoutedEventArgs e)
        {
            TxtLockResult.Text = "Результат: 0";
            _lockCounter = 0;

            Thread thread1 = new Thread(IncrementWithLock);
            Thread thread2 = new Thread(IncrementWithLock);

            thread1.Start();
            thread2.Start();

            thread1.Join();
            thread2.Join();

            TxtLockResult.Text = $"Результат: {_lockCounter}";
        }

        private void IncrementWithLock()
        {
            for (int i = 0; i < 1_000_000; i++)
            {
                lock (_lockObj)
                {
                    _lockCounter++;
                }
            }
        }

        private void BtnStartSemaphoreThreads_Click(object sender, RoutedEventArgs e)
        {
            TxtSemaphoreLog.Clear();

            _semaphore = new SemaphoreSlim(3); 
            List<Task> tasks = new List<Task>();

            foreach (var item in _itemsToProcess)
            {
                var localItem = item;
                var task = Task.Run(async () =>
                {
                    await _semaphore.WaitAsync();
                    try
                    {
                        AppendLog($"Поток {Thread.CurrentThread.ManagedThreadId} начал обработку элемента {localItem}");
                        await Task.Delay(1000); 
                        AppendLog($"Поток {Thread.CurrentThread.ManagedThreadId} закончил обработку элемента {localItem}");
                    }
                    finally
                    {
                        _semaphore.Release();
                    }
                });

                tasks.Add(task);
            }

            Task.WhenAll(tasks).ContinueWith(t =>
            {
                Dispatcher.Invoke(() => AppendLog("Все задачи завершены"));
            });
        }

        private void AppendLog(string text)
        {
            Dispatcher.Invoke(() =>
            {
                TxtSemaphoreLog.AppendText(text + Environment.NewLine);
                TxtSemaphoreLog.ScrollToEnd();
            });
        }
    }
}
